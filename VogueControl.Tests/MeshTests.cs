using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class MeshTests
    {
        public static void Run()
        {
            VogueMesh box = VogueMesh.BuildBox(Vec3.Zero, new Vec3(2, 4, 6), Color.White);
            Assert.Equal(12, box.TriangleCount, "box triangle count");
            Assert.Equal(24, box.Positions.Length, "box vertex count");
            Assert.Near(1f, box.BoundsMax.X, 1e-5f, "box bounds max x");
            Assert.Near(2f, box.BoundsMax.Y, 1e-5f, "box bounds max y");
            Assert.Near(3f, box.BoundsMax.Z, 1e-5f, "box bounds max z");
            Assert.Near(-1f, box.BoundsMin.X, 1e-5f, "box bounds min x");

            float[,] heights = new float[3, 3]
            {
                { 0f, 0f, 0f },
                { 0f, 1f, 0f },
                { 0f, 0f, 0f }
            };
            VogueMesh grid = VogueMesh.BuildSurfaceGrid(heights, -1f, 1f, -1f, 1f, Color.Black, Color.White);
            Assert.Equal(8, grid.TriangleCount, "surface triangle count");
            Assert.Equal(9, grid.Positions.Length, "surface vertex count");
            Assert.Near(1f, grid.BoundsMax.Z, 1e-5f, "surface max height");

            // 4x4 grid = 9 cells = 18 triangles; a NaN at [1,1] removes the 4 cells touching it.
            float[,] holed = new float[4, 4];
            holed[1, 1] = float.NaN;
            VogueMesh holeMesh = VogueMesh.BuildSurfaceGrid(holed, -1f, 1f, -1f, 1f, Color.Black, Color.White);
            Assert.Equal(10, holeMesh.TriangleCount, "surface skips triangles touching NaN");

            float[,] allHoles = new float[2, 2]
            {
                { float.NaN, float.NaN },
                { float.NaN, float.NaN }
            };
            VogueMesh emptyMesh = VogueMesh.BuildSurfaceGrid(allHoles, -1f, 1f, -1f, 1f, Color.Black, Color.White);
            Assert.Equal(0, emptyMesh.TriangleCount, "all-NaN surface is empty");

            VogueMesh disc = VogueMesh.BuildDisc(0f, 1f, 0f, -0.2f, 0f, (float)Math.PI * 2f, 16, Color.Gold);
            Assert.True(disc.TriangleCount > 50, "disc triangle count");
            for (int i = 0; i < disc.Normals.Length; i++)
            {
                Assert.Near(1f, disc.Normals[i].Length(), 1e-4f, "disc normal unit length " + i);
            }

            VogueMesh donut = VogueMesh.BuildDisc(0.45f, 1f, 0f, -0.2f, 0f, (float)Math.PI * 2f, 16, Color.Gold);
            Assert.True(donut.TriangleCount > disc.TriangleCount, "donut has inner wall");
        }
    }
}
