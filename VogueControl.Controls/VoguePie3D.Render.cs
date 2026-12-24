using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace VogueControl
{
    public sealed partial class VoguePie3D
    {
        private static readonly Mat4 DataTransform = Mat4.RotationX(-(float)Math.PI * 0.5f);
        private readonly Font _labelFont = new Font("Segoe UI", 8.5f);
        private readonly Font _titleFont = new Font("Segoe UI Semibold", 10.5f);
        private readonly Font _tooltipFont = new Font("Segoe UI", 9f);

        protected override void OnThemeChanged()
        {
            MarkSceneDirty();
        }

        protected override void BuildScene()
        {
            Scene.Clear();
            ApplyThemeToScene();
            ComputeSlices();
            EnsureGrowArray(_slices.Count);
            if (_autoFramePending)
            {
                FrameData();
                _autoFramePending = false;
            }
            BuildSlices();
        }

        private void ApplyThemeToScene()
        {
            Scene.FogColor = Theme.BackgroundBottom.ToArgb();
            Scene.RimColor = new Vec3(
                Theme.Accent.R / 255f,
                Theme.Accent.G / 255f,
                Theme.Accent.B / 255f);
            Scene.RimIntensity = 0.6f;
            Scene.LightIntensity = 1f;
            Scene.AmbientIntensity = 0.55f;
        }

        private void FrameData()
        {
            float radius = Radius + ExplodeDistance + HoverDistance;
            Camera.Frame(DataToWorld(0f, 0f, _thickness * 0.5f), radius);
        }

        private void BuildSlices()
        {
            float inner = _donutMode ? Radius * _innerRadiusRatio : 0f;
            for (int i = 0; i < _slices.Count; i++)
            {
                float sweep = _sliceSweep[i];
                if (sweep <= 1e-5f)
                {
                    continue;
                }

                VogueSlice slice = _slices[i];
                float grow = i < _grow.Length ? _grow[i] : 0f;
                float growDistance = _hoverGrow ? grow * HoverDistance : 0f;
                float growScale = _hoverGrow ? 1f + grow * HoverScale : 1f;
                float offsetDistance = (slice.Exploded ? ExplodeDistance : 0f) + growDistance;
                float mid = _sliceStart[i] + sweep * 0.5f;
                Vec3 offset = new Vec3(
                    (float)Math.Cos(mid) * offsetDistance,
                    (float)Math.Sin(mid) * offsetDistance,
                    0f);

                int segments = Math.Max(3, (int)Math.Round(48f * sweep / (float)(Math.PI * 2.0)));
                if (Math.Abs(sweep) >= (float)(Math.PI * 2.0) - 0.001f)
                {
                    segments = 48;
                }

                VogueMesh mesh = VogueMesh.BuildDisc(
                    inner, Radius, _thickness, 0f, _sliceStart[i], sweep, segments, ResolveSliceColor(i));
                if (mesh.TriangleCount == 0)
                {
                    continue;
                }

                Scene.Meshes.Add(new VogueMeshInstance
                {
                    Mesh = mesh,
                    Transform = Mat4.Multiply(
                        Mat4.Multiply(Mat4.Scale(growScale, growScale, 1f), Mat4.Translation(offset)),
                        DataTransform),
                    Material = new VogueMaterial
                    {
                        BaseColor = unchecked((int)0xFFFFFFFF),
                        Specular = 0.12f,
                        Shininess = 24f,
                        DoubleSided = true
                    }
                });
            }
        }

        private Color ResolveSliceColor(int index)
        {
            Color color = _slices[index].Color;
            return color.IsEmpty ? Theme.SeriesColor(index) : color;
        }

        private static Vec3 DataToWorld(float x, float y, float z)
        {
            return new Vec3(x, z, -y);
        }

        protected override bool HitTest(Point location, out object tag)
        {
            tag = null;
            if (!HasData())
            {
                return false;
            }
            Camera.GetWorldRay(location.X, location.Y, ClientSize.Width, ClientSize.Height, out Vec3 origin, out Vec3 direction);
            if (Math.Abs(direction.Y) < 1e-5f)
            {
                return false;
            }
            float t = (_thickness - origin.Y) / direction.Y;
            if (t <= 0f)
            {
                return false;
            }

            Vec3 world = origin + direction * t;
            float dataX = world.X;
            float dataY = -world.Z;
            float radius = (float)Math.Sqrt(dataX * dataX + dataY * dataY);
            float inner = _donutMode ? Radius * _innerRadiusRatio : 0f;
            float outer = Radius + ExplodeDistance + HoverDistance;
            if (radius < inner * 0.98f || radius > outer * 1.02f)
            {
                return false;
            }

            int index = FindSliceAtAngle((float)Math.Atan2(dataY, dataX));
            if (index < 0)
            {
                return false;
            }
            tag = index;
            return true;
        }

        protected override void DrawOverlay(Graphics g, int width, int height)
        {
            if (!HasData())
            {
                DrawEmptyState(g, width, height);
            }
            else
            {
                if (_showLabels)
                {
                    DrawSliceLabels(g, width, height);
                }
                if (HoverTag is int hover && hover >= 0 && hover < _slices.Count)
                {
                    DrawTooltip(g, width, height, hover);
                }
            }
            DrawBorder(g, width, height);
        }

        private void DrawEmptyState(Graphics g, int width, int height)
        {
            string text = "No data";
            using (Brush brush = new SolidBrush(Theme.TextMuted))
            {
                SizeF size = g.MeasureString(text, _titleFont);
                g.DrawString(text, _titleFont, brush, (width - size.Width) * 0.5f, (height - size.Height) * 0.5f);
            }
        }

        private void DrawSliceLabels(Graphics g, int width, int height)
        {
            float inner = _donutMode ? Radius * _innerRadiusRatio : 0f;
            List<RectangleF> placed = new List<RectangleF>();
            for (int i = 0; i < _slices.Count; i++)
            {
                float sweep = _sliceSweep[i];
                if (sweep <= 1e-5f)
                {
                    continue;
                }
                float grow = i < _grow.Length ? _grow[i] : 0f;
                float growDistance = _hoverGrow ? grow * HoverDistance : 0f;
                float growScale = _hoverGrow ? 1f + grow * HoverScale : 1f;
                float offset = (_slices[i].Exploded ? ExplodeDistance : 0f) + growDistance;
                float mid = _sliceStart[i] + sweep * 0.5f;
                float radius = (inner + (Radius - inner) * 0.62f) * growScale + offset;
                float dataX = (float)Math.Cos(mid) * radius;
                float dataY = (float)Math.Sin(mid) * radius;
                Vec3 world = DataToWorld(dataX, dataY, _thickness * 1.01f);
                if (!Camera.WorldToScreen(world, width, height, out float sx, out float sy, out float depth))
                {
                    continue;
                }

                string label = _slices[i].Label;
                if (string.IsNullOrEmpty(label))
                {
                    label = "Slice " + (i + 1);
                }
                string percent = (_slicePercent[i] * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
                string text = label + "  " + percent;
                SizeF size = g.MeasureString(text, _labelFont);
                RectangleF bounds = new RectangleF(
                    sx - size.Width * 0.5f,
                    sy + 4f,
                    size.Width,
                    size.Height);

                bool overlaps = false;
                for (int p = 0; p < placed.Count; p++)
                {
                    RectangleF other = placed[p];
                    other.Inflate(6f, 2f);
                    if (other.IntersectsWith(bounds))
                    {
                        overlaps = true;
                        break;
                    }
                }
                if (overlaps)
                {
                    continue;
                }
                placed.Add(bounds);

                using (Brush brush = new SolidBrush(Theme.Text))
                using (Brush plate = new SolidBrush(Color.FromArgb(150, 8, 8, 12)))
                using (Pen platePen = new Pen(Color.FromArgb(60, Theme.Accent)))
                {
                    RectangleF box = new RectangleF(
                        bounds.X - 5f, bounds.Y - 2f, bounds.Width + 10f, bounds.Height + 4f);
                    g.FillRectangle(plate, box);
                    g.DrawRectangle(platePen, box.X, box.Y, box.Width, box.Height);
                    g.DrawString(text, _labelFont, brush, bounds.X, bounds.Y);
                }
            }
        }

        private void DrawTooltip(Graphics g, int width, int height, int index)
        {
            VogueSlice slice = _slices[index];
            string label = string.IsNullOrEmpty(slice.Label) ? "Slice " + (index + 1) : slice.Label;
            string value = slice.Value.ToString("0.##", CultureInfo.InvariantCulture);
            string percent = (_slicePercent[index] * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";

            SizeF titleSize = g.MeasureString(label, _tooltipFont);
            SizeF bodySize = g.MeasureString(value + "   " + percent, _tooltipFont);
            float boxWidth = Math.Max(titleSize.Width, bodySize.Width) + 22f;
            float boxHeight = titleSize.Height + bodySize.Height + 22f;
            float x = HoverPoint.X + 18f;
            float y = HoverPoint.Y + 18f;
            if (x + boxWidth > width - 6f) x = HoverPoint.X - boxWidth - 18f;
            if (y + boxHeight > height - 6f) y = height - boxHeight - 6f;
            if (x < 6f) x = 6f;
            if (y < 6f) y = 6f;

            using (Brush background = new SolidBrush(Color.FromArgb(238, Theme.Surface)))
            using (Pen border = new Pen(Color.FromArgb(120, Theme.Accent)))
            using (Brush titleBrush = new SolidBrush(Theme.AccentSoft))
            using (Brush bodyBrush = new SolidBrush(Theme.Text))
            {
                g.FillRectangle(background, x, y, boxWidth, boxHeight);
                g.DrawRectangle(border, x, y, boxWidth, boxHeight);
                g.DrawString(label, _tooltipFont, titleBrush, x + 11f, y + 8f);
                g.DrawString(value + "   " + percent, _tooltipFont, bodyBrush, x + 11f, y + 12f + titleSize.Height);
            }
        }

        private void DrawBorder(Graphics g, int width, int height)
        {
            using (Pen pen = new Pen(Theme.Surface))
            {
                g.DrawRectangle(pen, 0, 0, width - 1, height - 1);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _labelFont.Dispose();
                _titleFont.Dispose();
                _tooltipFont.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

