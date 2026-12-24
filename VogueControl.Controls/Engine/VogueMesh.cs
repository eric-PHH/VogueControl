using System;
using System.Collections.Generic;
using System.Drawing;

namespace VogueControl
{
    public sealed class VogueMesh
    {
        public Vec3[] Positions = Array.Empty<Vec3>();
        public Vec3[] Normals = Array.Empty<Vec3>();
        public int[] Colors = Array.Empty<int>();
        public int[] Indices = Array.Empty<int>();
        public Vec3 BoundsMin;
        public Vec3 BoundsMax;

        public int TriangleCount { get { return Indices.Length / 3; } }

        public static VogueMesh BuildBox(Vec3 center, Vec3 size, Color color)
        {
            MeshBuilder b = new MeshBuilder();
            float hx = Math.Abs(size.X) * 0.5f;
            float hy = Math.Abs(size.Y) * 0.5f;
            float hz = Math.Abs(size.Z) * 0.5f;
            int top = color.ToArgb();
            int side = Shade(top, 0.78f);
            int bottom = Shade(top, 0.55f);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z + hz),
                Vec3.UnitZ, top);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z - hz),
                -Vec3.UnitZ, bottom);

            b.Quad(
                new Vec3(center.X + hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z + hz),
                Vec3.UnitX, side);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X - hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z - hz),
                -Vec3.UnitX, side);

            b.Quad(
                new Vec3(center.X - hx, center.Y + hy, center.Z - hz),
                new Vec3(center.X - hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z + hz),
                new Vec3(center.X + hx, center.Y + hy, center.Z - hz),
                Vec3.UnitY, side);

            b.Quad(
                new Vec3(center.X - hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z - hz),
                new Vec3(center.X + hx, center.Y - hy, center.Z + hz),
                new Vec3(center.X - hx, center.Y - hy, center.Z + hz),
                -Vec3.UnitY, side);

            return b.Build();
        }

        public static VogueMesh BuildSurfaceGrid(
            float[,] heights, float xMin, float xMax, float yMin, float yMax,
            Color lowColor, Color highColor)
        {
            if (heights == null)
            {
                return new VogueMesh();
            }
            int rows = heights.GetLength(0);
            int cols = heights.GetLength(1);
            if (rows < 2 || cols < 2)
            {
                return new VogueMesh();
            }

            float zMin = float.MaxValue;
            float zMax = float.MinValue;
            bool anyValid = false;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float v = heights[r, c];
                    if (IsFinite(v))
                    {
                        anyValid = true;
                        if (v < zMin) zMin = v;
                        if (v > zMax) zMax = v;
                    }
                }
            }
            if (!anyValid)
            {
                return new VogueMesh();
            }

            int vertexCount = rows * cols;
            Vec3[] positions = new Vec3[vertexCount];
            Vec3[] normals = new Vec3[vertexCount];
            int[] colors = new int[vertexCount];
            float dx = (xMax - xMin) / (cols - 1);
            float dy = (yMax - yMin) / (rows - 1);
            int lowArgb = lowColor.ToArgb();
            int highArgb = highColor.ToArgb();

            for (int r = 0; r < rows; r++)
            {
                float y = yMin + dy * r;
                for (int c = 0; c < cols; c++)
                {
                    int i = r * cols + c;
                    float raw = heights[r, c];
                    float z = IsFinite(raw) ? raw : 0f;
                    float x = xMin + dx * c;
                    positions[i] = new Vec3(x, y, z);

                    int c0 = Math.Max(0, c - 1);
                    int c1 = Math.Min(cols - 1, c + 1);
                    int r0 = Math.Max(0, r - 1);
                    int r1 = Math.Min(rows - 1, r + 1);
                    float hl = SafeHeight(heights, r, c0, z);
                    float hr = SafeHeight(heights, r, c1, z);
                    float hd = SafeHeight(heights, r0, c, z);
                    float hu = SafeHeight(heights, r1, c, z);
                    float dzdx = dx > 1e-6f && c1 != c0 ? (hr - hl) / ((c1 - c0) * dx) : 0f;
                    float dzdy = dy > 1e-6f && r1 != r0 ? (hu - hd) / ((r1 - r0) * dy) : 0f;
                    normals[i] = new Vec3(-dzdx, -dzdy, 1f).Normalize();

                    float t = zMax > zMin ? (z - zMin) / (zMax - zMin) : 0.5f;
                    colors[i] = LerpArgb(lowArgb, highArgb, t);
                }
            }

            int maxIndices = (rows - 1) * (cols - 1) * 6;
            int[] indices = new int[maxIndices];
            int k = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int c = 0; c < cols - 1; c++)
                {
                    if (!IsFinite(heights[r, c]) || !IsFinite(heights[r, c + 1]) ||
                        !IsFinite(heights[r + 1, c]) || !IsFinite(heights[r + 1, c + 1]))
                    {
                        continue;
                    }
                    int v00 = r * cols + c;
                    int v01 = v00 + 1;
                    int v10 = v00 + cols;
                    int v11 = v10 + 1;
                    indices[k++] = v00;
                    indices[k++] = v01;
                    indices[k++] = v11;
                    indices[k++] = v00;
                    indices[k++] = v11;
                    indices[k++] = v10;
                }
            }

            if (k == 0)
            {
                return new VogueMesh();
            }
            if (k < indices.Length)
            {
                Array.Resize(ref indices, k);
            }

            return new VogueMesh
            {
                Positions = positions,
                Normals = normals,
                Colors = colors,
                Indices = indices,
                BoundsMin = new Vec3(xMin, yMin, zMin),
                BoundsMax = new Vec3(xMax, yMax, zMax)
            };
        }

        /// <summary>
        /// 构建平铺在 z = 0 平面上的热图网格，颜色按 <paramref name="map"/> 逐顶点取色，
        /// 因而相邻单元之间是平滑渐变；NaN 视作最小值。
        /// </summary>
        public static VogueMesh BuildHeatmap(
            float[,] values, float xMin, float xMax, float yMin, float yMax,
            VogueColorMap map, float valueMin, float valueMax)
        {
            if (values == null || map == null)
            {
                return new VogueMesh();
            }
            int rows = values.GetLength(0);
            int cols = values.GetLength(1);
            if (rows < 2 || cols < 2)
            {
                return new VogueMesh();
            }

            float span = valueMax - valueMin;
            if (!IsFinite(span) || Math.Abs(span) < 1e-9f)
            {
                span = 1f;
            }

            MeshBuilder b = new MeshBuilder();
            for (int r = 0; r < rows - 1; r++)
            {
                float y0 = yMin + (yMax - yMin) * r / (rows - 1);
                float y1 = yMin + (yMax - yMin) * (r + 1) / (rows - 1);
                for (int c = 0; c < cols - 1; c++)
                {
                    float x0 = xMin + (xMax - xMin) * c / (cols - 1);
                    float x1 = xMin + (xMax - xMin) * (c + 1) / (cols - 1);

                    int c00 = map.SampleArgb(Normalize(values[r, c], valueMin, span));
                    int c10 = map.SampleArgb(Normalize(values[r, c + 1], valueMin, span));
                    int c11 = map.SampleArgb(Normalize(values[r + 1, c + 1], valueMin, span));
                    int c01 = map.SampleArgb(Normalize(values[r + 1, c], valueMin, span));

                    // 数据平面：z = 0（世界坐标里即地面），y 取反以保持右手系与其它控件一致。
                    b.Quad(
                        new Vec3(x0, 0f, -y0),
                        new Vec3(x1, 0f, -y0),
                        new Vec3(x1, 0f, -y1),
                        new Vec3(x0, 0f, -y1),
                        Vec3.UnitY,
                        c00, c10, c11, c01);
                }
            }

            return b.Build();
        }

        private static float Normalize(float value, float valueMin, float span)
        {
            if (!IsFinite(value))
            {
                return 0f;
            }
            float t = (value - valueMin) / span;
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return t;
        }

        public static VogueMesh BuildDisc(
            float innerRadius, float outerRadius,
            float topZ, float bottomZ,
            float startAngle, float sweepAngle,
            int segments, Color topColor)
        {
            MeshBuilder b = new MeshBuilder();
            if (outerRadius <= 0f || segments < 3 || Math.Abs(sweepAngle) < 1e-4f)
            {
                return b.Build();
            }

            innerRadius = Math.Max(0f, Math.Min(innerRadius, outerRadius * 0.95f));
            int top = topColor.ToArgb();
            int bottom = Shade(top, 0.45f);
            int wall = Shade(top, 0.68f);
            int count = Math.Max(3, segments);

            Vec3[] outerTop = new Vec3[count + 1];
            Vec3[] outerBottom = new Vec3[count + 1];
            Vec3[] innerTop = new Vec3[count + 1];
            Vec3[] innerBottom = new Vec3[count + 1];
            for (int i = 0; i <= count; i++)
            {
                float a = startAngle + sweepAngle * i / count;
                float ca = (float)Math.Cos(a);
                float sa = (float)Math.Sin(a);
                outerTop[i] = new Vec3(outerRadius * ca, outerRadius * sa, topZ);
                outerBottom[i] = new Vec3(outerRadius * ca, outerRadius * sa, bottomZ);
                innerTop[i] = new Vec3(innerRadius * ca, innerRadius * sa, topZ);
                innerBottom[i] = new Vec3(innerRadius * ca, innerRadius * sa, bottomZ);
            }

            Vec3 centerTop = new Vec3(0f, 0f, topZ);
            Vec3 centerBottom = new Vec3(0f, 0f, bottomZ);

            for (int i = 0; i < count; i++)
            {
                if (innerRadius > 1e-4f)
                {
                    b.Quad(outerTop[i], outerTop[i + 1], innerTop[i + 1], innerTop[i], Vec3.UnitZ, top);
                    b.Quad(outerBottom[i], innerBottom[i], innerBottom[i + 1], outerBottom[i + 1], -Vec3.UnitZ, bottom);
                }
                else
                {
                    b.Triangle(outerTop[i], outerTop[i + 1], centerTop, Vec3.UnitZ, top);
                    b.Triangle(outerBottom[i], centerBottom, outerBottom[i + 1], -Vec3.UnitZ, bottom);
                }

                float mid = startAngle + sweepAngle * (i + 0.5f) / count;
                Vec3 radial = new Vec3((float)Math.Cos(mid), (float)Math.Sin(mid), 0f);
                b.Quad(outerBottom[i], outerBottom[i + 1], outerTop[i + 1], outerTop[i], radial, wall);

                if (innerRadius > 1e-4f)
                {
                    b.Quad(innerBottom[i], innerTop[i], innerTop[i + 1], innerBottom[i + 1], -radial, wall);
                }
            }

            if (Math.Abs(sweepAngle) < (float)Math.PI * 2f - 0.01f)
            {
                float dir = sweepAngle >= 0f ? 1f : -1f;
                float a0 = startAngle;
                float a1 = startAngle + sweepAngle;
                Vec3 t0 = new Vec3(-(float)Math.Sin(a0), (float)Math.Cos(a0), 0f) * dir;
                Vec3 t1 = new Vec3(-(float)Math.Sin(a1), (float)Math.Cos(a1), 0f) * dir;

                Vec3 s0 = innerRadius > 1e-4f
                    ? new Vec3(innerRadius * (float)Math.Cos(a0), innerRadius * (float)Math.Sin(a0), 0f)
                    : new Vec3(0f, 0f, 0f);
                Vec3 e0 = new Vec3(outerRadius * (float)Math.Cos(a0), outerRadius * (float)Math.Sin(a0), 0f);
                Vec3 s1 = innerRadius > 1e-4f
                    ? new Vec3(innerRadius * (float)Math.Cos(a1), innerRadius * (float)Math.Sin(a1), 0f)
                    : new Vec3(0f, 0f, 0f);
                Vec3 e1 = new Vec3(outerRadius * (float)Math.Cos(a1), outerRadius * (float)Math.Sin(a1), 0f);

                b.Quad(
                    s0 + new Vec3(0f, 0f, bottomZ), e0 + new Vec3(0f, 0f, bottomZ),
                    e0 + new Vec3(0f, 0f, topZ), s0 + new Vec3(0f, 0f, topZ),
                    -t0, wall);
                b.Quad(
                    e1 + new Vec3(0f, 0f, bottomZ), s1 + new Vec3(0f, 0f, bottomZ),
                    s1 + new Vec3(0f, 0f, topZ), e1 + new Vec3(0f, 0f, topZ),
                    t1, wall);
            }

            return b.Build();
        }

        internal static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static float SafeHeight(float[,] heights, int row, int col, float fallback)
        {
            float v = heights[row, col];
            return IsFinite(v) ? v : fallback;
        }

        internal static int LerpArgb(int a, int b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            int rr = (int)(((a >> 16) & 0xFF) * (1f - t) + ((b >> 16) & 0xFF) * t);
            int gg = (int)(((a >> 8) & 0xFF) * (1f - t) + ((b >> 8) & 0xFF) * t);
            int bb = (int)((a & 0xFF) * (1f - t) + (b & 0xFF) * t);
            return unchecked((int)0xFF000000) | (rr << 16) | (gg << 8) | bb;
        }

        internal static int Shade(int argb, float factor)
        {
            int r = ClampByte((int)(((argb >> 16) & 0xFF) * factor));
            int g = ClampByte((int)(((argb >> 8) & 0xFF) * factor));
            int b = ClampByte((int)((argb & 0xFF) * factor));
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private static int ClampByte(int v)
        {
            return v < 0 ? 0 : (v > 255 ? 255 : v);
        }
    }

    internal sealed class MeshBuilder
    {
        private readonly List<Vec3> _positions = new List<Vec3>();
        private readonly List<Vec3> _normals = new List<Vec3>();
        private readonly List<int> _colors = new List<int>();
        private readonly List<int> _indices = new List<int>();

        public void Triangle(Vec3 a, Vec3 b, Vec3 c, Vec3 normal, int color)
        {
            int start = _positions.Count;
            Add(a, normal, color);
            Add(b, normal, color);
            Add(c, normal, color);
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
        }

        public void Quad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 normal, int color)
        {
            int start = _positions.Count;
            Add(a, normal, color);
            Add(b, normal, color);
            Add(c, normal, color);
            Add(d, normal, color);
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
            _indices.Add(start);
            _indices.Add(start + 2);
            _indices.Add(start + 3);
        }

        public void Quad(Vec3 a, Vec3 b, Vec3 c, Vec3 d, Vec3 normal, int colorA, int colorB, int colorC, int colorD)
        {
            int start = _positions.Count;
            Add(a, normal, colorA);
            Add(b, normal, colorB);
            Add(c, normal, colorC);
            Add(d, normal, colorD);
            _indices.Add(start);
            _indices.Add(start + 1);
            _indices.Add(start + 2);
            _indices.Add(start);
            _indices.Add(start + 2);
            _indices.Add(start + 3);
        }

        private void Add(Vec3 position, Vec3 normal, int color)
        {
            _positions.Add(position);
            _normals.Add(normal);
            _colors.Add(color);
        }

        public VogueMesh Build()
        {
            if (_positions.Count == 0)
            {
                return new VogueMesh();
            }

            Vec3 min = _positions[0];
            Vec3 max = _positions[0];
            for (int i = 1; i < _positions.Count; i++)
            {
                Vec3 p = _positions[i];
                if (p.X < min.X) min.X = p.X;
                if (p.Y < min.Y) min.Y = p.Y;
                if (p.Z < min.Z) min.Z = p.Z;
                if (p.X > max.X) max.X = p.X;
                if (p.Y > max.Y) max.Y = p.Y;
                if (p.Z > max.Z) max.Z = p.Z;
            }

            return new VogueMesh
            {
                Positions = _positions.ToArray(),
                Normals = _normals.ToArray(),
                Colors = _colors.ToArray(),
                Indices = _indices.ToArray(),
                BoundsMin = min,
                BoundsMax = max
            };
        }
    }
}
