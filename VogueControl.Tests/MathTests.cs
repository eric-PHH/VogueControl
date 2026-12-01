using System;
using VogueControl;

namespace VogueControl.Tests
{
    internal static class MathTests
    {
        public static void Run()
        {
            Vec3 a = new Vec3(1, 0, 0);
            Vec3 b = new Vec3(0, 1, 0);
            Assert.Near(0f, Vec3.Dot(a, b), 1e-5f, "dot orthogonal");
            Vec3 c = Vec3.Cross(a, b);
            Assert.Near(0f, c.X, 1e-5f, "cross.x");
            Assert.Near(0f, c.Y, 1e-5f, "cross.y");
            Assert.Near(1f, c.Z, 1e-5f, "cross.z");

            Mat4 t = Mat4.Translation(2, 3, 4);
            Vec3 p = t.TransformPoint(new Vec3(1, 1, 1));
            Assert.Near(3f, p.X, 1e-5f, "translation.x");
            Assert.Near(4f, p.Y, 1e-5f, "translation.y");
            Assert.Near(5f, p.Z, 1e-5f, "translation.z");

            Vec3 q = Mat4.Identity.TransformPoint(new Vec3(2, -1, 0.5f));
            Assert.Near(2f, q.X, 1e-5f, "identity.x");
            Assert.Near(-1f, q.Y, 1e-5f, "identity.y");
            Assert.Near(0.5f, q.Z, 1e-5f, "identity.z");

            Mat4 view = Mat4.LookAt(new Vec3(0, 0, 3), Vec3.Zero, Vec3.Up);
            Vec3 eye = view.TransformPoint(new Vec3(0, 0, 3));
            Assert.Near(0f, eye.X, 1e-4f, "lookat eye.x");
            Assert.Near(0f, eye.Y, 1e-4f, "lookat eye.y");
            Assert.Near(0f, eye.Z, 1e-4f, "lookat eye.z");
            Vec3 target = view.TransformPoint(Vec3.Zero);
            Assert.Near(-3f, target.Z, 1e-4f, "lookat target.z");

            Mat4 proj = Mat4.PerspectiveFieldOfView(45f, 1.5f, 0.1f, 100f);
            Vec3 nearPoint = proj.TransformPoint(new Vec3(0, 0, -0.1f));
            Assert.Near(0f, nearPoint.Z, 1e-4f, "projection near z");
            Vec3 farPoint = proj.TransformPoint(new Vec3(0, 0, -100f));
            Assert.Near(1f, farPoint.Z / 100f, 1e-3f, "projection far ndc z");
        }
    }
}
