using System;
using System.Collections.Generic;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class HeatmapRenderTests
    {
        public static void Run()
        {
            RendersColorfulPlane();
            HitTestMapsBackToCell();
            DecimationCapsTriangleCount();
            EmptyDataIsSafe();
            HoverOverlayRenders();
        }

        private static float[,] BuildRamp(int rows, int cols)
        {
            float[,] values = new float[rows, cols];
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    values[r, c] = c / (float)(cols - 1) * 40f - 40f + r * 0.1f;
                }
            }
            return values;
        }

        private static void RendersColorfulPlane()
        {
            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                heatmap.SetData(BuildRamp(40, 60), 0f, 6f, 0f, 8f);
                heatmap.ShowGrid = false;
                heatmap.ShowColorbar = false;
                heatmap.RefreshData();

                using (Bitmap bmp = heatmap.RenderToBitmap(600, 400))
                {
                    HashSet<int> colors = new HashSet<int>();
                    int nonBackground = 0;
                    Color background = bmp.GetPixel(2, 2);
                    for (int y = 0; y < bmp.Height; y += 3)
                    {
                        for (int x = 0; x < bmp.Width; x += 3)
                        {
                            Color c = bmp.GetPixel(x, y);
                            if (Math.Abs(c.R - background.R) + Math.Abs(c.G - background.G) + Math.Abs(c.B - background.B) > 24)
                            {
                                nonBackground++;
                                if (colors.Count < 64)
                                {
                                    colors.Add(c.ToArgb());
                                }
                            }
                        }
                    }
                    Assert.True(nonBackground > 4000, "heatmap covers a large area");
                    Assert.True(colors.Count > 12, "heatmap shows a color ramp, got " + colors.Count);
                }
            }
        }

        private static void HitTestMapsBackToCell()
        {
            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                float[,] values = BuildRamp(20, 30);
                heatmap.Size = new Size(600, 400);
                heatmap.SetData(values, 0f, 6f, 0f, 8f);
                heatmap.RefreshData();
                heatmap.BuildSceneForSample();

                VogueHeatmapHit? center = heatmap.HitTestForSample(new Point(300, 200));
                Assert.True(center.HasValue, "center hits the plane");
                VogueHeatmapHit hit = center.Value;
                Assert.True(hit.Column >= 0 && hit.Column < 30, "column in range");
                Assert.True(hit.Row >= 0 && hit.Row < 20, "row in range");
                Assert.True(hit.X >= 0f && hit.X <= 6f, "x inside data range");
                Assert.True(hit.Y >= 0f && hit.Y <= 8f, "y inside data range");
                Assert.Near(values[hit.Row, hit.Column], hit.Value, 1e-5f, "hit value matches cell");

                VogueHeatmapHit? outside = heatmap.HitTestForSample(new Point(4, 4));
                Assert.True(!outside.HasValue, "corner pixel misses the plane");
            }
        }

        private static void DecimationCapsTriangleCount()
        {
            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                heatmap.SetData(BuildRamp(120, 120), 0f, 1f, 0f, 1f);
                heatmap.MaxCells = 10;
                heatmap.BuildSceneForSample();
                Assert.Equal(9 * 9 * 2, heatmap.MeshTriangleCountForSample, "decimated triangle count");

                heatmap.MaxCells = 128;
                heatmap.RefreshData();
                heatmap.BuildSceneForSample();
                Assert.Equal(119 * 119 * 2, heatmap.MeshTriangleCountForSample, "full triangle count");
            }
        }

        private static void EmptyDataIsSafe()
        {
            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                heatmap.BuildSceneForSample();
                Assert.Equal(0, heatmap.MeshTriangleCountForSample, "empty scene");
                using (Bitmap bmp = heatmap.RenderToBitmap(200, 150))
                {
                    Assert.Equal(200, bmp.Width, "empty render width");
                }
            }
        }

        private static void HoverOverlayRenders()
        {
            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                heatmap.Size = new Size(600, 400);
                heatmap.SetData(BuildRamp(24, 32), 0f, 6f, 0f, 8f);
                heatmap.RefreshData();
                heatmap.BuildSceneForSample();
                heatmap.ShowTooltip = true;
                heatmap.SetHoverStateForSample(new Point(300, 210));

                using (Bitmap bmp = heatmap.RenderToBitmap(600, 400))
                {
                    Assert.True(heatmap.HoverTag is VogueHeatmapHit, "hover tag set");
                    int bright = 0;
                    for (int y = 0; y < 400; y += 2)
                    {
                        for (int x = 400; x < 600; x += 2)
                        {
                            Color c = bmp.GetPixel(x, y);
                            if (c.R > 170 && c.G > 160 && c.B > 140)
                            {
                                bright++;
                            }
                        }
                    }
                    Assert.True(bright > 40, "tooltip and highlight are drawn, got " + bright);
                }
            }
        }
    }
}


