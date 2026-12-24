using System;

namespace VogueControl
{
    public struct Vec3
    {
        public float X, Y, Z;

        public Vec3(float x, float y, float z) { X = x; Y = y; Z = z; }

        public static readonly Vec3 Zero = new Vec3(0, 0, 0);
        public static readonly Vec3 One = new Vec3(1, 1, 1);
        public static readonly Vec3 UnitX = new Vec3(1, 0, 0);
        public static readonly Vec3 UnitY = new Vec3(0, 1, 0);
        public static readonly Vec3 UnitZ = new Vec3(0, 0, 1);
        public static readonly Vec3 Up = new Vec3(0, 1, 0);

        public float LengthSquared { get { return X * X + Y * Y + Z * Z; } }
        public float Length() { return (float)Math.Sqrt(LengthSquared); }

        public Vec3 Normalize()
        {
            float len = Length();
            return len > 1e-6f ? new Vec3(X / len, Y / len, Z / len) : Zero;
        }

        public static float Dot(Vec3 a, Vec3 b)
        {
            return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        }

        public static Vec3 Cross(Vec3 a, Vec3 b)
        {
            return new Vec3(
                a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z,
                a.X * b.Y - a.Y * b.X);
        }

        public static Vec3 operator +(Vec3 a, Vec3 b) { return new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static Vec3 operator -(Vec3 a, Vec3 b) { return new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static Vec3 operator -(Vec3 a) { return new Vec3(-a.X, -a.Y, -a.Z); }
        public static Vec3 operator *(Vec3 a, float s) { return new Vec3(a.X * s, a.Y * s, a.Z * s); }
        public static Vec3 operator *(float s, Vec3 a) { return a * s; }
    }

    public struct Vec4
    {
        public float X, Y, Z, W;

        public Vec4(float x, float y, float z, float w) { X = x; Y = y; Z = z; W = w; }
    }

    public struct Mat4
    {
        public float M11, M12, M13, M14;
        public float M21, M22, M23, M24;
        public float M31, M32, M33, M34;
        public float M41, M42, M43, M44;

        public static Mat4 Identity
        {
            get
            {
                Mat4 m = new Mat4();
                m.M11 = 1f; m.M22 = 1f; m.M33 = 1f; m.M44 = 1f;
                return m;
            }
        }

        public static Mat4 Translation(float x, float y, float z)
        {
            Mat4 m = Identity;
            m.M41 = x; m.M42 = y; m.M43 = z;
            return m;
        }

        public static Mat4 Translation(Vec3 offset)
        {
            return Translation(offset.X, offset.Y, offset.Z);
        }

        public static Mat4 Scale(float x, float y, float z)
        {
            Mat4 m = new Mat4();
            m.M11 = x; m.M22 = y; m.M33 = z; m.M44 = 1f;
            return m;
        }

        public static Mat4 RotationX(float radians)
        {
            float c = (float)Math.Cos(radians);
            float s = (float)Math.Sin(radians);
            Mat4 m = Identity;
            m.M22 = c; m.M23 = s; m.M32 = -s; m.M33 = c;
            return m;
        }

        public static Mat4 RotationY(float radians)
        {
            float c = (float)Math.Cos(radians);
            float s = (float)Math.Sin(radians);
            Mat4 m = Identity;
            m.M11 = c; m.M13 = -s; m.M31 = s; m.M33 = c;
            return m;
        }

        public static Mat4 RotationZ(float radians)
        {
            float c = (float)Math.Cos(radians);
            float s = (float)Math.Sin(radians);
            Mat4 m = Identity;
            m.M11 = c; m.M12 = s; m.M21 = -s; m.M22 = c;
            return m;
        }

        public static Mat4 Multiply(Mat4 a, Mat4 b)
        {
            Mat4 m = new Mat4();
            m.M11 = a.M11 * b.M11 + a.M12 * b.M21 + a.M13 * b.M31 + a.M14 * b.M41;
            m.M12 = a.M11 * b.M12 + a.M12 * b.M22 + a.M13 * b.M32 + a.M14 * b.M42;
            m.M13 = a.M11 * b.M13 + a.M12 * b.M23 + a.M13 * b.M33 + a.M14 * b.M43;
            m.M14 = a.M11 * b.M14 + a.M12 * b.M24 + a.M13 * b.M34 + a.M14 * b.M44;
            m.M21 = a.M21 * b.M11 + a.M22 * b.M21 + a.M23 * b.M31 + a.M24 * b.M41;
            m.M22 = a.M21 * b.M12 + a.M22 * b.M22 + a.M23 * b.M32 + a.M24 * b.M42;
            m.M23 = a.M21 * b.M13 + a.M22 * b.M23 + a.M23 * b.M33 + a.M24 * b.M43;
            m.M24 = a.M21 * b.M14 + a.M22 * b.M24 + a.M23 * b.M34 + a.M24 * b.M44;
            m.M31 = a.M31 * b.M11 + a.M32 * b.M21 + a.M33 * b.M31 + a.M34 * b.M41;
            m.M32 = a.M31 * b.M12 + a.M32 * b.M22 + a.M33 * b.M32 + a.M34 * b.M42;
            m.M33 = a.M31 * b.M13 + a.M32 * b.M23 + a.M33 * b.M33 + a.M34 * b.M43;
            m.M34 = a.M31 * b.M14 + a.M32 * b.M24 + a.M33 * b.M34 + a.M34 * b.M44;
            m.M41 = a.M41 * b.M11 + a.M42 * b.M21 + a.M43 * b.M31 + a.M44 * b.M41;
            m.M42 = a.M41 * b.M12 + a.M42 * b.M22 + a.M43 * b.M32 + a.M44 * b.M42;
            m.M43 = a.M41 * b.M13 + a.M42 * b.M23 + a.M43 * b.M33 + a.M44 * b.M43;
            m.M44 = a.M41 * b.M14 + a.M42 * b.M24 + a.M43 * b.M34 + a.M44 * b.M44;
            return m;
        }

        public static Mat4 LookAt(Vec3 eye, Vec3 target, Vec3 up)
        {
            Vec3 zaxis = (eye - target).Normalize();
            Vec3 xaxis = Vec3.Cross(up, zaxis).Normalize();
            Vec3 yaxis = Vec3.Cross(zaxis, xaxis);
            Mat4 m = new Mat4();
            m.M11 = xaxis.X; m.M12 = yaxis.X; m.M13 = zaxis.X; m.M14 = 0f;
            m.M21 = xaxis.Y; m.M22 = yaxis.Y; m.M23 = zaxis.Y; m.M24 = 0f;
            m.M31 = xaxis.Z; m.M32 = yaxis.Z; m.M33 = zaxis.Z; m.M34 = 0f;
            m.M41 = -Vec3.Dot(xaxis, eye);
            m.M42 = -Vec3.Dot(yaxis, eye);
            m.M43 = -Vec3.Dot(zaxis, eye);
            m.M44 = 1f;
            return m;
        }

        public static Mat4 PerspectiveFieldOfView(float fovYDegrees, float aspect, float near, float far)
        {
            float fov = fovYDegrees * (float)Math.PI / 180f;
            float h = 1f / (float)Math.Tan(fov * 0.5f);
            float w = h / aspect;
            Mat4 m = new Mat4();
            m.M11 = w;
            m.M22 = h;
            m.M33 = far / (near - far);
            m.M34 = -1f;
            m.M43 = near * far / (near - far);
            return m;
        }

        public Vec3 TransformPoint(Vec3 p)
        {
            return new Vec3(
                p.X * M11 + p.Y * M21 + p.Z * M31 + M41,
                p.X * M12 + p.Y * M22 + p.Z * M32 + M42,
                p.X * M13 + p.Y * M23 + p.Z * M33 + M43);
        }

        public Vec3 TransformDirection(Vec3 d)
        {
            return new Vec3(
                d.X * M11 + d.Y * M21 + d.Z * M31,
                d.X * M12 + d.Y * M22 + d.Z * M32,
                d.X * M13 + d.Y * M23 + d.Z * M33);
        }
    }
}
