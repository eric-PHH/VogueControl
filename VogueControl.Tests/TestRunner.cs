using System;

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
            if (Assert.Failures == 0)
            {
                Console.WriteLine("All tests passed.");
                return 0;
            }
            Console.Error.WriteLine(Assert.Failures + " failure(s).");
            return 1;
        }
    }
}
