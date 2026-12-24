using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class ControlTests
    {
        private sealed class TestControl : Vogue3DControl
        {
            protected override void BuildScene()
            {
                Scene.Clear();
                Scene.AmbientColor = Vec3.One;
                Scene.AmbientIntensity = 1f;
                Scene.LightIntensity = 0f;
                Scene.RimIntensity = 0f;
                Scene.FogStart = 1000f;
                Scene.FogEnd = 1001f;
                VogueMesh mesh = new VogueMesh
                {
                    Positions = new[]
                    {
                        new Vec3(-1f, -1f, 0f),
                        new Vec3(1f, -1f, 0f),
                        new Vec3(0f, 1f, 0f)
                    },
                    Normals = new[] { Vec3.UnitZ, Vec3.UnitZ, Vec3.UnitZ },
                    Colors = new[]
                    {
                        unchecked((int)0xFFFFFFFF),
                        unchecked((int)0xFFFFFFFF),
                        unchecked((int)0xFFFFFFFF)
                    },
                    Indices = new[] { 0, 1, 2 },
                    BoundsMin = new Vec3(-1f, -1f, 0f),
                    BoundsMax = new Vec3(1f, 1f, 0f)
                };
                Scene.Meshes.Add(new VogueMeshInstance
                {
                    Mesh = mesh,
                    Material = new VogueMaterial { BaseColor = unchecked((int)0xFFFFFFFF) }
                });
            }
        }

        public static void Run()
        {
            using (TestControl control = new TestControl())
            {
                control.CameraYaw = 0f;
                control.CameraPitch = 0f;
                control.CameraDistance = 5f;
                using (Bitmap bmp = control.RenderToBitmap(200, 200))
                {
                    Assert.Equal(200, bmp.Width, "offscreen width");
                    Assert.Equal(200, bmp.Height, "offscreen height");
                    Color center = bmp.GetPixel(100, 100);
                    Assert.True(center.R > 200 && center.G > 200 && center.B > 200, "control renders dense geometry");
                }

                control.AutoRotate = true;
                control.RotationSpeed = 20f;
                Assert.True(control.AutoRotate, "auto rotate enabled");
                control.AutoRotate = false;
            }
        }
    }
}
