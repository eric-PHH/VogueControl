using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using VogueControl;

namespace VogueControl.DemoApp
{
    public sealed class MainForm : Form
    {
        private readonly VogueChart3D _chart = new VogueChart3D();
        private readonly VoguePie3D _pie = new VoguePie3D();
        private readonly VogueHeatmap3D _heatmap = new VogueHeatmap3D();
        private readonly List<Button> _navButtons = new List<Button>();
        private readonly VogueTheme _theme = new VogueTheme();
        private Panel _stage;
        private Label _modeLabel;

        public MainForm()
        {
            Text = "VogueControl Showroom";
            ClientSize = new Size(1200, 760);
            MinimumSize = new Size(980, 660);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(11, 11, 15);
            ForeColor = _theme.Text;
            Font = new Font("Segoe UI", 9f);
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.Dpi;

            BuildStage();
            BuildSidebar();
            BuildHeader();
            SwitchMode("surface");
        }

        private void BuildStage()
        {
            Panel content = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(11, 11, 15),
                Padding = new Padding(22)
            };

            _stage = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(11, 11, 15)
            };

            _chart.Dock = DockStyle.Fill;
            _chart.ShowTooltip = true;
            _chart.ShowLegend = true;
            _chart.AutoRotate = false;
            _chart.XAxisTitle = "SEASON";
            _chart.YAxisTitle = "LINE";
            _chart.ZAxisTitle = "IMPACT";

            _pie.Dock = DockStyle.Fill;
            _pie.ShowLabels = true;
            _pie.HoverGrow = true;
            _pie.Visible = false;

            _heatmap.Dock = DockStyle.Fill;
            _heatmap.ShowGrid = false;
            _heatmap.ShowColorbar = true;
            _heatmap.XAxisTitle = "TIME (s)";
            _heatmap.YAxisTitle = "FREQ (kHz)";
            _heatmap.ColorbarTitle = "dB";
            _heatmap.ValueMin = -80f;
            _heatmap.ValueMax = -10f;
            _heatmap.Visible = false;

            _stage.Controls.Add(_heatmap);
            _stage.Controls.Add(_pie);
            _stage.Controls.Add(_chart);
            content.Controls.Add(_stage);
            Controls.Add(content);
        }

        private void BuildSidebar()
        {
            Panel sidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 224,
                BackColor = Color.FromArgb(15, 13, 20),
                Padding = new Padding(20, 18, 20, 18)
            };

            TableLayoutPanel layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 84f));

            Label gallery = new Label
            {
                Text = "GALLERY",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = _theme.AccentSoft,
                Font = new Font("Segoe UI Semibold", 9f)
            };

            FlowLayoutPanel nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.Transparent,
                Padding = new Padding(0, 6, 0, 0)
            };

            AddNav(nav, "SURFACE", "surface");
            AddNav(nav, "LINE", "line");
            AddNav(nav, "BAR", "bar");
            AddNav(nav, "SCATTER", "scatter");
            AddNav(nav, "PIE", "pie");
            AddNav(nav, "DONUT", "donut");
            AddNav(nav, "HEATMAP", "heatmap");

            Label footer = new Label
            {
                Text = "拖拽旋转\n滚轮缩放\nShift + 拖拽平移\n双击复位",
                Dock = DockStyle.Fill,
                ForeColor = _theme.TextMuted,
                Font = new Font("Segoe UI", 8.5f)
            };

            layout.Controls.Add(gallery, 0, 0);
            layout.Controls.Add(nav, 0, 1);
            layout.Controls.Add(footer, 0, 2);
            sidebar.Controls.Add(layout);
            Controls.Add(sidebar);
        }

        private void BuildHeader()
        {
            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 92,
                BackColor = Color.FromArgb(14, 12, 18)
            };
            header.Paint += PaintHeader;

            Label title = new Label
            {
                Text = "VOGUE CONTROL",
                AutoSize = true,
                Location = new Point(28, 18),
                ForeColor = _theme.AccentSoft,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 22f, FontStyle.Regular)
            };

            Label subtitle = new Label
            {
                Text = "3D DATA SHOWROOM  ·  BLACK GOLD EDITION",
                AutoSize = true,
                Location = new Point(31, 58),
                ForeColor = _theme.TextMuted,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 8.5f)
            };

            _modeLabel = new Label
            {
                Text = "SURFACE",
                Dock = DockStyle.Right,
                Width = 240,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = _theme.Accent,
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI Semibold", 11f)
            };

            header.Controls.Add(_modeLabel);
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            Controls.Add(header);
        }

        private void PaintHeader(object sender, PaintEventArgs e)
        {
            Panel header = (Panel)sender;
            using (LinearGradientBrush brush = new LinearGradientBrush(
                header.ClientRectangle,
                Color.FromArgb(24, 19, 29),
                Color.FromArgb(10, 10, 14),
                0f))
            {
                e.Graphics.FillRectangle(brush, header.ClientRectangle);
            }
            using (Pen pen = new Pen(Color.FromArgb(150, _theme.Accent), 1f))
            {
                e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            }
        }

        private void AddNav(FlowLayoutPanel nav, string text, string mode)
        {
            Button button = new Button
            {
                Text = text,
                Tag = mode,
                Width = 176,
                Height = 40,
                Margin = new Padding(0, 0, 0, 8),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(12, 0, 0, 0),
                BackColor = Color.FromArgb(26, 23, 32),
                ForeColor = _theme.Text,
                Font = new Font("Segoe UI Semibold", 9f),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(42, 35, 50);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(55, 45, 66);
            button.Click += delegate { SwitchMode(mode); };
            nav.Controls.Add(button);
            _navButtons.Add(button);
        }

        private void SwitchMode(string mode)
        {
            foreach (Button button in _navButtons)
            {
                bool active = (string)button.Tag == mode;
                button.BackColor = active ? _theme.Accent : Color.FromArgb(26, 23, 32);
                button.ForeColor = active ? Color.FromArgb(14, 12, 18) : _theme.Text;
            }
            _modeLabel.Text = mode.ToUpperInvariant();

            bool pieMode = mode == "pie" || mode == "donut";
            bool heatMode = mode == "heatmap";
            _pie.Visible = pieMode;
            _heatmap.Visible = heatMode;
            _chart.Visible = !pieMode && !heatMode;

            if (heatMode)
            {
                EnsureHeatmapData();
                _heatmap.RefreshData();
                return;
            }

            if (pieMode)
            {
                EnsurePieData();
                _pie.DonutMode = mode == "donut";
                _pie.RefreshData();
                return;
            }

            PrepareChart(mode);
        }

        private void PrepareChart(string mode)
        {
            _chart.SuspendLayout();
            _chart.Series.Clear();
            _chart.Surface = null;
            _chart.ShowSurfaceWireframe = false;
            _chart.ShowGrid = true;

            switch (mode)
            {
                case "surface":
                    _chart.Mode = VogueChart3DMode.Surface;
                    _chart.Surface = BuildSurfaceData();
                    _chart.ShowSurfaceWireframe = true;
                    break;
                case "line":
                    _chart.Mode = VogueChart3DMode.Line;
                    AddLineSeries("Champagne", 0, -0.8f, 0f);
                    AddLineSeries("Rose", 1, 0f, 2.1f);
                    AddLineSeries("Noir", 3, 0.8f, 4.2f);
                    break;
                case "bar":
                    _chart.Mode = VogueChart3DMode.Bar;
                    _chart.BarWidth = 0.55f;
                    AddBarSeries("Atelier", 0, 0f);
                    AddBarSeries("Maison", 4, 0.3f);
                    break;
                case "scatter":
                    _chart.Mode = VogueChart3DMode.Scatter;
                    _chart.ScatterSize = 7f;
                    AddScatterSeries("Gold", 0, 1.0f, 17);
                    AddScatterSeries("Rose", 1, 0.7f, 29);
                    AddScatterSeries("Silver", 5, 0.5f, 41);
                    break;
            }

            _chart.RefreshData();
            _chart.ResumeLayout();
        }

        private VogueSurfaceData BuildSurfaceData()
        {
            int size = 41;
            float[,] heights = new float[size, size];
            for (int r = 0; r < size; r++)
            {
                for (int c = 0; c < size; c++)
                {
                    float x = -2f + 4f * c / (size - 1);
                    float y = -2f + 4f * r / (size - 1);
                    heights[r, c] = (float)(Math.Sin(x * 2.3f) * Math.Cos(y * 2.1f) * 0.8f
                        + Math.Sin(x * 3.7f + y * 2.9f) * 0.35f);
                }
            }
            return new VogueSurfaceData
            {
                Heights = heights,
                XMin = -2f,
                XMax = 2f,
                YMin = -2f,
                YMax = 2f,
                LowColor = _theme.SeriesColor(2),
                HighColor = _theme.AccentSoft
            };
        }

        private void AddLineSeries(string name, int colorIndex, float yOffset, float phase)
        {
            VogueSeries3D series = new VogueSeries3D
            {
                Name = name,
                Color = _theme.SeriesColor(colorIndex)
            };
            for (int i = 0; i < 40; i++)
            {
                float x = -2f + 4f * i / 39f;
                float z = (float)(Math.Sin(x * 1.7f + phase) * 0.8f
                    + Math.Cos(x * 0.9f + phase * 1.7f) * 0.35f);
                series.Points.Add(new VoguePoint3D(x, yOffset, z));
            }
            _chart.Series.Add(series);
        }

        private void AddBarSeries(string name, int colorIndex, float yShift)
        {
            VogueSeries3D series = new VogueSeries3D
            {
                Name = name,
                Color = _theme.SeriesColor(colorIndex)
            };
            for (int gx = 0; gx < 5; gx++)
            {
                for (int gy = 0; gy < 5; gy++)
                {
                    float x = -1.2f + 0.6f * gx;
                    float y = -1.2f + 0.6f * gy + yShift;
                    float z = 0.15f + 0.45f * (1f + (float)Math.Sin(gx * 1.1f + gy * 0.7f + colorIndex));
                    series.Points.Add(new VoguePoint3D(x, y, z));
                }
            }
            _chart.Series.Add(series);
        }

        private void AddScatterSeries(string name, int colorIndex, float spread, int seed)
        {
            Random random = new Random(seed);
            VogueSeries3D series = new VogueSeries3D
            {
                Name = name,
                Color = _theme.SeriesColor(colorIndex)
            };
            for (int i = 0; i < 36; i++)
            {
                float x = -1.8f + (float)random.NextDouble() * 3.6f;
                float y = -1.4f + (float)random.NextDouble() * 2.8f;
                float z = 0.2f + (float)random.NextDouble() * spread * 1.8f;
                series.Points.Add(new VoguePoint3D(x, y, z));
            }
            _chart.Series.Add(series);
        }

        private void EnsurePieData()
        {
            if (_pie.Slices.Count > 0)
            {
                return;
            }
            string[] labels = { "Haute Couture", "Pret-a-Porter", "Accessories", "Beauty", "Jewelry", "Archive" };
            float[] values = { 32f, 24f, 18f, 14f, 8f, 4f };
            for (int i = 0; i < labels.Length; i++)
            {
                _pie.Slices.Add(new VogueSlice
                {
                    Label = labels[i],
                    Value = values[i],
                    Color = _theme.SeriesColor(i)
                });
            }
        }

        private void EnsureHeatmapData()
        {
            if (_heatmap.Values != null && _heatmap.Values.Length > 0)
            {
                return;
            }

            // 合成一段“时频图”：低频更强、两处共振峰 + 一条随时间的扫频音
            int rows = 120;
            int cols = 160;
            float[,] values = new float[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                float f = r / (float)(rows - 1) * 8f;
                for (int c = 0; c < cols; c++)
                {
                    float t = c / (float)(cols - 1) * 6f;
                    float peak1 = (float)Math.Exp(-Math.Pow((f - 1.4f) / 0.5f, 2.0));
                    float peak2 = (float)Math.Exp(-Math.Pow((f - 4.6f) / 0.8f, 2.0));
                    float noise = (float)(Math.Sin(t * 7.3f + f * 2.1f) * 0.5 + Math.Sin(t * 21.7f + f * 5.3f) * 0.3);
                    float tone = (float)Math.Exp(-Math.Pow((f - (0.8f + t * 0.55f)) / 0.22f, 2.0)) * (1f - t / 7f);
                    float db = -78f + 40f * peak1 + 34f * peak2 + 26f * tone + 4f * noise - 6f * f;
                    values[r, c] = Math.Max(-80f, Math.Min(-10f, db));
                }
            }
            _heatmap.SetData(values, 0f, 6f, 0f, 8f);
        }
    }
}


