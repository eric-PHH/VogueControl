using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class HeatmapDataTests
    {
        public static void Run()
        {
            ColorMapEndpoints();
            ColorMapInterpolates();
            AutoValueRange();
            ExplicitValueRange();
            MeshTriangleCount();
            MeshUsesPaletteForNaN();
        }

        private static void ColorMapEndpoints()
        {
            VogueColorMap map = new VogueColorMap("test",
                Color.FromArgb(0, 0, 0),
                Color.FromArgb(255, 0, 0),
                Color.FromArgb(255, 255, 255));

            Assert.Equal(Color.FromArgb(0, 0, 0).ToArgb(), map.Sample(0f).ToArgb(), "map low end");
            Assert.Equal(Color.FromArgb(255, 255, 255).ToArgb(), map.Sample(1f).ToArgb(), "map high end");
            Assert.Equal(Color.FromArgb(0, 0, 0).ToArgb(), map.Sample(-3f).ToArgb(), "map clamps low");
            Assert.Equal(Color.FromArgb(255, 255, 255).ToArgb(), map.Sample(4f).ToArgb(), "map clamps high");
            Assert.Equal(Color.FromArgb(0, 0, 0).ToArgb(), map.Sample(float.NaN).ToArgb(), "map NaN -> low");
        }

        private static void ColorMapInterpolates()
        {
            VogueColorMap map = new VogueColorMap("two",
                Color.FromArgb(0, 0, 0),
                Color.FromArgb(200, 100, 50));

            Color mid = map.Sample(0.5f);
            Assert.True(Math.Abs(mid.R - 100) <= 1, "midpoint red interpolates");
            Assert.True(Math.Abs(mid.G - 50) <= 1, "midpoint green interpolates");
            Assert.True(Math.Abs(mid.B - 25) <= 1, "midpoint blue interpolates");
            Assert.Equal(255, mid.A, "palette colors are opaque");

            Assert.Equal(5, VogueColorMap.Viridis().Stops.Length, "viridis stop count");
            Assert.True(VogueColorMap.FromPreset(VogueHeatmapPalette.Inferno).Name == "Inferno", "preset by enum");

            bool threw = false;
            try
            {
                VogueColorMap bad = new VogueColorMap("bad", Color.Black);
                GC.KeepAlive(bad);
            }
            catch (ArgumentException)
            {
                threw = true;
            }
            Assert.True(threw, "single stop rejected");
        }

        private static void AutoValueRange()
        {
            float[,] values =
            {
                { 1f, 2f },
                { 3f, float.NaN }
            };
            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                heatmap.SetData(values, 0f, 1f, 0f, 1f);
                Assert.Near(1f, heatmap.EffectiveValueMin, 1e-5f, "auto min ignores NaN");
                Assert.Near(3f, heatmap.EffectiveValueMax, 1e-5f, "auto max ignores NaN");
            }

            using (VogueHeatmap3D flat = new VogueHeatmap3D())
            {
                flat.SetData(new float[2, 2], 0f, 1f, 0f, 1f);
                Assert.Near(0f, flat.EffectiveValueMin, 1e-5f, "flat data min");
                Assert.Near(1f, flat.EffectiveValueMax, 1e-5f, "flat data gets non-zero span");
            }
        }

        private static void ExplicitValueRange()
        {
            using (VogueHeatmap3D heatmap = new VogueHeatmap3D())
            {
                heatmap.SetData(new float[,] { { 1f, 2f }, { 3f, 4f } }, 0f, 1f, 0f, 1f);
                heatmap.ValueMin = -60f;
                heatmap.ValueMax = 0f;
                Assert.Near(-60f, heatmap.EffectiveValueMin, 1e-5f, "explicit min");
                Assert.Near(0f, heatmap.EffectiveValueMax, 1e-5f, "explicit max");

                heatmap.ValueMin = 10f;
                heatmap.ValueMax = 5f;
                Assert.True(heatmap.EffectiveValueMax > heatmap.EffectiveValueMin, "inverted range is repaired");
            }
        }

        private static void MeshTriangleCount()
        {
            float[,] values = new float[4, 5];
            VogueMesh mesh = VogueMesh.BuildHeatmap(
                values, 0f, 1f, 0f, 1f, VogueColorMap.BlackGold(), 0f, 1f);
            Assert.Equal(3 * 4 * 2, mesh.TriangleCount, "heatmap triangle count");
            Assert.Equal(3 * 4 * 4, mesh.Positions.Length, "heatmap quad vertices");
            Assert.Near(0f, mesh.BoundsMin.Y, 1e-6f, "heatmap lies on ground plane");
            Assert.Near(0f, mesh.BoundsMax.Y, 1e-6f, "heatmap is flat");
        }

        private static void MeshUsesPaletteForNaN()
        {
            VogueColorMap map = VogueColorMap.BlackGold();
            float[,] values = new float[2, 2];
            values[0, 0] = float.NaN;
            values[0, 1] = 1f;
            VogueMesh mesh = VogueMesh.BuildHeatmap(values, 0f, 1f, 0f, 1f, map, 0f, 1f);
            Assert.Equal(2, mesh.TriangleCount, "single cell mesh");
            Assert.Equal(map.SampleArgb(0f), mesh.Colors[0], "NaN corner uses lowest color");
            Assert.True(mesh.Colors[1] != mesh.Colors[0], "finite corner differs from NaN corner");
        }
    }
}

