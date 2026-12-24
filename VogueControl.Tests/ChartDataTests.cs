using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class ChartDataTests
    {
        public static void Run()
        {
            VogueChart3D chart = new VogueChart3D();
            chart.ComputeRanges(out float x0, out float x1, out float y0, out float y1, out float z0, out float z1);
            Assert.Near(-1f, x0, 1e-4f, "empty xmin");
            Assert.Near(1f, x1, 1e-4f, "empty xmax");
            Assert.Near(-1f, z0, 1e-4f, "empty zmin");

            chart.Mode = VogueChart3DMode.Line;
            VogueSeries3D series = new VogueSeries3D { Name = "s" };
            series.Points.Add(new VoguePoint3D(1f, 2f, 3f, "a"));
            series.Points.Add(new VoguePoint3D(3f, 4f, 5f, "b"));
            series.Points.Add(new VoguePoint3D(float.NaN, 0f, 0f, "bad"));
            chart.Series.Add(series);
            chart.ComputeRanges(out x0, out x1, out y0, out y1, out z0, out z1);
            Assert.True(x0 < 1f && x1 > 3f, "line x range padded");
            Assert.True(y0 < 2f && y1 > 4f, "line y range padded");
            Assert.True(z0 < 3f && z1 > 5f, "line z range padded");
            Assert.True(!float.IsNaN(x0), "nan point ignored");

            chart.Mode = VogueChart3DMode.Bar;
            chart.ComputeRanges(out x0, out x1, out y0, out y1, out z0, out z1);
            Assert.True(z0 < 0f, "bar range includes zero baseline");
            Assert.True(z1 > 5f, "bar range keeps top");

            chart.Series.Clear();
            chart.Surface = new VogueSurfaceData
            {
                Heights = new float[2, 2]
                {
                    { -1f, 0f },
                    { 1f, 3f }
                },
                XMin = 0f,
                XMax = 2f,
                YMin = -1f,
                YMax = 1f
            };
            chart.Mode = VogueChart3DMode.Surface;
            chart.ComputeRanges(out x0, out x1, out y0, out y1, out z0, out z1);
            Assert.True(x0 < 0f && x1 > 2f, "surface x range padded");
            Assert.True(y0 < -1f && y1 > 1f, "surface y range padded");
            Assert.True(z0 < -1f && z1 > 3f, "surface z range padded");
        }
    }
}
