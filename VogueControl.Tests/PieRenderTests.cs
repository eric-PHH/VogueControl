using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class PieRenderTests
    {
        public static void Run()
        {
            using (VoguePie3D pie = new VoguePie3D())
            {
                pie.Slices.Add(new VogueSlice { Label = "A", Value = 3f, Color = Color.Gold });
                pie.Slices.Add(new VogueSlice { Label = "B", Value = 2f, Color = Color.IndianRed });
                pie.Slices.Add(new VogueSlice { Label = "C", Value = 1f, Color = Color.MediumPurple });
                pie.RefreshData();
                using (Bitmap bmp = pie.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 2000, "pie renders pixels, got " + CountForeground(bmp));
                }

                pie.DonutMode = true;
                pie.RefreshData();
                using (Bitmap bmp = pie.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 1500, "donut renders pixels");
                }

                pie.Slices[0].Exploded = true;
                pie.RefreshData();
                using (Bitmap bmp = pie.RenderToBitmap(320, 320))
                {
                    Assert.True(CountForeground(bmp) > 1500, "exploded slice renders");
                }

                Assert.Equal(0, pie.FindSliceAtAngle(0.1f), "hit angle still resolves");
            }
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
