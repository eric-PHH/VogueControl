using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class ChartRenderTests
    {
        public static void Run()
        {
            using (VogueChart3D chart = new VogueChart3D())
            {
                chart.Surface = new VogueSurfaceData
                {
                    Heights = BuildHeights(9, 9),
                    XMin = -1f,
                    XMax = 1f,
                    YMin = -1f,
                    YMax = 1f
                };
                chart.Mode = VogueChart3DMode.Surface;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 2500, "surface chart renders pixels, got " + CountForeground(bmp));
                }

                chart.Surface = null;
                chart.Series.Clear();
                VogueSeries3D line = new VogueSeries3D { Name = "line" };
                for (int i = 0; i < 20; i++)
                {
                    line.Points.Add(new VoguePoint3D(i, (float)Math.Sin(i * 0.5f), i * 0.3f));
                }
                chart.Series.Add(line);
                chart.Mode = VogueChart3DMode.Line;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 600, "line chart renders pixels");
                }

                chart.Mode = VogueChart3DMode.Bar;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 600, "bar chart renders pixels");
                }

                chart.Mode = VogueChart3DMode.Scatter;
                chart.RefreshData();
                using (Bitmap bmp = chart.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 300, "scatter chart renders pixels");
                }
            }
        }

        private static float[,] BuildHeights(int rows, int cols)
        {
            float[,] heights = new float[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float x = -1f + 2f * c / (cols - 1);
                    float y = -1f + 2f * r / (rows - 1);
                    heights[r, c] = (float)(Math.Sin(x * 3f) * Math.Cos(y * 3f));
                }
            }
            return heights;
        }

        private static int CountForeground(Bitmap bmp)
        {
            Color background = bmp.GetPixel(2, 2);
            int count = 0;
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    int diff = Math.Abs(c.R - background.R) + Math.Abs(c.G - background.G) + Math.Abs(c.B - background.B);
                    if (diff > 24)
                    {
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
