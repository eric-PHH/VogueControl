using System;

namespace VogueControl.Tests
{
    internal static class Assert
    {
        public static int Failures;

        public static void True(bool condition, string message)
        {
            if (!condition)
            {
                Console.Error.WriteLine("FAIL: " + message);
                Failures++;
            }
        }

        public static void Near(float expected, float actual, float tolerance, string message)
        {
            bool nonFinite =
                float.IsNaN(expected) || float.IsNaN(actual) ||
                float.IsInfinity(expected) || float.IsInfinity(actual);
            if (nonFinite)
            {
                Console.Error.WriteLine("FAIL: " + message + " expected=" + expected + " actual=" + actual + " (non-finite)");
                Failures++;
                return;
            }
            if (Math.Abs(expected - actual) > tolerance)
            {
                Console.Error.WriteLine("FAIL: " + message + " expected=" + expected + " actual=" + actual);
                Failures++;
            }
        }

        public static void Equal(int expected, int actual, string message)
        {
            if (expected != actual)
            {
                Console.Error.WriteLine("FAIL: " + message + " expected=" + expected + " actual=" + actual);
                Failures++;
            }
        }
    }
}
