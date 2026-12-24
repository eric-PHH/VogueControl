using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;

namespace VogueControl
{
    public sealed partial class VogueChart3D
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
            }
            else
            {
                if (_showSurfaceWireframe && _mode == VogueChart3DMode.Surface)
                {
                    DrawSurfaceWireframe(g, width, height);
                }
                DrawAxisLabels(g, width, height);
                DrawAxisTitles(g, width, height);
                if (_showLegend)
                {
                    DrawLegend(g, width, height);
                }
                if (HoverTag is VogueChartHit hit)
                {
                    DrawHoverMarker(g, width, height, hit);
                    if (_showTooltip)
                    {
                        DrawTooltip(g, width, height, hit);
                    }
                }
            }
            DrawBorder(g, width, height);
        }

        private void DrawHoverMarker(Graphics g, int width, int height, VogueChartHit hit)
        {
            if (!Camera.WorldToScreen(
                DataToWorld(hit.Point.X, hit.Point.Y, hit.Point.Z),
                width, height, out float sx, out float sy, out float depth))
            {
                return;
            }
            using (Pen glow = new Pen(Color.FromArgb(90, Theme.Accent), 5f))
            using (Pen ring = new Pen(Theme.Highlight, 1.6f))
            {
                g.DrawEllipse(glow, sx - 7f, sy - 7f, 14f, 14f);
                g.DrawEllipse(ring, sx - 5f, sy - 5f, 10f, 10f);
            }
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

        private void DrawAxisLabels(Graphics g, int width, int height)
        {
            PointF plotCenter;
            if (!Project(DataToWorld((_xMin + _xMax) * 0.5f, (_yMin + _yMax) * 0.5f, (_zMin + _zMax) * 0.5f),
                width, height, out plotCenter))
            {
                plotCenter = new PointF(width * 0.5f, height * 0.5f);
            }

            _placedLabels.Clear();
            int steps = Math.Max(1, _gridPlaneCount);
            float xSpan = _xMax - _xMin;
            float ySpan = _yMax - _yMin;
            float zSpan = _zMax - _zMin;

            DrawTicks(g, width, height, steps, plotCenter,
                t => DataToWorld(_xMin, _yMax, _zMin + zSpan * t),
                t => FormatTick(_zMin + zSpan * t), 0);
            DrawTicks(g, width, height, steps, plotCenter,
                t => DataToWorld(_xMin + xSpan * t, _yMin, _groundZ),
                t => FormatTick(_xMin + xSpan * t), 1);
            DrawTicks(g, width, height, steps, plotCenter,
                t => DataToWorld(_xMin, _yMin + ySpan * t, _groundZ),
                t => FormatTick(_yMin + ySpan * t), 1);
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
            if (Math.Abs(dy) > Math.Abs(dx))
            {
                // 近似竖直的轴（高度轴）：刻度统一放在轴的左/右侧，不压住图形。
                nx = start.X >= plotCenter.X ? 1f : -1f;
                ny = 0f;
            }
            else if ((start.X - plotCenter.X) * nx + (start.Y - plotCenter.Y) * ny < 0f)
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

        private void DrawAxisTitles(Graphics g, int width, int height)
        {
            PointF plotCenter;
            if (!Project(DataToWorld((_xMin + _xMax) * 0.5f, (_yMin + _yMax) * 0.5f, (_zMin + _zMax) * 0.5f),
                width, height, out plotCenter))
            {
                plotCenter = new PointF(width * 0.5f, height * 0.5f);
            }

            using (Brush brush = new SolidBrush(Theme.AccentSoft))
            {
                float groundMidX = (_xMin + _xMax) * 0.5f;
                float groundMidY = (_yMin + _yMax) * 0.5f;

                DrawAxisTitle(g, width, height, brush, plotCenter, XAxisTitle,
                    DataToWorld(groundMidX, _yMin, _groundZ),
                    DataToWorld(groundMidX - (_xMax - _xMin) * 0.5f, _yMin, _groundZ),
                    DataToWorld(groundMidX + (_xMax - _xMin) * 0.5f, _yMin, _groundZ));

                DrawAxisTitle(g, width, height, brush, plotCenter, YAxisTitle,
                    DataToWorld(_xMin, groundMidY, _groundZ),
                    DataToWorld(_xMin, _yMin, _groundZ),
                    DataToWorld(_xMin, _yMax, _groundZ));

                DrawAxisTitle(g, width, height, brush, plotCenter, ZAxisTitle,
                    DataToWorld(_xMin, _yMax, _zMax),
                    DataToWorld(_xMin, _yMax, _zMin),
                    DataToWorld(_xMin, _yMax, _zMax));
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
                if (Math.Abs(dy) > Math.Abs(dx))
                {
                    // 高度轴的标题放在轴顶端上方，避免与刻度同侧。
                    nx = 0f;
                    ny = -1f;
                }
                else if ((mid.X - plotCenter.X) * nx + (mid.Y - plotCenter.Y) * ny < 0f)
                {
                    nx = -nx;
                    ny = -ny;
                }
            }

            SizeF size = g.MeasureString(title, _titleFont);
            float extent = Math.Abs(nx) * size.Width * 0.5f + Math.Abs(ny) * size.Height * 0.5f;
            float gap = 30f;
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
                gap += 20f;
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

        private void DrawLegend(Graphics g, int width, int height)
        {
            float x = 12f;
            float y = 12f;
            int row = 0;

            if (_mode == VogueChart3DMode.Surface)
            {
                Color c = _surface != null && !_surface.HighColor.IsEmpty ? _surface.HighColor : Theme.AccentSoft;
                DrawLegendItem(g, "Surface", c, ref x, ref y, ref row, height);
            }
            else
            {
                for (int i = 0; i < _series.Count; i++)
                {
                    VogueSeries3D series = _series[i];
                    string name = string.IsNullOrEmpty(series.Name) ? "Series " + (i + 1) : series.Name;
                    DrawLegendItem(g, name, ResolveSeriesColor(series, i), ref x, ref y, ref row, height);
                }
            }

        }

        private void DrawLegendItem(Graphics g, string name, Color color, ref float x, ref float y, ref int row, int height)
        {
            if (row >= 6)
            {
                row = 0;
                x += 150f;
                y = 12f;
            }
            using (Brush swatch = new SolidBrush(color))
            using (Brush text = new SolidBrush(Theme.Text))
            {
                g.FillRectangle(swatch, x, y + 2f, 10f, 10f);
                g.DrawString(name, _labelFont, text, x + 15f, y);
            }
            y += 18f;
            row++;
        }

        private void DrawTooltip(Graphics g, int width, int height, VogueChartHit hit)
        {
            string title = hit.Series != null && !string.IsNullOrEmpty(hit.Series.Name)
                ? hit.Series.Name
                : "Point";
            string body = "X " + hit.Point.X.ToString("0.##", CultureInfo.InvariantCulture) +
                          "   Y " + hit.Point.Y.ToString("0.##", CultureInfo.InvariantCulture) +
                          "   Z " + hit.Point.Z.ToString("0.##", CultureInfo.InvariantCulture);
            if (!string.IsNullOrEmpty(hit.Point.Label))
            {
                title = title + " · " + hit.Point.Label;
            }

            SizeF titleSize = g.MeasureString(title, _tooltipFont);
            SizeF bodySize = g.MeasureString(body, _tooltipFont);
            float boxWidth = Math.Max(titleSize.Width, bodySize.Width) + 18f;
            float boxHeight = titleSize.Height + bodySize.Height + 16f;
            float x = HoverPoint.X + 16f;
            float y = HoverPoint.Y + 16f;
            if (x + boxWidth > width - 4f) x = width - boxWidth - 4f;
            if (y + boxHeight > height - 4f) y = height - boxHeight - 4f;
            if (x < 4f) x = 4f;
            if (y < 4f) y = 4f;

            using (Brush background = new SolidBrush(Color.FromArgb(235, Theme.Surface)))
            using (Pen border = new Pen(Color.FromArgb(120, Theme.Accent)))
            using (Brush titleBrush = new SolidBrush(Theme.AccentSoft))
            using (Brush bodyBrush = new SolidBrush(Theme.Text))
            {
                g.FillRectangle(background, x, y, boxWidth, boxHeight);
                g.DrawRectangle(border, x, y, boxWidth, boxHeight);
                g.DrawString(title, _tooltipFont, titleBrush, x + 9f, y + 6f);
                g.DrawString(body, _tooltipFont, bodyBrush, x + 9f, y + 8f + titleSize.Height);
            }
        }

        private void DrawSurfaceWireframe(Graphics g, int width, int height)
        {
            if (_surface == null || _surface.Heights == null)
            {
                return;
            }
            float[,] heights = _surface.Heights;
            int rows = heights.GetLength(0);
            int cols = heights.GetLength(1);
            float dx = ( _surface.XMax - _surface.XMin) / (cols - 1);
            float dy = ( _surface.YMax - _surface.YMin) / (rows - 1);
            using (Pen pen = new Pen(Color.FromArgb(60, Theme.AccentSoft), 1f))
            {
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c + 1 < cols; c++)
                    {
                        DrawWireSegment(g, pen, heights, r, c, r, c + 1, dx, dy, width, height);
                    }
                }
                for (int c = 0; c < cols; c++)
                {
                    for (int r = 0; r + 1 < rows; r++)
                    {
                        DrawWireSegment(g, pen, heights, r, c, r + 1, c, dx, dy, width, height);
                    }
                }
            }
        }

        private void DrawWireSegment(
            Graphics g, Pen pen, float[,] heights,
            int r0, int c0, int r1, int c1,
            float dx, float dy, int width, int height)
        {
            float h0 = heights[r0, c0];
            float h1 = heights[r1, c1];
            if (!VogueMesh.IsFinite(h0) || !VogueMesh.IsFinite(h1))
            {
                return;
            }
            Vec3 a = DataToWorld(_surface.XMin + dx * c0, _surface.YMin + dy * r0, h0);
            Vec3 b = DataToWorld(_surface.XMin + dx * c1, _surface.YMin + dy * r1, h1);
            if (!Camera.WorldToScreen(a, width, height, out float ax, out float ay, out float ad)) return;
            if (!Camera.WorldToScreen(b, width, height, out float bx, out float by, out float bd)) return;
            g.DrawLine(pen, ax, ay, bx, by);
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







