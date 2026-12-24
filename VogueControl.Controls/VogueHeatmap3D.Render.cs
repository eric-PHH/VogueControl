using System;
using System.Drawing;

namespace VogueControl
{
    public sealed partial class VogueHeatmap3D
    {
        private static readonly int GridLineColor = Color.FromArgb(120, 255, 255, 255).ToArgb();
        private static readonly int BorderColor = Color.FromArgb(200, 255, 255, 255).ToArgb();

        protected override void BuildScene()
        {
            Scene.Clear();
            _mesh = null;
            if (!HasData())
            {
                return;
            }

            if (_autoFramePending)
            {
                FrameData();
                _autoFramePending = false;
            }

            float[,] data = Decimate(_values, _maxCells);
            _mesh = VogueMesh.BuildHeatmap(
                data, _xMin, _xMax, _yMin, _yMax,
                _colorMap ?? VogueColorMap.BlackGold(),
                _effectiveValueMin, _effectiveValueMax);

            if (_mesh.TriangleCount > 0)
            {
                VogueMeshInstance instance = new VogueMeshInstance { Mesh = _mesh };
                instance.Material.Unlit = true;
                instance.Material.Specular = 0f;
                Scene.Meshes.Add(instance);
            }

            BuildGrid();
        }

        private static float[,] Decimate(float[,] source, int maxCells)
        {
            int rows = source.GetLength(0);
            int cols = source.GetLength(1);
            if (rows <= maxCells && cols <= maxCells)
            {
                return source;
            }

            int targetRows = Math.Min(rows, maxCells);
            int targetCols = Math.Min(cols, maxCells);
            float[,] reduced = new float[targetRows, targetCols];
            for (int r = 0; r < targetRows; r++)
            {
                int r0 = (int)((long)r * rows / targetRows);
                int r1 = (int)((long)(r + 1) * rows / targetRows);
                if (r1 <= r0) r1 = r0 + 1;
                if (r1 > rows) r1 = rows;

                for (int c = 0; c < targetCols; c++)
                {
                    int c0 = (int)((long)c * cols / targetCols);
                    int c1 = (int)((long)(c + 1) * cols / targetCols);
                    if (c1 <= c0) c1 = c0 + 1;
                    if (c1 > cols) c1 = cols;

                    float sum = 0f;
                    int count = 0;
                    for (int rr = r0; rr < r1; rr++)
                    {
                        for (int cc = c0; cc < c1; cc++)
                        {
                            float v = source[rr, cc];
                            if (!VogueMesh.IsFinite(v))
                            {
                                continue;
                            }
                            sum += v;
                            count++;
                        }
                    }
                    reduced[r, c] = count > 0 ? sum / count : float.NaN;
                }
            }
            return reduced;
        }

        private void BuildGrid()
        {
            float lift = 0.004f;
            int axisColor = Color.FromArgb(210, Color.FromArgb(Blend(Theme.Axis, Theme.TextMuted, 0.6f))).ToArgb();
            int gridColor = Blend(Theme.Grid, Theme.Axis, 0.45f);

            Scene.Lines.Add(new VogueLine3D
            {
                Start = new Vec3(_xMin, lift, -_yMin),
                End = new Vec3(_xMax, lift, -_yMin),
                WidthPixels = 1.6f,
                Color = axisColor,
                DepthBias = -0.0006f
            });
            Scene.Lines.Add(new VogueLine3D
            {
                Start = new Vec3(_xMin, lift, -_yMin),
                End = new Vec3(_xMin, lift, -_yMax),
                WidthPixels = 1.6f,
                Color = axisColor,
                DepthBias = -0.0006f
            });

            if (!_showGrid)
            {
                return;
            }

            int steps = Math.Max(1, _gridPlaneCount);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = _xMin + (_xMax - _xMin) * t;
                float y = _yMin + (_yMax - _yMin) * t;
                Scene.Lines.Add(new VogueLine3D
                {
                    Start = new Vec3(x, lift, -_yMin),
                    End = new Vec3(x, lift, -_yMax),
                    WidthPixels = 1f,
                    Color = gridColor,
                    DepthBias = -0.0004f
                });
                Scene.Lines.Add(new VogueLine3D
                {
                    Start = new Vec3(_xMin, lift, -y),
                    End = new Vec3(_xMax, lift, -y),
                    WidthPixels = 1f,
                    Color = gridColor,
                    DepthBias = -0.0004f
                });
            }
        }

        private static int Blend(Color a, Color b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Color.FromArgb(
                255,
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t)).ToArgb();
        }
    }
}

