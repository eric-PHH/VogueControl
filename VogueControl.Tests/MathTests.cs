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

            // Rotation sign conventions under row-vector p' = p * M.
            Mat4 rz = Mat4.RotationZ((float)(Math.PI / 2));
            Vec3 rotatedZ = rz.TransformPoint(Vec3.UnitX);
            Assert.Near(0f, rotatedZ.X, 1e-5f, "rotationZ x");
            Assert.Near(1f, rotatedZ.Y, 1e-5f, "rotationZ y");
            Assert.Near(0f, rotatedZ.Z, 1e-5f, "rotationZ z");

            Mat4 rx = Mat4.RotationX((float)(Math.PI / 2));
            Vec3 rotatedX = rx.TransformPoint(Vec3.UnitY);
            Assert.Near(0f, rotatedX.X, 1e-5f, "rotationX x");
            Assert.Near(0f, rotatedX.Y, 1e-5f, "rotationX y");
            Assert.Near(1f, rotatedX.Z, 1e-5f, "rotationX z");

            Mat4 ry = Mat4.RotationY((float)(Math.PI / 2));
            Vec3 rotatedY = ry.TransformPoint(Vec3.UnitX);
            Assert.Near(0f, rotatedY.X, 1e-5f, "rotationY x");
            Assert.Near(0f, rotatedY.Y, 1e-5f, "rotationY y");
            Assert.Near(-1f, rotatedY.Z, 1e-5f, "rotationY z");

            // Row-vector multiply ordering: p * (A * B) == (p * A) * B.
            Mat4 A = Mat4.Translation(1, 2, 3);
            Mat4 B = Mat4.Scale(2, 2, 2);
            Vec3 p0 = new Vec3(1, 1, 1);
            Vec3 combined = Mat4.Multiply(A, B).TransformPoint(p0);
            Vec3 sequential = B.TransformPoint(A.TransformPoint(p0));
            Assert.Near(4f, combined.X, 1e-5f, "multiply order x");
            Assert.Near(6f, combined.Y, 1e-5f, "multiply order y");
            Assert.Near(8f, combined.Z, 1e-5f, "multiply order z");
            Assert.Near(combined.X, sequential.X, 1e-5f, "multiply order matches sequential x");
            Assert.Near(combined.Y, sequential.Y, 1e-5f, "multiply order matches sequential y");
            Assert.Near(combined.Z, sequential.Z, 1e-5f, "multiply order matches sequential z");

            Vec3 scaled = Mat4.Scale(2, 2, 2).TransformPoint(new Vec3(1, 1, 1));
            Assert.Near(2f, scaled.X, 1e-5f, "scale x");
            Assert.Near(2f, scaled.Y, 1e-5f, "scale y");
            Assert.Near(2f, scaled.Z, 1e-5f, "scale z");

            // TransformDirection ignores translation.
            Vec3 direction = Mat4.Translation(2, 3, 4).TransformDirection(new Vec3(1, 1, 1));
            Assert.Near(1f, direction.X, 1e-5f, "direction ignores translation x");
            Assert.Near(1f, direction.Y, 1e-5f, "direction ignores translation y");
            Assert.Near(1f, direction.Z, 1e-5f, "direction ignores translation z");

            // Normalize of a zero-length vector is Zero and finite.
            Vec3 normalizedZero = Vec3.Zero.Normalize();
            Assert.Near(0f, normalizedZero.X, 1e-5f, "normalize zero x");
            Assert.Near(0f, normalizedZero.Y, 1e-5f, "normalize zero y");
            Assert.Near(0f, normalizedZero.Z, 1e-5f, "normalize zero z");
            Assert.True(!float.IsNaN(normalizedZero.X) && !float.IsNaN(normalizedZero.Y) && !float.IsNaN(normalizedZero.Z),
                "normalize zero finite");

            // Off-axis LookAt keeps the up axis unflipped.
            Mat4 offAxisView = Mat4.LookAt(new Vec3(3, 3, 3), Vec3.Zero, Vec3.Up);
            Vec3 worldXInView = offAxisView.TransformDirection(Vec3.UnitX);
            Vec3 worldYInView = offAxisView.TransformDirection(Vec3.UnitY);
            Assert.True(worldXInView.X > 0f, "offaxis lookat world +X view x positive");
            Assert.True(worldYInView.Y > 0f, "offaxis lookat world +Y view y positive");

            // Projection contract: homogeneous W is implicit (w = -view.Z), so M34 = -1.
            Assert.True(proj.M34 == -1f, "projection M34 is -1");
            Assert.Near(0f, nearPoint.Z / 0.1f, 1e-4f, "projection near ndc z with implicit w");
            Assert.Near(1f, farPoint.Z / 100f, 1e-3f, "projection far ndc z with implicit w");
        }
    }
}
