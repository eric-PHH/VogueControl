using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;

namespace VogueControl
{
    public sealed partial class VogueHeatmap3D
    {
        private readonly Font _labelFont = new Font("Segoe UI", 8.5f);
        private readonly Font _titleFont = new Font("Segoe UI Semibold", 10.5f);
        private readonly Font _tooltipFont = new Font("Segoe UI", 9f);
        private readonly List<RectangleF> _placedLabels = new List<RectangleF>();

        protected override void DrawOverlay(Graphics g, int width, int height)
        {
            if (!HasData())
            {
                DrawEmptyState(g, width, height);
                DrawBorder(g, width, height);
                return;
            }

            PointF plotCenter;
            if (!Project(DataToWorld((_xMin + _xMax) * 0.5f, (_yMin + _yMax) * 0.5f), width, height, out plotCenter))
            {
                plotCenter = new PointF(width * 0.5f, height * 0.5f);
            }

            _placedLabels.Clear();

            if (HoverTag is VogueHeatmapHit hit)
            {
                DrawHoverCell(g, width, height, hit);
            }

            DrawAxes(g, width, height, plotCenter);
            DrawAxisTitles(g, width, height, plotCenter);

            if (_showColorbar)
            {
                DrawColorbar(g, width, height);
            }

            if (_showTooltip && HoverTag is VogueHeatmapHit tip)
            {
                DrawTooltip(g, width, height, tip);
            }

            DrawBorder(g, width, height);
        }

        private void DrawEmptyState(Graphics g, int width, int height)
        {
            const string text = "No data";
            using (Brush brush = new SolidBrush(Theme.TextMuted))
            {
                SizeF size = g.MeasureString(text, _titleFont);
                g.DrawString(text, _titleFont, brush, (width - size.Width) * 0.5f, (height - size.Height) * 0.5f);
            }
        }

        private void DrawBorder(Graphics g, int width, int height)
        {
            using (Pen pen = new Pen(Color.FromArgb(90, Theme.Axis)))
            {
                g.DrawRectangle(pen, 0.5f, 0.5f, width - 1f, height - 1f);
            }
        }

        private void DrawAxes(Graphics g, int width, int height, PointF plotCenter)
        {
            int steps = Math.Max(1, _gridPlaneCount);
            DrawTicks(g, width, height, steps, plotCenter,
                t => DataToWorld(_xMin + (_xMax - _xMin) * t, _yMin),
                t => FormatTick(_xMin + (_xMax - _xMin) * t), 1);
            DrawTicks(g, width, height, steps, plotCenter,
                t => DataToWorld(_xMin, _yMin + (_yMax - _yMin) * t),
                t => FormatTick(_yMin + (_yMax - _yMin) * t), 1);
        }

        private static string FormatTick(float value)
        {
            if (Math.Abs(value) < 1e-4f)
            {
                return "0";
            }
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void DrawTicks(
            Graphics g, int width, int height, int steps, PointF plotCenter,
            Func<float, Vec3> pointAt, Func<float, string> labelAt, int firstTick)
        {
            PointF start;
            PointF end;
            if (!Project(pointAt(0f), width, height, out start) ||
                !Project(pointAt(1f), width, height, out end))
            {
                return;
            }

            float dx = end.X - start.X;
            float dy = end.Y - start.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            if (length < 1e-3f)
            {
                return;
            }

            float nx = -dy / length;
            float ny = dx / length;
            if ((start.X - plotCenter.X) * nx + (start.Y - plotCenter.Y) * ny < 0f)
            {
                nx = -nx;
                ny = -ny;
            }

            using (Brush brush = new SolidBrush(Theme.Text))
            using (Brush shadow = new SolidBrush(Color.FromArgb(235, 0, 0, 0)))
            {
                for (int i = firstTick; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    PointF p;
                    if (!Project(pointAt(t), width, height, out p))
                    {
                        continue;
                    }
                    string text = labelAt(t);
                    SizeF size = g.MeasureString(text, _labelFont);
                    float extent = Math.Abs(nx) * size.Width * 0.5f + Math.Abs(ny) * size.Height * 0.5f;
                    float x = p.X + nx * (7f + extent) - size.Width * 0.5f;
                    float y = p.Y + ny * (7f + extent) - size.Height * 0.5f;
                    if (x < 2f) x = 2f;
                    if (y < 2f) y = 2f;
                    if (x + size.Width > width - 2f) x = width - size.Width - 2f;
                    if (y + size.Height > height - 2f) y = height - size.Height - 2f;

                    RectangleF bounds = new RectangleF(x, y, size.Width, size.Height);
                    if (IntersectsPlaced(bounds))
                    {
                        continue;
                    }
                    _placedLabels.Add(bounds);
                    g.DrawString(text, _labelFont, shadow, x + 1f, y + 1f);
                    g.DrawString(text, _labelFont, brush, x, y);
                }
            }
        }

        private bool IntersectsPlaced(RectangleF bounds)
        {
            RectangleF probe = bounds;
            probe.Inflate(4f, 2f);
            for (int i = 0; i < _placedLabels.Count; i++)
            {
                if (probe.IntersectsWith(_placedLabels[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private void DrawAxisTitles(Graphics g, int width, int height, PointF plotCenter)
        {
            using (Brush brush = new SolidBrush(Theme.AccentSoft))
            {
                DrawAxisTitle(g, width, height, brush, plotCenter, _xAxisTitle,
                    DataToWorld((_xMin + _xMax) * 0.5f, _yMin),
                    DataToWorld(_xMin, _yMin),
                    DataToWorld(_xMax, _yMin));
                DrawAxisTitle(g, width, height, brush, plotCenter, _yAxisTitle,
                    DataToWorld(_xMin, (_yMin + _yMax) * 0.5f),
                    DataToWorld(_xMin, _yMin),
                    DataToWorld(_xMin, _yMax));
            }
        }

        private void DrawAxisTitle(
            Graphics g, int width, int height, Brush brush, PointF plotCenter, string title,
            Vec3 midWorld, Vec3 fromWorld, Vec3 toWorld)
        {
            if (string.IsNullOrEmpty(title))
            {
                return;
            }

            PointF mid;
            PointF from;
            PointF to;
            if (!Project(midWorld, width, height, out mid) ||
                !Project(fromWorld, width, height, out from) ||
                !Project(toWorld, width, height, out to))
            {
                return;
            }

            float dx = to.X - from.X;
            float dy = to.Y - from.Y;
            float length = (float)Math.Sqrt(dx * dx + dy * dy);
            float nx = 0f;
            float ny = -1f;
            if (length > 1e-3f)
            {
                nx = -dy / length;
                ny = dx / length;
                if ((mid.X - plotCenter.X) * nx + (mid.Y - plotCenter.Y) * ny < 0f)
                {
                    nx = -nx;
                    ny = -ny;
                }
            }

            SizeF size = g.MeasureString(title, _titleFont);
            float extent = Math.Abs(nx) * size.Width * 0.5f + Math.Abs(ny) * size.Height * 0.5f;
            float gap = 28f;
            float x = 0f;
            float y = 0f;
            for (int attempt = 0; attempt < 3; attempt++)
            {
                x = mid.X + nx * (gap + extent) - size.Width * 0.5f;
                y = mid.Y + ny * (gap + extent) - size.Height * 0.5f;
                if (x < 2f) x = 2f;
                if (y < 2f) y = 2f;
                if (x + size.Width > width - 2f) x = width - size.Width - 2f;
                if (y + size.Height > height - 2f) y = height - size.Height - 2f;
                RectangleF probe = new RectangleF(x - 6f, y - 2f, size.Width + 12f, size.Height + 4f);
                if (!IntersectsPlaced(probe))
                {
                    break;
                }
                gap += 18f;
            }

            RectangleF plate = new RectangleF(x - 6f, y - 2f, size.Width + 12f, size.Height + 4f);
            using (Brush plateBrush = new SolidBrush(Color.FromArgb(150, Theme.BackgroundTop)))
            using (Pen platePen = new Pen(Color.FromArgb(70, Theme.Accent)))
            {
                g.FillRectangle(plateBrush, plate);
                g.DrawRectangle(platePen, plate.X, plate.Y, plate.Width, plate.Height);
            }
            g.DrawString(title, _titleFont, brush, x, y);
        }

        private void DrawHoverCell(Graphics g, int width, int height, VogueHeatmapHit hit)
        {
            int rows = _values.GetLength(0);
            int cols = _values.GetLength(1);
            float x0 = _xMin + (_xMax - _xMin) * Math.Max(0, hit.Column - 0.5f) / (cols - 1);
            float x1 = _xMin + (_xMax - _xMin) * Math.Min(cols - 1, hit.Column + 0.5f) / (cols - 1);
            float y0 = _yMin + (_yMax - _yMin) * Math.Max(0, hit.Row - 0.5f) / (rows - 1);
            float y1 = _yMin + (_yMax - _yMin) * Math.Min(rows - 1, hit.Row + 0.5f) / (rows - 1);

            PointF p0;
            PointF p1;
            PointF p2;
            PointF p3;
            if (!Project(DataToWorld(x0, y0), width, height, out p0) ||
                !Project(DataToWorld(x1, y0), width, height, out p1) ||
                !Project(DataToWorld(x1, y1), width, height, out p2) ||
                !Project(DataToWorld(x0, y1), width, height, out p3))
            {
                return;
            }

            using (Pen pen = new Pen(Theme.Highlight, 1.4f))
            {
                g.DrawPolygon(pen, new[] { p0, p1, p2, p3 });
            }
        }

        private void DrawColorbar(Graphics g, int width, int height)
        {
            const int barWidth = 13;
            float barHeight = Math.Max(90f, height * 0.5f);
            float x = width - 58f;
            float y = (height - barHeight) * 0.5f;
            if (x < 4f)
            {
                return;
            }

            int samples = 96;
            for (int i = 0; i < samples; i++)
            {
                float t = 1f - i / (float)(samples - 1);
                using (Brush brush = new SolidBrush(_colorMap.Sample(t)))
                {
                    g.FillRectangle(brush, x, y + barHeight * i / samples, barWidth, barHeight / samples + 1f);
                }
            }
            using (Pen border = new Pen(Color.FromArgb(120, Theme.Axis)))
            {
                g.DrawRectangle(border, x, y, barWidth, barHeight);
            }

            using (Brush text = new SolidBrush(Theme.TextMuted))
            {
                float offset = 0f;
                if (!string.IsNullOrEmpty(_colorbarTitle))
                {
                    SizeF titleSize = g.MeasureString(_colorbarTitle, _labelFont);
                    g.DrawString(_colorbarTitle, _labelFont, text, x - 2f, y - titleSize.Height - 4f);
                    offset = 2f;
                }

                string maxText = FormatTick(_effectiveValueMax);
                string midText = FormatTick((_effectiveValueMin + _effectiveValueMax) * 0.5f);
                string minText = FormatTick(_effectiveValueMin);
                g.DrawString(maxText, _labelFont, text, x + barWidth + 6f, y - 6f + offset);
                g.DrawString(midText, _labelFont, text, x + barWidth + 6f, y + barHeight * 0.5f - 7f + offset);
                g.DrawString(minText, _labelFont, text, x + barWidth + 6f, y + barHeight - 8f);
            }
        }

        private void DrawTooltip(Graphics g, int width, int height, VogueHeatmapHit hit)
        {
            string valueLabel = string.IsNullOrEmpty(_colorbarTitle) ? "V" : _colorbarTitle;
            string line1 = (_xAxisTitle.Length > 0 ? _xAxisTitle : "X") + "  " + FormatTick(hit.X);
            string line2 = (_yAxisTitle.Length > 0 ? _yAxisTitle : "Y") + "  " + FormatTick(hit.Y);
            string line3 = valueLabel + "  " + FormatTick(hit.Value);

            SizeF s1 = g.MeasureString(line1, _tooltipFont);
            SizeF s2 = g.MeasureString(line2, _tooltipFont);
            SizeF s3 = g.MeasureString(line3, _tooltipFont);
            float boxWidth = Math.Max(s1.Width, Math.Max(s2.Width, s3.Width)) + 20f;
            float lineHeight = s1.Height;
            float boxHeight = lineHeight * 3f + 18f;

            float x = HoverPoint.X + 18f;
            float y = HoverPoint.Y + 18f;
            if (x + boxWidth > width - 6f) x = HoverPoint.X - boxWidth - 18f;
            if (y + boxHeight > height - 6f) y = height - boxHeight - 6f;
            if (x < 6f) x = 6f;
            if (y < 6f) y = 6f;

            using (Brush background = new SolidBrush(Color.FromArgb(238, Theme.Surface)))
            using (Pen border = new Pen(Color.FromArgb(120, Theme.Accent)))
            using (Brush body = new SolidBrush(Theme.Text))
            using (Brush valueBrush = new SolidBrush(Theme.AccentSoft))
            {
                g.FillRectangle(background, x, y, boxWidth, boxHeight);
                g.DrawRectangle(border, x, y, boxWidth, boxHeight);
                g.DrawString(line1, _tooltipFont, body, x + 10f, y + 7f);
                g.DrawString(line2, _tooltipFont, body, x + 10f, y + 7f + lineHeight);
                g.DrawString(line3, _tooltipFont, valueBrush, x + 10f, y + 7f + lineHeight * 2f);
            }
        }

        private bool Project(Vec3 world, int width, int height, out PointF point)
        {
            float x;
            float y;
            float depth;
            if (Camera.WorldToScreen(world, width, height, out x, out y, out depth))
            {
                point = new PointF(x, y);
                return true;
            }
            point = PointF.Empty;
            return false;
        }
    }
}
