using System;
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
            cam.GetWorldRay(200, 150, 400, 300, out Vec3 origin, out Vec3 dir);
            Assert.Near(0f, dir.X, 1e-3f, "center ray.x");
            Assert.True(dir.Z < 0f, "center ray points into scene");

            // Zoom clamps and remains finite.
            cam.Reset();
            cam.Zoom(0.5f);
            Assert.Near(5f, cam.Distance, 0.001f, "zoom halves distance");
            cam.Zoom(1e9f);
            Assert.Near(10000f, cam.Distance, 0.001f, "zoom upper clamp");
            Assert.True(Finite(cam.Distance), "zoom distance finite");

            // Pan moves the projected world origin right and down.
            cam.Reset();
            cam.Yaw = 0f;
            cam.Pitch = 0f;
            cam.Distance = 10f;
            cam.Target = Vec3.Zero;
            cam.Pan(10f, 10f);
            Assert.True(Finite(cam.Target.X) && Finite(cam.Target.Y) && Finite(cam.Target.Z), "pan target finite");
            Assert.True(cam.WorldToScreen(Vec3.Zero, 400, 300, out float panX, out float panY, out float panDepth), "pan origin visible");
            Assert.True(panX > 200f, "pan moves origin right");
            Assert.True(panY > 150f, "pan moves origin down");

            // Frame sets target and distance, clamps large radii, sanitizes NaN.
            cam.Reset();
            cam.Fov = 45f;
            cam.Frame(new Vec3(1, 2, 3), 4f);
            Assert.Near(1f, cam.Target.X, 1e-3f, "frame target x");
            Assert.Near(2f, cam.Target.Y, 1e-3f, "frame target y");
            Assert.Near(3f, cam.Target.Z, 1e-3f, "frame target z");
            float expectedFrameDistance = 4f / (float)Math.Tan(45f * (float)Math.PI / 360f) * 1.35f;
            Assert.Near(expectedFrameDistance, cam.Distance, 1e-3f, "frame distance");
            cam.Frame(Vec3.Zero, 4000f);
            Assert.True(cam.Distance <= 10000f, "frame distance upper clamp");
            Assert.True(Finite(cam.Distance), "frame large radius distance finite");
            cam.Frame(Vec3.Zero, float.NaN);
            Assert.True(
                Finite(cam.Target.X) && Finite(cam.Target.Y) && Finite(cam.Target.Z) &&
                Finite(cam.Distance) && Finite(cam.Fov) && Finite(cam.NearPlane) && Finite(cam.FarPlane),
                "frame NaN leaves camera finite");

            // Near-plane rejection and depth mapping.
            cam.Reset();
            cam.Yaw = 0f;
            cam.Pitch = 0f;
            cam.Distance = 10f;
            cam.NearPlane = 0.1f;
            Assert.True(cam.WorldToScreen(new Vec3(0, 0, 9.9f), 400, 300, out float nearSx, out float nearSy, out float nearDepth), "near-plane point visible");
            Assert.Near(0f, nearDepth, 1e-3f, "near-plane depth");
            Assert.True(!cam.WorldToScreen(new Vec3(0, 0, 11f), 400, 300, out float behindSx, out float behindSy, out float behindDepth), "behind camera point rejected");
            Assert.Near(0f, behindSx, 1e-6f, "behind camera screen x zero");
            Assert.Near(0f, behindSy, 1e-6f, "behind camera screen y zero");
            Assert.Near(0f, behindDepth, 1e-6f, "behind camera depth zero");
            Assert.True(cam.WorldToScreen(new Vec3(0, 0, 9f), 400, 300, out float insideSx, out float insideSy, out float insideDepth), "inside point visible");
            Assert.True(cam.WorldToScreen(new Vec3(0, 0, -90f), 400, 300, out float farSx, out float farSy, out float farDepth), "far point visible");
            Assert.Near(1f, farDepth, 1e-3f, "far depth");

            // Off-center picking ray round-trips through WorldToScreen.
            cam.Reset();
            cam.Yaw = 0f;
            cam.Pitch = 0f;
            cam.Distance = 10f;
            cam.Fov = 45f;
            cam.GetWorldRay(300, 100, 400, 300, out Vec3 rayOrigin, out Vec3 rayDir);
            Vec3 rayPoint = rayOrigin + rayDir * 10f;
            Assert.True(cam.WorldToScreen(rayPoint, 400, 300, out float raySx, out float raySy, out float rayDepth), "ray round-trip visible");
            Assert.Near(300f, raySx, 0.5f, "ray round-trip screen x");
            Assert.Near(100f, raySy, 0.5f, "ray round-trip screen y");

            // View cache stays correct after target/yaw/distance changes.
            cam.Reset();
            cam.Target = new Vec3(1, 2, 3);
            Vec3 targetInView = cam.ViewMatrix.TransformPoint(cam.Target);
            Assert.Near(-cam.Distance, targetInView.Z, 1e-3f, "view cache target z after target change");
            cam.Yaw = 40f;
            targetInView = cam.ViewMatrix.TransformPoint(cam.Target);
            Assert.Near(-cam.Distance, targetInView.Z, 1e-3f, "view cache target z after yaw change");
            cam.Distance = 20f;
            targetInView = cam.ViewMatrix.TransformPoint(cam.Target);
            Assert.Near(-cam.Distance, targetInView.Z, 1e-3f, "view cache target z after distance change");

            // Clamp ordering keeps near/far/distance self-consistent.
            cam.Reset();
            cam.Distance = 5f;
            cam.NearPlane = 10f;
            Assert.True(cam.Distance >= 20f - 1e-3f, "near increase lifts distance");
            Assert.True(cam.FarPlane >= cam.NearPlane + 1f, "near increase lifts far plane");
            cam.NearPlane = 6000f;
            cam.Distance = 100f;
            Assert.True(cam.Distance <= 10000f && Finite(cam.Distance), "distance never exceeds max");

            // FOV and distance lower clamps.
            cam.Reset();
            cam.Fov = 5f;
            Assert.Near(10f, cam.Fov, 1e-3f, "fov lower clamp");
            cam.Fov = 200f;
            Assert.Near(120f, cam.Fov, 1e-3f, "fov upper clamp");
            cam.Fov = 45f;
            cam.Distance = 0f;
            Assert.True(cam.Distance >= cam.NearPlane * 2f - 1e-3f, "distance lower clamp");
            Assert.True(Finite(cam.Distance), "zero distance clamps finite");

            // Degenerate viewports reject safely without NaN output.
            cam.Reset();
            Assert.True(!cam.WorldToScreen(Vec3.Zero, 0, 300, out float degSx, out float degSy, out float degDepth), "degenerate width rejected");
            Assert.Near(0f, degSx, 1e-6f, "degenerate screen x zero");
            Assert.Near(0f, degSy, 1e-6f, "degenerate screen y zero");
            Assert.Near(0f, degDepth, 1e-6f, "degenerate depth zero");
            Assert.True(!cam.WorldToScreen(Vec3.Zero, 400, 0, out float degSx2, out float degSy2, out float degDepth2), "degenerate height rejected");
            cam.GetWorldRay(0, 0, 0, 300, out Vec3 degOrigin, out Vec3 degDir);
            Vec3 camPosition = cam.Position;
            Vec3 camForward = cam.Forward;
            Assert.Near(camPosition.X, degOrigin.X, 1e-3f, "degenerate ray origin x");
            Assert.Near(camPosition.Y, degOrigin.Y, 1e-3f, "degenerate ray origin y");
            Assert.Near(camPosition.Z, degOrigin.Z, 1e-3f, "degenerate ray origin z");
            Assert.Near(camForward.X, degDir.X, 1e-3f, "degenerate ray direction x");
            Assert.Near(camForward.Y, degDir.Y, 1e-3f, "degenerate ray direction y");
            Assert.Near(camForward.Z, degDir.Z, 1e-3f, "degenerate ray direction z");
            Assert.True(Finite(degOrigin.X) && Finite(degOrigin.Y) && Finite(degOrigin.Z), "degenerate ray origin finite");
            Assert.True(Finite(degDir.X) && Finite(degDir.Y) && Finite(degDir.Z), "degenerate ray direction finite");
        }

        private static bool Finite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
