using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace VogueControl
{
    public class Vogue3DControl : Control
    {
        protected readonly VogueScene Scene = new VogueScene();
        private readonly VogueCamera _camera = new VogueCamera();
        protected readonly VogueRenderer Renderer = new VogueRenderer();

        [Browsable(false)]
        public VogueCamera Camera
        {
            get { return _camera; }
        }

        private VogueTheme _theme = new VogueTheme();
        private Bitmap _frame;
        private readonly Timer _animationTimer;
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private bool _sceneDirty = true;
        private bool _dragging;
        private bool _panMode;
        private Point _lastMouse;
        private bool _autoRotate;
        private float _rotationSpeed = 18f;
        private float _supersample = 1.5f;
        private float _effectiveScale = 1.5f;
        private bool _adaptiveQuality = true;
        private int _slowFrames;
        private int _fastFrames;
        private bool _showFps;
        private int _targetFps = 60;
        private object _hoverTag;
        private Point _hoverPoint;
        private Font _fpsFont;
        private Brush _fpsBrush;
        private float _viewAspect = 1.5f;
        private bool _animationRequested;

        public Vogue3DControl()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
            BackColor = Color.FromArgb(11, 11, 15);
            Size = new Size(640, 420);
            TabStop = true;
            _animationTimer = new Timer { Interval = 16 };
            _animationTimer.Tick += OnAnimationTimerTick;
        }

        [Category("Vogue3D"), Description("背景、文本与系列调色板。")]
        public VogueTheme Theme
        {
            get { return _theme; }
            set
            {
                _theme = value ?? new VogueTheme();
                OnThemeChanged();
                Invalidate();
            }
        }

        [Category("Vogue3D"), DefaultValue(false), Description("自动旋转相机。")]
        public bool AutoRotate
        {
            get { return _autoRotate; }
            set
            {
                _autoRotate = value;
                UpdateAnimationTimer();
            }
        }

        [Category("Vogue3D"), DefaultValue(18f), Description("自动旋转速度（度/秒）。")]
        public float RotationSpeed
        {
            get { return _rotationSpeed; }
            set { _rotationSpeed = value < 0f ? 0f : value; }
        }

        [Category("Vogue3D"), DefaultValue(1.5f), Description("内部超采样倍率，1.0–2.0。")]
        public float Supersample
        {
            get { return _supersample; }
            set
            {
                _supersample = value < 1f ? 1f : (value > 2f ? 2f : value);
                _effectiveScale = _supersample;
                Invalidate();
            }
        }

        [Category("Vogue3D"), DefaultValue(true), Description("按帧耗时自动降级/恢复超采样。")]
        public bool AdaptiveQuality
        {
            get { return _adaptiveQuality; }
            set { _adaptiveQuality = value; }
        }

        [Category("Vogue3D"), DefaultValue(60), Description("动画目标帧率。")]
        public int TargetFps
        {
            get { return _targetFps; }
            set
            {
                _targetFps = value < 10 ? 10 : (value > 120 ? 120 : value);
                _animationTimer.Interval = Math.Max(1, 1000 / _targetFps);
            }
        }

        [Category("Vogue3D"), DefaultValue(false), Description("显示 FPS 与渲染耗时。")]
        public bool ShowFps
        {
            get { return _showFps; }
            set { _showFps = value; Invalidate(); }
        }

        [Category("Vogue3D"), DefaultValue(-35f), Description("相机水平角（度）。")]
        public float CameraYaw
        {
            get { return Camera.Yaw; }
            set { Camera.Yaw = value; Invalidate(); }
        }

        [Category("Vogue3D"), DefaultValue(25f), Description("相机俯仰角（度）。")]
        public float CameraPitch
        {
            get { return Camera.Pitch; }
            set { Camera.Pitch = value; Invalidate(); }
        }

        [Category("Vogue3D"), DefaultValue(10f), Description("相机距离。")]
        public float CameraDistance
        {
            get { return Camera.Distance; }
            set { Camera.Distance = value; Invalidate(); }
        }

        [Browsable(false)]
        public double LastRenderMilliseconds { get { return Renderer.LastRenderMilliseconds; } }

        /// <summary>
        /// 当前渲染目标的宽高比，用于自动取景；未渲染过时为 1.5。
        /// </summary>
        protected float ViewAspect { get { return _viewAspect; } }
        [Browsable(false)]
        public object HoverTag { get { return _hoverTag; } }
        [Browsable(false)]
        public Point HoverPoint { get { return _hoverPoint; } }

        public event EventHandler HoverChanged;

        public void MarkSceneDirty()
        {
            _sceneDirty = true;
            Invalidate();
        }

        protected void RequestAnimation()
        {
            _animationRequested = true;
            UpdateAnimationTimer();
        }

        protected void EndAnimation()
        {
            _animationRequested = false;
            UpdateAnimationTimer();
        }

        public virtual void ResetCamera()
        {
            Camera.Reset();
            Invalidate();
        }

        public Bitmap RenderToBitmap(int width, int height)
        {
            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                RenderFrame(g, width, height);
            }
            return bitmap;
        }

        protected virtual void BuildScene()
        {
        }

        protected virtual void DrawOverlay(Graphics g, int width, int height)
        {
        }

        protected virtual void OnThemeChanged()
        {
        }

        protected virtual void OnAnimationTick(float deltaSeconds)
        {
        }

        protected virtual bool HitTest(Point location, out object tag)
        {
            tag = null;
            return false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            RenderFrame(e.Graphics, ClientSize.Width, ClientSize.Height);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            Invalidate();
        }

        protected void RenderFrame(Graphics g, int width, int height)
        {
            if (width <= 0 || height <= 0)
            {
                return;
            }
            _viewAspect = height > 0 ? width / (float)height : 1.5f;
            if (_sceneDirty)
            {
                BuildScene();
                _sceneDirty = false;
            }
            EnsureFrame(width, height);
            float scale = _adaptiveQuality ? _effectiveScale : _supersample;
            Renderer.Render(Scene, Camera, _theme, width, height, scale, _frame);
            g.DrawImageUnscaled(_frame, 0, 0);
            DrawOverlay(g, width, height);
            DrawVignette(g, width, height);
            if (_showFps)
            {
                DrawFps(g, height);
            }
            if (_adaptiveQuality)
            {
                AdaptQuality();
            }
        }

        private void DrawVignette(Graphics g, int width, int height)
        {
            if (width < 16 || height < 16)
            {
                return;
            }
            int edge = Math.Max(8, Math.Min(width, height) / 14);
            Color dark = Color.FromArgb(45, 0, 0, 0);
            Color clear = Color.FromArgb(0, 0, 0, 0);
            using (LinearGradientBrush top = new LinearGradientBrush(
                new Rectangle(0, 0, width, edge), dark, clear, 90f))
            using (LinearGradientBrush bottom = new LinearGradientBrush(
                new Rectangle(0, height - edge, width, edge), clear, dark, 90f))
            using (LinearGradientBrush left = new LinearGradientBrush(
                new Rectangle(0, 0, edge, height), dark, clear, 0f))
            using (LinearGradientBrush right = new LinearGradientBrush(
                new Rectangle(width - edge, 0, edge, height), clear, dark, 0f))
            {
                g.FillRectangle(top, 0, 0, width, edge);
                g.FillRectangle(bottom, 0, height - edge, width, edge);
                g.FillRectangle(left, 0, 0, edge, height);
                g.FillRectangle(right, width - edge, 0, edge, height);
            }
        }

        private void EnsureFrame(int width, int height)
        {
            if (_frame != null && _frame.Width == width && _frame.Height == height)
            {
                return;
            }
            if (_frame != null)
            {
                _frame.Dispose();
            }
            _frame = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        }

        private void AdaptQuality()
        {
            double ms = Renderer.LastRenderMilliseconds;
            if (ms > 33.0)
            {
                _slowFrames++;
                _fastFrames = 0;
            }
            else if (ms < 16.0)
            {
                _fastFrames++;
                _slowFrames = 0;
            }
            else
            {
                _slowFrames = 0;
                _fastFrames = 0;
            }

            if (_slowFrames >= 3 && _effectiveScale > 1.0f)
            {
                _effectiveScale = Math.Max(1f, _effectiveScale - 0.25f);
                _slowFrames = 0;
            }
            else if (_fastFrames >= 20 && _effectiveScale < _supersample)
            {
                _effectiveScale = Math.Min(_supersample, _effectiveScale + 0.25f);
                _fastFrames = 0;
            }
        }

        private void DrawFps(Graphics g, int height)
        {
            if (_fpsFont == null)
            {
                _fpsFont = new Font("Consolas", 8.5f);
                _fpsBrush = new SolidBrush(Color.FromArgb(190, _theme.Text));
            }
            double ms = Renderer.LastRenderMilliseconds;
            string text = "render " + ms.ToString("0.0") + " ms  " + Renderer.Width + "x" + Renderer.Height;
            g.DrawString(text, _fpsFont, _fpsBrush, 8f, height - 20f);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            _dragging = true;
            _lastMouse = e.Location;
            _panMode = e.Button == MouseButtons.Middle ||
                       (e.Button == MouseButtons.Left && (ModifierKeys & Keys.Shift) == Keys.Shift);
            Capture = true;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _dragging = false;
            Capture = false;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging)
            {
                int dx = e.X - _lastMouse.X;
                int dy = e.Y - _lastMouse.Y;
                _lastMouse = e.Location;
                if (dx == 0 && dy == 0)
                {
                    return;
                }
                if (_panMode)
                {
                    Camera.Pan(dx, dy);
                }
                else
                {
                    Camera.Orbit(-dx * 0.45f, dy * 0.45f);
                }
                Invalidate();
                return;
            }

            if (HitTest(e.Location, out object tag))
            {
                _hoverPoint = e.Location;
                if (!Equals(tag, _hoverTag))
                {
                    _hoverTag = tag;
                    OnHoverChanged();
                    Invalidate();
                }
            }
            else if (_hoverTag != null)
            {
                _hoverTag = null;
                OnHoverChanged();
                Invalidate();
            }
        }

        protected void SetHoverState(object tag, Point point)
        {
            _hoverPoint = point;
            if (!Equals(tag, _hoverTag))
            {
                _hoverTag = tag;
                OnHoverChanged();
            }
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hoverTag != null)
            {
                _hoverTag = null;
                OnHoverChanged();
                Invalidate();
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            Camera.Zoom(e.Delta > 0 ? 0.9f : 1.1f);
            Invalidate();
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            base.OnDoubleClick(e);
            ResetCamera();
        }

        private void OnHoverChanged()
        {
            EventHandler handler = HoverChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }

        private void UpdateAnimationTimer()
        {
            if (_autoRotate || _animationRequested)
            {
                if (!_animationTimer.Enabled)
                {
                    _clock.Restart();
                    _animationTimer.Start();
                }
            }
            else
            {
                _animationTimer.Stop();
            }
        }

        private void OnAnimationTimerTick(object sender, EventArgs e)
        {
            float dt = (float)_clock.Elapsed.TotalSeconds;
            _clock.Restart();
            if (dt > 0.1f)
            {
                dt = 0.1f;
            }
            if (_autoRotate)
            {
                Camera.Orbit(_rotationSpeed * dt, 0f);
                Invalidate();
            }
            OnAnimationTick(dt);
            if (!_autoRotate && !_animationRequested)
            {
                _animationTimer.Stop();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animationTimer.Stop();
                _animationTimer.Dispose();
                if (_frame != null)
                {
                    _frame.Dispose();
                }
                if (_fpsFont != null)
                {
                    _fpsFont.Dispose();
                }
                if (_fpsBrush != null)
                {
                    _fpsBrush.Dispose();
                }
                Renderer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
