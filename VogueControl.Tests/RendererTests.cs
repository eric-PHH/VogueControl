using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class RendererTests
    {
        private const int White = unchecked((int)0xFFFFFFFF);
        private const int Red = unchecked((int)0xFFFF3030);
        private const int Green = unchecked((int)0xFF30FF60);

        public static void Run()
        {
            VogueCamera camera = new VogueCamera
            {
                Yaw = 0f,
                Pitch = 0f,
                Distance = 5f,
                Target = Vec3.Zero
            };

            using (Bitmap bmp = Render(Scene(Triangle(0f, false, White), White), camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > 200 && center.G > 200 && center.B > 200, "triangle center is lit");
                int covered = CountBright(bmp);
                Assert.True(covered > 1000, "triangle covers pixels, got " + covered);
            }

            VogueScene layers = new VogueScene();
            ApplyFlatLighting(layers);
            layers.Meshes.Add(new VogueMeshInstance { Mesh = Triangle(-0.2f, false, Green), Material = new VogueMaterial { BaseColor = Green } });
            layers.Meshes.Add(new VogueMeshInstance { Mesh = Triangle(0.2f, false, Red), Material = new VogueMaterial { BaseColor = Red } });
            using (Bitmap bmp = Render(layers, camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > center.G, "z buffer keeps nearer red on top");
            }

            using (Bitmap bmp = Render(Scene(Triangle(0f, true, White), White), camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R < 60 && center.G < 60 && center.B < 60, "back face is culled");
            }

            using (Bitmap bmp = Render(Scene(Triangle(10f, false, White), White), camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R < 60 && center.G < 60 && center.B < 60, "triangle behind camera is clipped");
            }

            VogueScene lineScene = new VogueScene();
            ApplyFlatLighting(lineScene);
            lineScene.Lines.Add(new VogueLine3D
            {
                Start = new Vec3(-1f, 0f, 0f),
                End = new Vec3(1f, 0f, 0f),
                WidthPixels = 6f,
                Color = White
            });
            using (Bitmap bmp = Render(lineScene, camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > 150, "3d line renders at center");
            }

            VogueScene pointScene = new VogueScene();
            ApplyFlatLighting(pointScene);
            pointScene.Points.Add(new VoguePointSprite
            {
                Position = Vec3.Zero,
                SizePixels = 12f,
                Color = White,
                BorderColor = Red
            });
            using (Bitmap bmp = Render(pointScene, camera))
            {
                Color center = bmp.GetPixel(100, 100);
                Assert.True(center.R > 150 && center.G > 150, "point sprite renders at center");
            }
        }

        private static VogueScene Scene(VogueMesh mesh, int color)
        {
            VogueScene scene = new VogueScene();
            ApplyFlatLighting(scene);
            scene.Meshes.Add(new VogueMeshInstance { Mesh = mesh, Material = new VogueMaterial { BaseColor = color } });
            return scene;
        }

        private static void ApplyFlatLighting(VogueScene scene)
        {
            scene.AmbientColor = Vec3.One;
            scene.AmbientIntensity = 1f;
            scene.LightIntensity = 0f;
            scene.RimIntensity = 0f;
            scene.FogStart = 1000f;
            scene.FogEnd = 1001f;
        }

        private static VogueMesh Triangle(float z, bool reverse, int color)
        {
            Vec3[] points =
            {
                new Vec3(-1f, -1f, z),
                new Vec3(1f, -1f, z),
                new Vec3(0f, 1f, z)
            };
            if (reverse)
            {
                Vec3 tmp = points[1];
                points[1] = points[2];
                points[2] = tmp;
            }
            Vec3 normal = reverse ? -Vec3.UnitZ : Vec3.UnitZ;
            return new VogueMesh
            {
                Positions = points,
                Normals = new[] { normal, normal, normal },
                Colors = new[] { color, color, color },
                Indices = new[] { 0, 1, 2 },
                BoundsMin = new Vec3(-1f, -1f, z),
                BoundsMax = new Vec3(1f, 1f, z)
            };
        }

        private static Bitmap Render(VogueScene scene, VogueCamera camera)
        {
            Bitmap bmp = new Bitmap(200, 200);
            VogueRenderer renderer = new VogueRenderer();
            try
            {
                renderer.Render(scene, camera, new VogueTheme(), 200, 200, 1f, bmp);
            }
            finally
            {
                renderer.Dispose();
            }
            return bmp;
        }

        private static int CountBright(Bitmap bmp)
        {
            int count = 0;
            for (int y = 0; y < bmp.Height; y++)
            {
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.R > 100 && c.G > 100 && c.B > 100)
                    {
                        count++;
                    }
                }
            }
            return count;
        }
    }
}
