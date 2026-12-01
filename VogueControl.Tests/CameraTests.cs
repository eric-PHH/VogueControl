using System;
using System.Drawing;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class CameraTests
    {
        public static void Run()
        {
            VogueCamera cam = new VogueCamera();
            Assert.Near(10f, cam.Position.Length(), 0.001f, "camera distance");

            cam.Pitch = 120f;
            Assert.Near(89f, cam.Pitch, 0.001f, "pitch upper clamp");
            cam.Pitch = -120f;
            Assert.Near(-89f, cam.Pitch, 0.001f, "pitch lower clamp");

            cam.Pitch = 20f;
            cam.Orbit(45f, 0f);
            Assert.Near(10f, (cam.Position - cam.Target).Length(), 0.001f, "orbit preserves distance");

            cam.Yaw = 0f;
            cam.Pitch = 0f;
            cam.Distance = 10f;
            Assert.True(cam.WorldToScreen(Vec3.Zero, 400, 300, out float sx, out float sy, out float d), "world to screen");
            Assert.Near(200f, sx, 0.5f, "target screen x");
            Assert.Near(150f, sy, 0.5f, "target screen y");

            Assert.True(cam.WorldToScreen(new Vec3(0, 1, 0), 400, 300, out float ux, out float uy, out float ud), "above world to screen");
            Assert.True(uy < 150f, "above point projects above center");

            cam.Reset();
            Assert.Near(-35f, cam.Yaw, 0.001f, "reset yaw");
            Assert.Near(25f, cam.Pitch, 0.001f, "reset pitch");
            Assert.Near(10f, cam.Distance, 0.001f, "reset distance");
            Assert.Near(0f, cam.Target.X, 0.001f, "reset target x");

            cam.Yaw = 0f;
            cam.Pitch = 30f;
            cam.GetWorldRay(new Point(200, 150), 400, 300, out Vec3 origin, out Vec3 dir);
            Assert.Near(0f, dir.X, 1e-3f, "center ray.x");
            Assert.True(dir.Z < 0f, "center ray points into scene");
        }
    }
}
