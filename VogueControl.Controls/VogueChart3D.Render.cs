using System;
using System.Drawing;

namespace VogueControl
{
    public sealed partial class VogueChart3D
    {
        private static readonly Mat4 DataTransform = Mat4.RotationX(-(float)Math.PI * 0.5f);

        protected override void OnThemeChanged()
        {
            MarkSceneDirty();
        }

        protected override void BuildScene()
        {
            Scene.Clear();
            ApplyThemeToScene();
            ComputeRanges(out _xMin, out _xMax, out _yMin, out _yMax, out _zMin, out _zMax);
            _groundZ = _zMin <= 0f && _zMax >= 0f ? 0f : _zMin;
            if (_autoFramePending)
            {
                FrameData();
                _autoFramePending = false;
            }

            BuildAxesAndGrid();
            switch (_mode)
            {
                case VogueChart3DMode.Surface:
                    BuildSurface();
                    break;
                case VogueChart3DMode.Line:
                    BuildLines();
                    break;
                case VogueChart3DMode.Bar:
                    BuildBars();
                    break;
                case VogueChart3DMode.Scatter:
                    BuildScatter();
                    break;
            }
        }

        private void ApplyThemeToScene()
        {
            Scene.FogColor = Theme.BackgroundBottom.ToArgb();
            Scene.RimColor = new Vec3(
                Theme.Accent.R / 255f,
                Theme.Accent.G / 255f,
                Theme.Accent.B / 255f);
            Scene.RimIntensity = 0.55f;
            Scene.LightIntensity = 0.95f;
            Scene.AmbientIntensity = 0.55f;
        }

        private void BuildAxesAndGrid()
        {
            int axisColor = Theme.Axis.ToArgb();
            int gridColor = Blend(Theme.Grid, Theme.Axis, 0.45f);
            float xSpan = _xMax - _xMin;
            float ySpan = _yMax - _yMin;
            float zSpan = _zMax - _zMin;

            AddLine(new Vec3(_xMin, _yMin, _groundZ), new Vec3(_xMax, _yMin, _groundZ), 2f, axisColor, 0.0006f);
            AddLine(new Vec3(_xMin, _yMin, _groundZ), new Vec3(_xMin, _yMax, _groundZ), 2f, axisColor, 0.0006f);
            AddLine(new Vec3(_xMin, _yMax, _groundZ), new Vec3(_xMin, _yMax, _zMax), 2f, axisColor, 0.0006f);

            if (_showGrid)
            {
                int steps = Math.Max(1, _gridPlaneCount);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    float x = _xMin + xSpan * t;
                    float y = _yMin + ySpan * t;
                    AddLine(new Vec3(x, _yMin, _groundZ), new Vec3(x, _yMax, _groundZ), 1f, gridColor, 0.0004f);
                    AddLine(new Vec3(_xMin, y, _groundZ), new Vec3(_xMax, y, _groundZ), 1f, gridColor, 0.0004f);

                    float z = _zMin + zSpan * t;
                    AddLine(new Vec3(_xMin, _yMax, z), new Vec3(_xMin + xSpan * 0.014f, _yMax, z), 1f, gridColor, 0.0004f);
                }
            }
        }

        private static int Blend(Color a, Color b, float t)
        {
            t = t < 0f ? 0f : (t > 1f ? 1f : t);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t)).ToArgb();
        }

        private void BuildSurface()
        {
            if (_surface == null || _surface.Heights == null)
            {
                return;
            }

            Color low = _surface.LowColor.IsEmpty ? Theme.SeriesColor(2) : _surface.LowColor;
            Color high = _surface.HighColor.IsEmpty ? Theme.AccentSoft : _surface.HighColor;
            VogueMesh mesh = VogueMesh.BuildSurfaceGrid(
                _surface.Heights, _surface.XMin, _surface.XMax, _surface.YMin, _surface.YMax, low, high);
            if (mesh.TriangleCount == 0)
            {
                return;
            }

            Scene.Meshes.Add(new VogueMeshInstance
            {
                Mesh = mesh,
                Transform = DataTransform,
                Material = new VogueMaterial
                {
                    BaseColor = unchecked((int)0xFFFFFFFF),
                    Specular = 0.18f,
                    Shininess = 32f
                }
            });
        }

        private void BuildLines()
        {
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                int color = ResolveSeriesColor(series, s).ToArgb();
                for (int i = 0; i + 1 < series.Points.Count; i++)
                {
                    VoguePoint3D a = series.Points[i];
                    VoguePoint3D b = series.Points[i + 1];
                    if (!a.IsFinite || !b.IsFinite)
                    {
                        continue;
                    }
                    AddLine(new Vec3(a.X, a.Y, a.Z), new Vec3(b.X, b.Y, b.Z), _lineWidth, color, 0.0006f);
                }
            }
        }

        private void BuildBars()
        {
            float spacing = ComputeBarSpacing();
            float width = Math.Max(0.005f, _barWidth * spacing);
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                Color color = ResolveSeriesColor(series, s);
                for (int i = 0; i < series.Points.Count; i++)
                {
                    VoguePoint3D p = series.Points[i];
                    if (!p.IsFinite || Math.Abs(p.Z) < 1e-4f)
                    {
                        continue;
                    }
                    float bottom = Math.Min(0f, p.Z);
                    float top = Math.Max(0f, p.Z);
                    VogueMesh mesh = VogueMesh.BuildBox(
                        new Vec3(p.X, p.Y, (bottom + top) * 0.5f),
                        new Vec3(width, width, top - bottom),
                        color);
                    if (mesh.TriangleCount == 0)
                    {
                        continue;
                    }
                    Scene.Meshes.Add(new VogueMeshInstance
                    {
                        Mesh = mesh,
                        Transform = DataTransform,
                        Material = new VogueMaterial { BaseColor = unchecked((int)0xFFFFFFFF), Specular = 0.1f }
                    });
                }
            }
        }

        private void BuildScatter()
        {
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                Color color = ResolveSeriesColor(series, s);
                for (int i = 0; i < series.Points.Count; i++)
                {
                    VoguePoint3D p = series.Points[i];
                    if (!p.IsFinite)
                    {
                        continue;
                    }
                    Scene.Points.Add(new VoguePointSprite
                    {
                        Position = DataToWorld(p.X, p.Y, p.Z),
                        SizePixels = _scatterSize,
                        Color = color.ToArgb(),
                        BorderColor = Theme.Highlight.ToArgb()
                    });
                }
            }
        }

        private float ComputeBarSpacing()
        {
            float best = float.MaxValue;
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                for (int i = 1; i < series.Points.Count; i++)
                {
                    VoguePoint3D a = series.Points[i - 1];
                    VoguePoint3D b = series.Points[i];
                    if (!a.IsFinite || !b.IsFinite)
                    {
                        continue;
                    }
                    float dx = Math.Abs(b.X - a.X);
                    float dy = Math.Abs(b.Y - a.Y);
                    if (dx > 1e-4f && dx < best) best = dx;
                    if (dy > 1e-4f && dy < best) best = dy;
                }
            }
            return best == float.MaxValue ? 1f : best;
        }

        private Color ResolveSeriesColor(VogueSeries3D series, int index)
        {
            return series.Color.IsEmpty ? Theme.SeriesColor(index) : series.Color;
        }

        private void AddLine(Vec3 start, Vec3 end, float width, int color, float bias)
        {
            Scene.Lines.Add(new VogueLine3D
            {
                Start = DataToWorld(start.X, start.Y, start.Z),
                End = DataToWorld(end.X, end.Y, end.Z),
                WidthPixels = width,
                Color = color,
                DepthBias = bias
            });
        }
    }
}



