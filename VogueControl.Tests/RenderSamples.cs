using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class RenderSamples
    {
        public static void Run(string outputDirectory)
        {
            Directory.CreateDirectory(outputDirectory);
            VogueTheme theme = new VogueTheme();

            using (VogueChart3D chart = new VogueChart3D())
            {
                chart.Surface = BuildSurfaceData(theme);
                chart.Mode = VogueChart3DMode.Surface;
                chart.ShowSurfaceWireframe = true;
                chart.XAxisTitle = "SEASON";
                chart.YAxisTitle = "LINE";
                chart.ZAxisTitle = "IMPACT";
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "01-surface.png");

                chart.Surface = null;
                chart.ShowSurfaceWireframe = false;
                chart.Series.Clear();
                AddLineSeries(chart, theme);
                chart.Mode = VogueChart3DMode.Line;
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "02-line.png");

                chart.Series.Clear();
                AddBarSeries(chart, theme);
                chart.Mode = VogueChart3DMode.Bar;
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "03-bar.png");

                chart.Series.Clear();
                AddScatterSeries(chart, theme);
                chart.Mode = VogueChart3DMode.Scatter;
                chart.RefreshData();
                Save(chart.RenderToBitmap(900, 600), outputDirectory, "04-scatter.png");
            }

            using (VoguePie3D pie = new VoguePie3D())
            {
                FillPie(pie, theme);
                pie.RefreshData();
                Save(pie.RenderToBitmap(900, 600), outputDirectory, "05-pie.png");

                pie.DonutMode = true;
                pie.RefreshData();
                pie.SetHoverStateForSample(1, new Point(450, 300));
                Save(pie.RenderToBitmap(900, 600), outputDirectory, "06-pie-donut-hover.png");
            }

            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                float[,] values = BuildSpectrogram();
                heatmap.SetData(values, 0f, 6f, 0f, 8f);
                heatmap.ShowGrid = false;
                heatmap.XAxisTitle = "Time (s)";
                heatmap.YAxisTitle = "Frequency (kHz)";
                heatmap.ColorbarTitle = "dB";
                heatmap.ValueMin = -80f;
                heatmap.ValueMax = -10f;
                heatmap.RefreshData();
                Save(heatmap.RenderToBitmap(900, 600), outputDirectory, "07-heatmap.png");
            }

            Console.WriteLine("Samples written to " + outputDirectory);
        }

        private static float[,] BuildSpectrogram()
        {
            // 合成一段“频谱”：低频更强、两处共振峰 + 随时间的衰减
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
                    values[r, c] = db;
                }
            }
            return values;
        }

        private static void Save(Bitmap bitmap, string directory, string name)
        {
            string path = Path.Combine(directory, name);
            using (Bitmap bmp = bitmap)
            {
                bmp.Save(path, ImageFormat.Png);
            }
            Console.WriteLine("sample: " + path);
        }

        private static VogueSurfaceData BuildSurfaceData(VogueTheme theme)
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
                LowColor = theme.SeriesColor(2),
                HighColor = theme.AccentSoft
            };
        }

        private static void AddLineSeries(VogueChart3D chart, VogueTheme theme)
        {
            string[] names = { "Champagne", "Rose", "Noir" };
            int[] colors = { 0, 1, 3 };
            for (int s = 0; s < 3; s++)
            {
                VogueSeries3D series = new VogueSeries3D
                {
                    Name = names[s],
                    Color = theme.SeriesColor(colors[s])
                };
                for (int i = 0; i < 40; i++)
                {
                    float x = -2f + 4f * i / 39f;
                    float y = -0.8f + 0.8f * s;
                    float z = (float)(Math.Sin(x * 1.7f + s) * 0.8f
                        + Math.Cos(x * 0.9f + s * 1.7f) * 0.35f);
                    series.Points.Add(new VoguePoint3D(x, y, z));
                }
                chart.Series.Add(series);
            }
        }

        private static void AddBarSeries(VogueChart3D chart, VogueTheme theme)
        {
            string[] names = { "Atelier", "Maison" };
            int[] colors = { 0, 4 };
            for (int s = 0; s < 2; s++)
            {
                VogueSeries3D series = new VogueSeries3D
                {
                    Name = names[s],
                    Color = theme.SeriesColor(colors[s])
                };
                for (int gx = 0; gx < 5; gx++)
                {
                    for (int gy = 0; gy < 5; gy++)
                    {
                        float x = -1.2f + 0.6f * gx;
                        float y = -1.2f + 0.6f * gy + s * 0.3f;
                        float z = 0.15f + 0.45f * (1f + (float)Math.Sin(gx * 1.1f + gy * 0.7f + colors[s]));
                        series.Points.Add(new VoguePoint3D(x, y, z));
                    }
                }
                chart.Series.Add(series);
            }
        }

        private static void AddScatterSeries(VogueChart3D chart, VogueTheme theme)
        {
            string[] names = { "Gold", "Rose", "Silver" };
            int[] colors = { 0, 1, 5 };
            int[] seeds = { 17, 29, 41 };
            for (int s = 0; s < 3; s++)
            {
                Random random = new Random(seeds[s]);
                VogueSeries3D series = new VogueSeries3D
                {
                    Name = names[s],
                    Color = theme.SeriesColor(colors[s])
                };
                for (int i = 0; i < 36; i++)
                {
                    float x = -1.8f + (float)random.NextDouble() * 3.6f;
                    float y = -1.4f + (float)random.NextDouble() * 2.8f;
                    float z = 0.2f + (float)random.NextDouble() * 1.0f;
                    series.Points.Add(new VoguePoint3D(x, y, z));
                }
                chart.Series.Add(series);
            }
        }

        private static void FillPie(VoguePie3D pie, VogueTheme theme)
        {
            string[] labels = { "Haute Couture", "Pret-a-Porter", "Accessories", "Beauty", "Jewelry", "Archive" };
            float[] values = { 32f, 24f, 18f, 14f, 8f, 4f };
            for (int i = 0; i < labels.Length; i++)
            {
                pie.Slices.Add(new VogueSlice
                {
                    Label = labels[i],
                    Value = values[i],
                    Color = theme.SeriesColor(i)
                });
            }
        }
    }
}

