using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;

namespace VogueControl
{
    public enum VogueChart3DMode
    {
        Line,
        Surface,
        Bar,
        Scatter
    }

    public struct VoguePoint3D
    {
        public float X;
        public float Y;
        public float Z;
        public string Label;

        public VoguePoint3D(float x, float y, float z, string label = null)
        {
            X = x;
            Y = y;
            Z = z;
            Label = label;
        }

        public bool IsFinite
        {
            get
            {
                return VogueMesh.IsFinite(X) && VogueMesh.IsFinite(Y) && VogueMesh.IsFinite(Z);
            }
        }
    }

    public sealed class VogueSeries3D
    {
        public string Name { get; set; }
        public Color Color { get; set; } = Color.Empty;
        public IList<VoguePoint3D> Points { get; } = new List<VoguePoint3D>();
    }

    public sealed class VogueSurfaceData
    {
        public float[,] Heights { get; set; }
        public float XMin { get; set; } = 0f;
        public float XMax { get; set; } = 1f;
        public float YMin { get; set; } = 0f;
        public float YMax { get; set; } = 1f;
        public Color LowColor { get; set; } = Color.Empty;
        public Color HighColor { get; set; } = Color.Empty;
    }

    internal sealed class VogueChartHit
    {
        [Browsable(false)]
        public VogueSeries3D Series;
        public VoguePoint3D Point;
    }

    public sealed partial class VogueChart3D : Vogue3DControl
    {
        private readonly List<VogueSeries3D> _series = new List<VogueSeries3D>();
        private VogueChart3DMode _mode = VogueChart3DMode.Surface;
        private VogueSurfaceData _surface;
        private bool _showGrid = true;
        private bool _showLegend = true;
        private bool _showTooltip = true;
        private bool _showSurfaceWireframe;
        private int _gridPlaneCount = 5;
        private float _barWidth = 0.6f;
        private float _scatterSize = 6f;
        private float _lineWidth = 3f;
        private bool _autoFramePending = true;
        private float _xMin;
        private float _xMax;
        private float _yMin;
        private float _yMax;
        private float _zMin;
        private float _zMax;
        private float _groundZ;

        public IList<VogueSeries3D> Series
        {
            get { return _series; }
        }

        [Category("VogueChart3D"), DefaultValue(VogueChart3DMode.Surface), Description("图表模式。")]
        public VogueChart3DMode Mode
        {
            get { return _mode; }
            set
            {
                if (_mode == value)
                {
                    return;
                }
                _mode = value;
                DataChanged();
            }
        }

        [Browsable(false)]
        public VogueSurfaceData Surface
        {
            get { return _surface; }
            set
            {
                _surface = value;
                DataChanged();
            }
        }

        [Category("VogueChart3D"), DefaultValue("X"), Description("X 轴标题。")]
        public string XAxisTitle { get; set; } = "X";
        [Category("VogueChart3D"), DefaultValue("Y"), Description("Y 轴标题。")]
        public string YAxisTitle { get; set; } = "Y";
        [Category("VogueChart3D"), DefaultValue("Z"), Description("Z 轴标题。")]
        public string ZAxisTitle { get; set; } = "Z";

        [Category("VogueChart3D"), DefaultValue(true), Description("显示轴与网格。")]
        public bool ShowGrid
        {
            get { return _showGrid; }
            set { _showGrid = value; MarkSceneDirty(); }
        }

        [Category("VogueChart3D"), DefaultValue(true), Description("显示图例。")]
        public bool ShowLegend
        {
            get { return _showLegend; }
            set { _showLegend = value; Invalidate(); }
        }

        [Category("VogueChart3D"), DefaultValue(true), Description("悬停时显示数据提示。")]
        public bool ShowTooltip
        {
            get { return _showTooltip; }
            set { _showTooltip = value; Invalidate(); }
        }

        [Category("VogueChart3D"), DefaultValue(false), Description("曲面叠加投影网格线。")]
        public bool ShowSurfaceWireframe
        {
            get { return _showSurfaceWireframe; }
            set { _showSurfaceWireframe = value; Invalidate(); }
        }

        [Category("VogueChart3D"), DefaultValue(5), Description("每轴网格分段数。")]
        public int GridPlaneCount
        {
            get { return _gridPlaneCount; }
            set
            {
                _gridPlaneCount = value < 1 ? 1 : (value > 12 ? 12 : value);
                MarkSceneDirty();
            }
        }

        [Category("VogueChart3D"), DefaultValue(0.6f), Description("柱体宽度（数据单位）。")]
        public float BarWidth
        {
            get { return _barWidth; }
            set
            {
                _barWidth = Math.Max(0.05f, value);
                MarkSceneDirty();
            }
        }

        [Category("VogueChart3D"), DefaultValue(6f), Description("散点直径（像素）。")]
        public float ScatterSize
        {
            get { return _scatterSize; }
            set
            {
                _scatterSize = Math.Max(1f, value);
                MarkSceneDirty();
            }
        }

        [Category("VogueChart3D"), DefaultValue(3f), Description("折线宽度（像素）。")]
        public float LineWidth
        {
            get { return _lineWidth; }
            set
            {
                _lineWidth = Math.Max(1f, value);
                MarkSceneDirty();
            }
        }

        public void RefreshData()
        {
            DataChanged();
        }

        public override void ResetCamera()
        {
            Camera.Reset();
            _autoFramePending = true;
            MarkSceneDirty();
        }

        private void DataChanged()
        {
            _autoFramePending = true;
            MarkSceneDirty();
        }

        protected override bool HitTest(Point location, out object tag)
        {
            tag = null;
            float dpiScale = DeviceDpi / 96f;
            if (dpiScale < 1f) dpiScale = 1f;
            float hitRadius = 10f * dpiScale;
            float best = hitRadius * hitRadius;
            VogueChartHit bestHit = null;
            int width = ClientSize.Width;
            int height = ClientSize.Height;
            for (int s = 0; s < _series.Count; s++)
            {
                VogueSeries3D series = _series[s];
                for (int i = 0; i < series.Points.Count; i++)
                {
                    VoguePoint3D point = series.Points[i];
                    if (!point.IsFinite)
                    {
                        continue;
                    }
                    if (!Camera.WorldToScreen(DataToWorld(point.X, point.Y, point.Z), width, height, out float sx, out float sy, out float depth))
                    {
                        continue;
                    }
                    float dx = sx - location.X;
                    float dy = sy - location.Y;
                    float d2 = dx * dx + dy * dy;
                    if (d2 < best)
                    {
                        best = d2;
                        bestHit = new VogueChartHit { Series = series, Point = point };
                    }
                }
            }

            if (bestHit == null)
            {
                return false;
            }
            tag = bestHit;
            return true;
        }

        internal bool HasData()
        {
            if (_mode == VogueChart3DMode.Surface)
            {
                if (_surface == null || _surface.Heights == null)
                {
                    return false;
                }
                float[,] heights = _surface.Heights;
                if (heights.GetLength(0) < 2 || heights.GetLength(1) < 2)
                {
                    return false;
                }
                for (int r = 0; r < heights.GetLength(0); r++)
                {
                    for (int c = 0; c < heights.GetLength(1); c++)
                    {
                        if (VogueMesh.IsFinite(heights[r, c]))
                        {
                            return true;
                        }
                    }
                }
                return false;
            }

            for (int s = 0; s < _series.Count; s++)
            {
                for (int i = 0; i < _series[s].Points.Count; i++)
                {
                    if (_series[s].Points[i].IsFinite)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        internal void ComputeRanges(
            out float xMin, out float xMax,
            out float yMin, out float yMax,
            out float zMin, out float zMax)
        {
            bool hasData = false;
            xMin = float.MaxValue;
            xMax = float.MinValue;
            yMin = float.MaxValue;
            yMax = float.MinValue;
            zMin = float.MaxValue;
            zMax = float.MinValue;

            if (_mode == VogueChart3DMode.Surface && _surface != null &&
                _surface.Heights != null && _surface.Heights.Length > 0)
            {
                xMin = _surface.XMin;
                xMax = _surface.XMax;
                yMin = _surface.YMin;
                yMax = _surface.YMax;
                hasData = true;

                float hMin = float.MaxValue;
                float hMax = float.MinValue;
                bool hasHeight = false;
                float[,] heights = _surface.Heights;
                for (int r = 0; r < heights.GetLength(0); r++)
                {
                    for (int c = 0; c < heights.GetLength(1); c++)
                    {
                        float v = heights[r, c];
                        if (!VogueMesh.IsFinite(v))
                        {
                            continue;
                        }
                        hasHeight = true;
                        if (v < hMin) hMin = v;
                        if (v > hMax) hMax = v;
                    }
                }
                zMin = hasHeight ? hMin : 0f;
                zMax = hasHeight ? hMax : 1f;
            }
            else
            {
                for (int s = 0; s < _series.Count; s++)
                {
                    VogueSeries3D series = _series[s];
                    for (int i = 0; i < series.Points.Count; i++)
                    {
                        VoguePoint3D p = series.Points[i];
                        if (!p.IsFinite)
                        {
                            continue;
                        }
                        hasData = true;
                        if (p.X < xMin) xMin = p.X;
                        if (p.X > xMax) xMax = p.X;
                        if (p.Y < yMin) yMin = p.Y;
                        if (p.Y > yMax) yMax = p.Y;
                        if (p.Z < zMin) zMin = p.Z;
                        if (p.Z > zMax) zMax = p.Z;
                    }
                }
            }

            if (!hasData)
            {
                xMin = -1f; xMax = 1f;
                yMin = -1f; yMax = 1f;
                zMin = -1f; zMax = 1f;
                return;
            }

            if (_mode == VogueChart3DMode.Bar)
            {
                zMin = Math.Min(0f, zMin);
                zMax = Math.Max(0f, zMax);
            }

            NormalizeRange(ref xMin, ref xMax);
            NormalizeRange(ref yMin, ref yMax);
            NormalizeRange(ref zMin, ref zMax);
        }

        private static void NormalizeRange(ref float min, ref float max)
        {
            if (!VogueMesh.IsFinite(min) || !VogueMesh.IsFinite(max) || max <= min)
            {
                float center = VogueMesh.IsFinite(min) && VogueMesh.IsFinite(max)
                    ? (min + max) * 0.5f
                    : 0f;
                min = center - 1f;
                max = center + 1f;
                return;
            }
            float padding = (max - min) * 0.06f;
            min -= padding;
            max += padding;
        }

        private void FrameData()
        {
            float cx = (_xMin + _xMax) * 0.5f;
            float cy = (_yMin + _yMax) * 0.5f;
            float cz = (_zMin + _zMax) * 0.5f;
            float hx = (_xMax - _xMin) * 0.5f;
            float hy = (_yMax - _yMin) * 0.5f;
            float hz = (_zMax - _zMin) * 0.5f;

            Vec3 center = DataToWorld(cx, cy, cz);
            Vec3 right = Camera.Right;
            Vec3 up = Camera.Up;

            // 按当前视角把包围盒 8 个角投影到相机右/上轴，取最大半宽/半高。
            float extentRight = 0f;
            float extentUp = 0f;
            for (int i = 0; i < 8; i++)
            {
                float sx = (i & 1) == 0 ? -hx : hx;
                float sy = (i & 2) == 0 ? -hy : hy;
                float sz = (i & 4) == 0 ? -hz : hz;
                Vec3 offset = new Vec3(sx, sz, -sy);
                extentRight = Math.Max(extentRight, Math.Abs(Vec3.Dot(offset, right)));
                extentUp = Math.Max(extentUp, Math.Abs(Vec3.Dot(offset, up)));
            }

            float aspect = Math.Max(0.2f, ViewAspect);
            float tanHalf = (float)Math.Tan(Camera.Fov * Math.PI / 360.0);
            float fitUp = extentUp / tanHalf;
            float fitRight = extentRight / (tanHalf * aspect);
            float fit = Math.Max(Math.Max(fitUp, fitRight), 0.001f);

            // 目标：包围盒占视口约 62%，再留 6% 余量吸收透视放大。
            Camera.Target = center;
            Camera.Distance = fit / 0.62f * 1.06f;
        }

        /// <summary>
        /// 图表数据坐标（X/Y 为平面，Z 为高度）映射到渲染世界坐标（+Y 为高度）。
        /// (x, y, z) -> (x, z, -y)，等价于绕 X 轴旋转 -90°。
        /// </summary>
        internal static Vec3 DataToWorld(float x, float y, float z)
        {
            return new Vec3(x, z, -y);
        }
    }
}
