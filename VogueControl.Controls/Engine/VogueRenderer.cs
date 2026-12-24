using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace VogueControl
{
    public sealed class VogueRenderer : IDisposable
    {
        private int _width;
        private int _height;
        private int[] _color = Array.Empty<int>();
        private float[] _depth = Array.Empty<float>();
        private Bitmap _buffer;
        private readonly List<ProjectedTriangle> _opaque = new List<ProjectedTriangle>(8192);
        private readonly List<ProjectedTriangle> _transparent = new List<ProjectedTriangle>(2048);
        private Vec3[] _scratchPosition = Array.Empty<Vec3>();
        private Vec3[] _scratchNormal = Array.Empty<Vec3>();
        private int[] _scratchColor = Array.Empty<int>();
        private readonly ClipVertex[] _clipInput = new ClipVertex[3];
        private readonly ClipVertex[] _clipOutput = new ClipVertex[8];
        private readonly VogueMaterial _fallbackMaterial = new VogueMaterial();

        public int Width { get { return _width; } }
        public int Height { get { return _height; } }
        public int TriangleCount { get; private set; }
        public double LastRenderMilliseconds { get; private set; }

        private struct ClipVertex
        {
            public Vec3 View;
            public int Color;
        }

        private struct ProjectedVertex
        {
            public float X;
            public float Y;
            public float Depth;
            public int Color;
        }

        private struct ProjectedTriangle
        {
            public ProjectedVertex A;
            public ProjectedVertex B;
            public ProjectedVertex C;
            public bool Transparent;
            public float SortDepth;
        }

        public void Render(
            VogueScene scene, VogueCamera camera, VogueTheme theme,
            int targetWidth, int targetHeight, float supersample, Bitmap target)
        {
            if (scene == null || camera == null || target == null || targetWidth <= 0 || targetHeight <= 0)
            {
                return;
            }

            Stopwatch watch = Stopwatch.StartNew();
            float scale = supersample;
            if (scale < 1f) scale = 1f;
            if (scale > 2f) scale = 2f;
            int w = Math.Max(1, (int)(targetWidth * scale));
            int h = Math.Max(1, (int)(targetHeight * scale));
            EnsureSize(w, h);

            VogueTheme effectiveTheme = theme ?? new VogueTheme();
            Clear(effectiveTheme);
            _opaque.Clear();
            _transparent.Clear();

            Mat4 view = camera.ViewMatrix;
            Mat4 projection = camera.GetProjectionMatrix(w, h);
            Vec3 light = scene.LightDirection.Normalize();

            for (int i = 0; i < scene.Meshes.Count; i++)
            {
                VogueMeshInstance instance = scene.Meshes[i];
                if (instance != null && instance.Mesh != null)
                {
                    EmitMesh(scene, camera, instance, view, projection, w, h, light);
                }
            }
            for (int i = 0; i < scene.Lines.Count; i++)
            {
                EmitLine(camera, scene.Lines[i], view, projection, w, h);
            }
            for (int i = 0; i < scene.Points.Count; i++)
            {
                EmitPoint(camera, scene.Points[i], view, projection, w, h);
            }

            for (int i = 0; i < _opaque.Count; i++)
            {
                Rasterize(_opaque[i]);
            }
            _transparent.Sort(CompareTransparent);
            for (int i = 0; i < _transparent.Count; i++)
            {
                Rasterize(_transparent[i]);
            }

            TriangleCount = _opaque.Count + _transparent.Count;
            Blit(target, targetWidth, targetHeight);
            watch.Stop();
            LastRenderMilliseconds = watch.Elapsed.TotalMilliseconds;
        }

        private static int CompareTransparent(ProjectedTriangle a, ProjectedTriangle b)
        {
            return b.SortDepth.CompareTo(a.SortDepth);
        }

        private void EnsureSize(int width, int height)
        {
            if (_width == width && _height == height && _buffer != null)
            {
                return;
            }
            _width = width;
            _height = height;
            _color = new int[width * height];
            _depth = new float[width * height];
            if (_buffer != null)
            {
                _buffer.Dispose();
            }
            _buffer = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        }

        private void EnsureScratch(int count)
        {
            if (_scratchPosition.Length >= count)
            {
                return;
            }
            _scratchPosition = new Vec3[count];
            _scratchNormal = new Vec3[count];
            _scratchColor = new int[count];
        }

        private void Clear(VogueTheme theme)
        {
            int top = theme.BackgroundTop.ToArgb();
            int bottom = theme.BackgroundBottom.ToArgb();
            for (int y = 0; y < _height; y++)
            {
                float t = _height > 1 ? y / (float)(_height - 1) : 0f;
                int color = VogueMesh.LerpArgb(top, bottom, t);
                int offset = y * _width;
                for (int x = 0; x < _width; x++)
                {
                    _color[offset + x] = color;
                    _depth[offset + x] = 1f;
                }
            }
        }

        private void EmitMesh(
            VogueScene scene, VogueCamera camera, VogueMeshInstance instance,
            Mat4 view, Mat4 projection, int width, int height, Vec3 light)
        {
            VogueMesh mesh = instance.Mesh;
            Mat4 transform = instance.Transform;
            VogueMaterial material = instance.Material ?? _fallbackMaterial;
            Vec3 cameraPosition = camera.Position;
            int vertexCount = mesh.Positions.Length;
            EnsureScratch(vertexCount);
            bool hasNormals = mesh.Normals != null && mesh.Normals.Length == vertexCount;
            bool hasColors = mesh.Colors != null && mesh.Colors.Length == vertexCount;

            for (int i = 0; i < vertexCount; i++)
            {
                Vec3 world = transform.TransformPoint(mesh.Positions[i]);
                Vec3 normal = hasNormals
                    ? transform.TransformDirection(mesh.Normals[i]).Normalize()
                    : Vec3.UnitZ;
                Vec3 toCamera = (cameraPosition - world).Normalize();
                if (material.DoubleSided && Vec3.Dot(normal, toCamera) < 0f)
                {
                    normal = -normal;
                }
                int meshColor = hasColors ? mesh.Colors[i] : unchecked((int)0xFFFFFFFF);
                _scratchPosition[i] = world;
                _scratchNormal[i] = normal;
                _scratchColor[i] = LitColor(scene, material, normal, toCamera, meshColor, world, cameraPosition, light);
            }

            int[] indices = mesh.Indices;
            for (int i = 0; i + 2 < indices.Length; i += 3)
            {
                int i0 = indices[i];
                int i1 = indices[i + 1];
                int i2 = indices[i + 2];
                if (i0 >= vertexCount || i1 >= vertexCount || i2 >= vertexCount)
                {
                    continue;
                }

                Vec3 p0 = _scratchPosition[i0];
                Vec3 p1 = _scratchPosition[i1];
                Vec3 p2 = _scratchPosition[i2];
                Vec3 faceNormal = Vec3.Cross(p1 - p0, p2 - p0);
                if (faceNormal.LengthSquared < 1e-12f)
                {
                    continue;
                }
                faceNormal = faceNormal.Normalize();
                Vec3 centroid = (p0 + p1 + p2) * 0.3333333f;
                Vec3 toCamera = (cameraPosition - centroid).Normalize();
                if (!material.DoubleSided && Vec3.Dot(faceNormal, toCamera) < 0f)
                {
                    continue;
                }

                _clipInput[0] = new ClipVertex { View = view.TransformPoint(p0), Color = _scratchColor[i0] };
                _clipInput[1] = new ClipVertex { View = view.TransformPoint(p1), Color = _scratchColor[i1] };
                _clipInput[2] = new ClipVertex { View = view.TransformPoint(p2), Color = _scratchColor[i2] };
                int clipped = ClipPolygon(_clipInput, 3, camera.NearPlane, _clipOutput);
                if (clipped < 3)
                {
                    continue;
                }

                bool transparent = material.Opacity < 0.999f;
                for (int j = 1; j < clipped - 1; j++)
                {
                    AddProjected(_clipOutput[0], _clipOutput[j], _clipOutput[j + 1], projection, width, height, transparent);
                }
            }
        }

        private static int LitColor(
            VogueScene scene, VogueMaterial material, Vec3 normal, Vec3 toCamera,
            int meshColor, Vec3 worldPosition, Vec3 cameraPosition, Vec3 light)
        {
            Vec3 baseColor = ColorToVec(material.BaseColor);
            Vec3 tint = ColorToVec(meshColor == 0 ? unchecked((int)0xFFFFFFFF) : meshColor);
            baseColor = new Vec3(baseColor.X * tint.X, baseColor.Y * tint.Y, baseColor.Z * tint.Z);

            Vec3 lit;
            if (material.Unlit)
            {
                lit = baseColor;
            }
            else
            {
                float ndl = Math.Max(0f, Vec3.Dot(normal, -light));
                Vec3 ambient = scene.AmbientColor * scene.AmbientIntensity;
                Vec3 diffuse = scene.LightColor * (ndl * scene.LightIntensity);
                lit = new Vec3(
                    baseColor.X * (ambient.X + diffuse.X),
                    baseColor.Y * (ambient.Y + diffuse.Y),
                    baseColor.Z * (ambient.Z + diffuse.Z));

                float rim = (float)Math.Pow(1f - Math.Max(0f, Vec3.Dot(normal, toCamera)), 2f);
                lit = lit + scene.RimColor * (rim * scene.RimIntensity);

                if (material.Specular > 0f)
                {
                    Vec3 halfVector = (toCamera + (-light)).Normalize();
                    float spec = (float)Math.Pow(Math.Max(0f, Vec3.Dot(normal, halfVector)), Math.Max(1f, material.Shininess));
                    lit = lit + new Vec3(spec * material.Specular, spec * material.Specular, spec * material.Specular);
                }
            }

            float distance = (worldPosition - cameraPosition).Length();
            float fog = scene.FogEnd > scene.FogStart
                ? (distance - scene.FogStart) / (scene.FogEnd - scene.FogStart)
                : 0f;
            if (fog < 0f) fog = 0f;
            if (fog > 1f) fog = 1f;
            Vec3 fogColor = ColorToVec(scene.FogColor);
            lit = new Vec3(
                lit.X * (1f - fog) + fogColor.X * fog,
                lit.Y * (1f - fog) + fogColor.Y * fog,
                lit.Z * (1f - fog) + fogColor.Z * fog);

            return PackColor(lit, material.Opacity);
        }

        private static Vec3 ColorToVec(int argb)
        {
            return new Vec3(
                ((argb >> 16) & 0xFF) / 255f,
                ((argb >> 8) & 0xFF) / 255f,
                (argb & 0xFF) / 255f);
        }

        private static int PackColor(Vec3 color, float alpha)
        {
            int r = ClampByte((int)(Clamp01(color.X) * 255f));
            int g = ClampByte((int)(Clamp01(color.Y) * 255f));
            int b = ClampByte((int)(Clamp01(color.Z) * 255f));
            int a = ClampByte((int)(Clamp01(alpha) * 255f));
            return unchecked((int)((uint)a << 24 | (uint)r << 16 | (uint)g << 8 | (uint)b));
        }

        private static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        private static int ClampByte(int v)
        {
            return v < 0 ? 0 : (v > 255 ? 255 : v);
        }

        private static int ClipPolygon(ClipVertex[] input, int count, float near, ClipVertex[] output)
        {
            int outCount = 0;
            ClipVertex previous = input[count - 1];
            bool previousInside = previous.View.Z <= -near;
            for (int i = 0; i < count; i++)
            {
                ClipVertex current = input[i];
                bool currentInside = current.View.Z <= -near;
                if (currentInside != previousInside)
                {
                    float denominator = current.View.Z - previous.View.Z;
                    float t = Math.Abs(denominator) > 1e-9f
                        ? (-near - previous.View.Z) / denominator
                        : 0f;
                    Vec3 point = previous.View + (current.View - previous.View) * t;
                    output[outCount++] = new ClipVertex
                    {
                        View = point,
                        Color = LerpColor(previous.Color, current.Color, t)
                    };
                }
                if (currentInside)
                {
                    output[outCount++] = current;
                }
                previous = current;
                previousInside = currentInside;
            }
            return outCount;
        }

        private void AddProjected(
            ClipVertex a, ClipVertex b, ClipVertex c,
            Mat4 projection, int width, int height, bool transparent)
        {
            if (!Project(a, projection, width, height, out ProjectedVertex pa)) return;
            if (!Project(b, projection, width, height, out ProjectedVertex pb)) return;
            if (!Project(c, projection, width, height, out ProjectedVertex pc)) return;
            Enqueue(pa, pb, pc, transparent);
        }

        private static bool Project(
            ClipVertex vertex, Mat4 projection, int width, int height, out ProjectedVertex projected)
        {
            projected = new ProjectedVertex();
            float clipW = -vertex.View.Z;
            if (clipW <= 1e-5f)
            {
                return false;
            }
            Vec3 clip = projection.TransformPoint(vertex.View);
            float nx = clip.X / clipW;
            float ny = clip.Y / clipW;
            float nz = clip.Z / clipW;
            projected.X = (nx + 1f) * 0.5f * width;
            projected.Y = (1f - ny) * 0.5f * height;
            projected.Depth = nz;
            projected.Color = vertex.Color;
            return true;
        }

        private static bool ProjectView(
            Vec3 viewPosition, Mat4 projection, int width, int height, out ProjectedVertex projected)
        {
            projected = new ProjectedVertex();
            float clipW = -viewPosition.Z;
            if (clipW <= 1e-5f)
            {
                return false;
            }
            Vec3 clip = projection.TransformPoint(viewPosition);
            float nx = clip.X / clipW;
            float ny = clip.Y / clipW;
            float nz = clip.Z / clipW;
            projected.X = (nx + 1f) * 0.5f * width;
            projected.Y = (1f - ny) * 0.5f * height;
            projected.Depth = nz;
            return true;
        }

        private void Enqueue(ProjectedVertex a, ProjectedVertex b, ProjectedVertex c, bool transparent)
        {
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (Math.Abs(area) < 0.01f)
            {
                return;
            }
            ProjectedTriangle triangle = new ProjectedTriangle
            {
                A = a,
                B = b,
                C = c,
                Transparent = transparent,
                SortDepth = (a.Depth + b.Depth + c.Depth) / 3f
            };
            if (transparent)
            {
                _transparent.Add(triangle);
            }
            else
            {
                _opaque.Add(triangle);
            }
        }

        private void EmitLine(
            VogueCamera camera, VogueLine3D line,
            Mat4 view, Mat4 projection, int width, int height)
        {
            Vec3 a = view.TransformPoint(line.Start);
            Vec3 b = view.TransformPoint(line.End);
            float near = camera.NearPlane;
            if (a.Z > -near && b.Z > -near)
            {
                return;
            }
            if (a.Z > -near)
            {
                float t = (-near - a.Z) / (b.Z - a.Z);
                a = a + (b - a) * t;
            }
            else if (b.Z > -near)
            {
                float t = (-near - b.Z) / (a.Z - b.Z);
                b = b + (a - b) * t;
            }
            if (!ProjectView(a, projection, width, height, out ProjectedVertex pa)) return;
            if (!ProjectView(b, projection, width, height, out ProjectedVertex pb)) return;

            float dx = pb.X - pa.X;
            float dy = pb.Y - pa.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 0.01f)
            {
                return;
            }
            float half = Math.Max(0.5f, line.WidthPixels * 0.5f);
            float px = -dy / length * half;
            float py = dx / length * half;
            float da = Math.Max(0f, pa.Depth - line.DepthBias);
            float db = Math.Max(0f, pb.Depth - line.DepthBias);
            int color = line.Color;
            ProjectedVertex a0 = new ProjectedVertex { X = pa.X - px, Y = pa.Y - py, Depth = da, Color = color };
            ProjectedVertex a1 = new ProjectedVertex { X = pa.X + px, Y = pa.Y + py, Depth = da, Color = color };
            ProjectedVertex b0 = new ProjectedVertex { X = pb.X - px, Y = pb.Y - py, Depth = db, Color = color };
            ProjectedVertex b1 = new ProjectedVertex { X = pb.X + px, Y = pb.Y + py, Depth = db, Color = color };
            bool transparent = ((color >> 24) & 0xFF) < 250;
            Enqueue(a0, a1, b1, transparent);
            Enqueue(a0, b1, b0, transparent);
        }

        private void EmitPoint(
            VogueCamera camera, VoguePointSprite sprite,
            Mat4 view, Mat4 projection, int width, int height)
        {
            Vec3 viewPosition = view.TransformPoint(sprite.Position);
            if (viewPosition.Z > -camera.NearPlane)
            {
                return;
            }
            if (!ProjectView(viewPosition, projection, width, height, out ProjectedVertex center))
            {
                return;
            }
            float half = Math.Max(1f, sprite.SizePixels * 0.5f);
            float depth = Math.Max(0f, center.Depth - sprite.DepthBias);
            int border = sprite.BorderColor;
            if (((border >> 24) & 0xFF) > 0)
            {
                EnqueueQuad(center.X, center.Y, half + 1.5f, Math.Min(1f, depth + 0.0008f), border);
            }
            EnqueueQuad(center.X, center.Y, half, depth, sprite.Color);
        }

        private void EnqueueQuad(float centerX, float centerY, float half, float depth, int color)
        {
            ProjectedVertex a = new ProjectedVertex { X = centerX - half, Y = centerY - half, Depth = depth, Color = color };
            ProjectedVertex b = new ProjectedVertex { X = centerX + half, Y = centerY - half, Depth = depth, Color = color };
            ProjectedVertex c = new ProjectedVertex { X = centerX + half, Y = centerY + half, Depth = depth, Color = color };
            ProjectedVertex d = new ProjectedVertex { X = centerX - half, Y = centerY + half, Depth = depth, Color = color };
            bool transparent = ((color >> 24) & 0xFF) < 250;
            Enqueue(a, b, c, transparent);
            Enqueue(a, c, d, transparent);
        }

        private void Rasterize(ProjectedTriangle triangle)
        {
            ProjectedVertex a = triangle.A;
            ProjectedVertex b = triangle.B;
            ProjectedVertex c = triangle.C;

            float area = Edge(a, b, c.X, c.Y);
            if (area < 0f)
            {
                ProjectedVertex tmp = b;
                b = c;
                c = tmp;
                area = -area;
            }
            if (area < 1e-4f)
            {
                return;
            }

            float minXf = Math.Min(a.X, Math.Min(b.X, c.X));
            float maxXf = Math.Max(a.X, Math.Max(b.X, c.X));
            float minYf = Math.Min(a.Y, Math.Min(b.Y, c.Y));
            float maxYf = Math.Max(a.Y, Math.Max(b.Y, c.Y));
            int minX = Math.Max(0, (int)Math.Floor(minXf));
            int maxX = Math.Min(_width - 1, (int)Math.Ceiling(maxXf));
            int minY = Math.Max(0, (int)Math.Floor(minYf));
            int maxY = Math.Min(_height - 1, (int)Math.Ceiling(maxYf));

            for (int y = minY; y <= maxY; y++)
            {
                int rowOffset = y * _width;
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float w0 = Edge(b, c, px, py) / area;
                    float w1 = Edge(c, a, px, py) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < 0f || w1 < 0f || w2 < 0f)
                    {
                        continue;
                    }

                    float depth = a.Depth * w0 + b.Depth * w1 + c.Depth * w2;
                    int index = rowOffset + x;
                    if (depth > _depth[index] + 1e-6f)
                    {
                        continue;
                    }

                    int color = LerpColor3(a.Color, b.Color, c.Color, w0, w1, w2);
                    if (triangle.Transparent)
                    {
                        int alpha = (color >> 24) & 0xFF;
                        if (alpha == 0)
                        {
                            continue;
                        }
                        _color[index] = Blend(color, _color[index], alpha);
                    }
                    else
                    {
                        _color[index] = color;
                        _depth[index] = depth;
                    }
                }
            }
        }

        private static float Edge(ProjectedVertex a, ProjectedVertex b, float px, float py)
        {
            return (b.X - a.X) * (py - a.Y) - (b.Y - a.Y) * (px - a.X);
        }

        private static int LerpColor(int a, int b, float t)
        {
            int aa = (int)(((a >> 24) & 0xFF) * (1f - t) + ((b >> 24) & 0xFF) * t);
            int rr = (int)(((a >> 16) & 0xFF) * (1f - t) + ((b >> 16) & 0xFF) * t);
            int gg = (int)(((a >> 8) & 0xFF) * (1f - t) + ((b >> 8) & 0xFF) * t);
            int bb = (int)((a & 0xFF) * (1f - t) + (b & 0xFF) * t);
            return (aa << 24) | (rr << 16) | (gg << 8) | bb;
        }

        private static int LerpColor3(int c0, int c1, int c2, float w0, float w1, float w2)
        {
            int aa = ClampByte((int)(((c0 >> 24) & 0xFF) * w0 + ((c1 >> 24) & 0xFF) * w1 + ((c2 >> 24) & 0xFF) * w2));
            int rr = ClampByte((int)(((c0 >> 16) & 0xFF) * w0 + ((c1 >> 16) & 0xFF) * w1 + ((c2 >> 16) & 0xFF) * w2));
            int gg = ClampByte((int)(((c0 >> 8) & 0xFF) * w0 + ((c1 >> 8) & 0xFF) * w1 + ((c2 >> 8) & 0xFF) * w2));
            int bb = ClampByte((int)((c0 & 0xFF) * w0 + (c1 & 0xFF) * w1 + (c2 & 0xFF) * w2));
            return (aa << 24) | (rr << 16) | (gg << 8) | bb;
        }

        private static int Blend(int source, int destination, int alpha)
        {
            int sr = (source >> 16) & 0xFF;
            int sg = (source >> 8) & 0xFF;
            int sb = source & 0xFF;
            int dr = (destination >> 16) & 0xFF;
            int dg = (destination >> 8) & 0xFF;
            int db = destination & 0xFF;
            int r = (sr * alpha + dr * (255 - alpha)) / 255;
            int g = (sg * alpha + dg * (255 - alpha)) / 255;
            int b = (sb * alpha + db * (255 - alpha)) / 255;
            return unchecked((int)0xFF000000) | (r << 16) | (g << 8) | b;
        }

        private void Blit(Bitmap target, int targetWidth, int targetHeight)
        {
            CopyBuffer(_buffer);
            if (target.Width == _width && target.Height == _height)
            {
                if (target != _buffer)
                {
                    CopyBuffer(target);
                }
                return;
            }
            using (Graphics g = Graphics.FromImage(target))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(_buffer, new Rectangle(0, 0, targetWidth, targetHeight));
            }
        }

        private void CopyBuffer(Bitmap target)
        {
            BitmapData data = target.LockBits(
                new Rectangle(0, 0, _width, _height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < _height; y++)
                {
                    IntPtr destination = IntPtr.Add(data.Scan0, y * data.Stride);
                    Marshal.Copy(_color, y * _width, destination, _width);
                }
            }
            finally
            {
                target.UnlockBits(data);
            }
        }

        public void Dispose()
        {
            if (_buffer != null)
            {
                _buffer.Dispose();
                _buffer = null;
            }
            _color = Array.Empty<int>();
            _depth = Array.Empty<float>();
            _opaque.Clear();
            _transparent.Clear();
        }
    }
}
