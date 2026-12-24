using System;
using System.IO;

namespace VogueControl.Tests
{
    internal static class TestRunner
    {
        [STAThread]
        private static int Main(string[] args)
        {
            Console.WriteLine("VogueControl tests");
            MathTests.Run();
            CameraTests.Run();
            MeshTests.Run();
            RendererTests.Run();
            ControlTests.Run();
            ChartDataTests.Run();
            ChartRenderTests.Run();
            PieDataTests.Run();
            PieRenderTests.Run();
            HeatmapDataTests.Run();
            HeatmapRenderTests.Run();
            DesignerMetadataTests.Run();

            if (Assert.Failures > 0)
            {
                Console.Error.WriteLine(Assert.Failures + " test(s) failed.");
                return 1;
            }

            Console.WriteLine("All tests passed.");
            if (args.Length > 0 && args[0] == "--samples")
            {
                RenderSamples.Run(Path.Combine(Directory.GetCurrentDirectory(), "tests", "out"));
            }
            return 0;
        }
    }
}
