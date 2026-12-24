using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class PieDataTests
    {
        private const float TwoPi = (float)(Math.PI * 2.0);

        public static void Run()
        {
            VoguePie3D pie = new VoguePie3D();
            pie.StartAngle = 0f;
            pie.Slices.Add(new VogueSlice { Label = "a", Value = 1f });
            pie.Slices.Add(new VogueSlice { Label = "b", Value = 1f });
            pie.Slices.Add(new VogueSlice { Label = "bad", Value = float.NaN });
            pie.Slices.Add(new VogueSlice { Label = "zero", Value = 0f });
            pie.Slices.Add(new VogueSlice { Label = "neg", Value = -2f });
            pie.ComputeSlices();

            Assert.Near(0.5f, pie.GetSlicePercent(0), 1e-4f, "percent a");
            Assert.Near(0.5f, pie.GetSlicePercent(1), 1e-4f, "percent b");
            Assert.Near(0f, pie.GetSliceSweep(2), 1e-4f, "nan sweep zero");
            Assert.Near(0f, pie.GetSliceSweep(3), 1e-4f, "zero sweep zero");
            Assert.Near(0f, pie.GetSliceSweep(4), 1e-4f, "negative sweep zero");

            float sum = 0f;
            for (int i = 0; i < pie.Slices.Count; i++)
            {
                Assert.True(pie.GetSliceSweep(i) >= 0f, "non-negative sweep");
                sum += pie.GetSliceSweep(i);
            }
            Assert.Near(TwoPi, sum, 1e-3f, "sweeps fill circle");

            Assert.Equal(0, pie.FindSliceAtAngle((float)(Math.PI * 0.25)), "first quadrant");
            Assert.Equal(0, pie.FindSliceAtAngle((float)(Math.PI * 0.75)), "second quadrant still a");
            Assert.Equal(1, pie.FindSliceAtAngle((float)(Math.PI * 1.25)), "third quadrant");
            Assert.Equal(1, pie.FindSliceAtAngle((float)(-Math.PI * 0.25)), "negative angle wraps");

            pie.StartAngle = 90f;
            pie.ComputeSlices();
            float firstStart = VoguePie3D.NormalizeAngle(pie.GetSliceStartAngle(0));
            Assert.Near((float)(Math.PI * 0.5), firstStart, 1e-4f, "start angle offset");
            Assert.Equal(0, pie.FindSliceAtAngle((float)(Math.PI * 0.5 + 0.1)), "slice after offset start");
            Assert.Equal(1, pie.FindSliceAtAngle((float)(Math.PI * 0.5 + Math.PI + 0.1)), "second slice after offset start");
        }
    }
}
