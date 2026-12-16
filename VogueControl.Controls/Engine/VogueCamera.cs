using System;

namespace VogueControl
{
    public sealed class VogueCamera
    {
        public const float DefaultYaw = -35f;
        public const float DefaultPitch = 25f;
        public const float DefaultDistance = 10f;

        private Vec3 _target = Vec3.Zero;
        private float _yaw = DefaultYaw;
        private float _pitch = DefaultPitch;
        private float _distance = DefaultDistance;
        private float _fov = 45f;
        private float _nearPlane = 0.1f;
        private float _farPlane = 1000f;
        private Mat4 _view;
        private bool _viewDirty = true;

        public Vec3 Target
        {
            get { return _target; }
            set { _target = value; _viewDirty = true; }
        }

        public float Yaw
        {
            get { return _yaw; }
            set { _yaw = value; _viewDirty = true; }
        }

        public float Pitch
        {
            get { return _pitch; }
            set { _pitch = Clamp(value, -89f, 89f); _viewDirty = true; }
        }

        public float Distance
        {
            get { return _distance; }
            set { _distance = Clamp(value, Math.Min(NearPlane * 2f, 10000f), 10000f); _viewDirty = true; }
        }

        public float Fov
        {
            get { return _fov; }
            set { _fov = Clamp(value, 10f, 120f); }
        }

        public float NearPlane
        {
            get { return _nearPlane; }
            set
            {
                _nearPlane = Math.Max(0.001f, value);
                if (_farPlane < _nearPlane + 1f)
                {
                    _farPlane = _nearPlane + 1f;
                }
                if (_distance < _nearPlane * 2f)
                {
                    _distance = Math.Min(_nearPlane * 2f, 10000f);
                    _viewDirty = true;
                }
            }
        }

        public float FarPlane
        {
            get { return _farPlane; }
            set { _farPlane = Math.Max(NearPlane + 1f, value); }
        }

        public Vec3 Position
        {
            get
            {
                float yaw = _yaw * (float)Math.PI / 180f;
                float pitch = _pitch * (float)Math.PI / 180f;
                float cp = (float)Math.Cos(pitch);
                return _target + new Vec3(
                    _distance * cp * (float)Math.Sin(yaw),
                    _distance * (float)Math.Sin(pitch),
                    _distance * cp * (float)Math.Cos(yaw));
            }
        }

        public Vec3 Forward { get { return (_target - Position).Normalize(); } }
        public Vec3 Right { get { return Vec3.Cross(Forward, Vec3.Up).Normalize(); } }
        public Vec3 Up { get { return Vec3.Cross(Right, Forward).Normalize(); } }

        public Mat4 ViewMatrix
        {
            get
            {
                if (_viewDirty)
                {
                    _view = Mat4.LookAt(Position, _target, Vec3.Up);
                    _viewDirty = false;
                }
                return _view;
            }
        }

        public Mat4 GetProjectionMatrix(int width, int height)
        {
            float aspect = (width <= 0 || height <= 0) ? 1f : width / (float)height;
            return Mat4.PerspectiveFieldOfView(_fov, aspect, _nearPlane, _farPlane);
        }

        public void Orbit(float deltaYaw, float deltaPitch)
        {
            Yaw = _yaw + deltaYaw;
            Pitch = _pitch + deltaPitch;
        }

        public void Zoom(float factor)
        {
            Distance = _distance * factor;
        }

        public void Pan(float deltaXPixels, float deltaYPixels)
        {
            float scale = _distance * 0.0016f;
            Target = _target + Right * (-deltaXPixels * scale) + Up * (deltaYPixels * scale);
        }

        public void Reset()
        {
            _target = Vec3.Zero;
            _yaw = DefaultYaw;
            _pitch = DefaultPitch;
            _distance = DefaultDistance;
            _fov = 45f;
            _nearPlane = 0.1f;
            _farPlane = 1000f;
            _viewDirty = true;
        }

        public void Frame(Vec3 center, float radius)
        {
            float r = float.IsNaN(radius) || float.IsInfinity(radius) ? 0.5f : Math.Max(0.5f, radius);
            float distance = r / (float)Math.Tan(_fov * (float)Math.PI / 360f) * 1.35f;
            _target = center;
            _viewDirty = true;
            Distance = distance;
        }

        public bool WorldToScreen(Vec3 world, int width, int height, out float screenX, out float screenY, out float depth)
        {
            screenX = 0f;
            screenY = 0f;
            depth = 0f;
            if (width <= 0 || height <= 0)
            {
                return false;
            }
            Vec3 view = ViewMatrix.TransformPoint(world);
            if (view.Z > -_nearPlane)
            {
                return false;
            }
            float w = -view.Z;
            if (w <= 1e-5f)
            {
                return false;
            }
            Vec3 clip = GetProjectionMatrix(width, height).TransformPoint(view);
            float nx = clip.X / w;
            float ny = clip.Y / w;
            float nz = clip.Z / w;
            screenX = (nx + 1f) * 0.5f * width;
            screenY = (1f - ny) * 0.5f * height;
            depth = nz;
            return true;
        }

        public void GetWorldRay(int pixelX, int pixelY, int width, int height, out Vec3 origin, out Vec3 direction)
        {
            if (width <= 0 || height <= 0)
            {
                origin = Position;
                direction = Forward;
                return;
            }
            float nx = 2f * pixelX / width - 1f;
            float ny = 1f - 2f * pixelY / height;
            float aspect = height <= 0 ? 1f : width / (float)height;
            float tanHalf = (float)Math.Tan(_fov * (float)Math.PI / 360f);
            origin = Position;
            direction = (Right * (nx * tanHalf * aspect) + Up * (ny * tanHalf) + Forward).Normalize();
        }

        private static float Clamp(float v, float min, float max)
        {
            return v < min ? min : (v > max ? max : v);
        }
    }
}
