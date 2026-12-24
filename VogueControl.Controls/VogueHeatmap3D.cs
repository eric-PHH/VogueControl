using System;
using System.ComponentModel;
using System.Drawing;

namespace VogueControl
{
    /// <summary>热图单元格命中信息。</summary>
    public struct VogueHeatmapHit
    {
        public int Column;
        public int Row;
        public float X;
        public float Y;
        public float Value;
    }

    /// <summary>
    /// 平铺在水平面上的 3D 热图：频带 × 时间 → 颜色，适合频谱图 / 时频瀑布 / 相关性矩阵。
    /// </summary>
    public sealed partial class VogueHeatmap3D : Vogue3DControl
    {
        private float[,] _values;
        private float _xMin;
        private float _xMax = 1f;
        private float _yMin;
        private float _yMax = 1f;
        private float? _valueMin;
        private float? _valueMax;
        private float _effectiveValueMin;
        private float _effectiveValueMax;
        private VogueColorMap _colorMap = VogueColorMap.BlackGold();
        private VogueHeatmapPalette _palette = VogueHeatmapPalette.BlackGold;
        private string _xAxisTitle = "Time";
        private string _yAxisTitle = "Frequency";
        private string _colorbarTitle = string.Empty;
        private bool _showGrid = true;
        private bool _showColorbar = true;
        private bool _showTooltip = true;
        private int _gridPlaneCount = 5;
        private int _maxCells = 96;
        private bool _autoFramePending = true;
        private VogueMesh _mesh;

        public VogueHeatmap3D()
        {
            Camera.Pitch = 58f;
        }

        /// <summary>二维数值矩阵，行沿 Y 轴（频率），列沿 X 轴（时间）。</summary>
        [Browsable(false)]
        public float[,] Values
        {
            get { return _values; }
            set
            {
                _values = value;
                DataChanged();
            }
        }

        [Category("VogueHeatmap3D"), DefaultValue(0f), Description("X 轴数据起点。")]
        public float XMin
        {
            get { return _xMin; }
            set { _xMin = value; DataChanged(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(1f), Description("X 轴数据终点。")]
        public float XMax
        {
            get { return _xMax; }
            set { _xMax = value; DataChanged(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(0f), Description("Y 轴数据起点。")]
        public float YMin
        {
            get { return _yMin; }
            set { _yMin = value; DataChanged(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(1f), Description("Y 轴数据终点。")]
        public float YMax
        {
            get { return _yMax; }
            set { _yMax = value; DataChanged(); }
        }

        [Category("VogueHeatmap3D"), Description("色标下限；留空自动取数据最小值。")]
        public float? ValueMin
        {
            get { return _valueMin; }
            set { _valueMin = value; DataChanged(); }
        }

        [Category("VogueHeatmap3D"), Description("色标上限；留空自动取数据最大值。")]
        public float? ValueMax
        {
            get { return _valueMax; }
            set { _valueMax = value; DataChanged(); }
        }

        [Browsable(false)]
        public float EffectiveValueMin { get { return _effectiveValueMin; } }

        [Browsable(false)]
        public float EffectiveValueMax { get { return _effectiveValueMax; } }

        [Category("VogueHeatmap3D"), Description("色带预设；自定义色带请直接赋值 ColorMap。")]
        public VogueHeatmapPalette Palette
        {
            get { return _palette; }
            set
            {
                _palette = value;
                _colorMap = VogueColorMap.FromPreset(value);
                MarkSceneDirty();
            }
        }

        [Browsable(false)]
        public VogueColorMap ColorMap
        {
            get { return _colorMap; }
            set
            {
                _colorMap = value ?? VogueColorMap.BlackGold();
                MarkSceneDirty();
            }
        }

        [Category("VogueHeatmap3D"), DefaultValue("Time"), Description("X 轴标题。")]
        public string XAxisTitle
        {
            get { return _xAxisTitle; }
            set { _xAxisTitle = value ?? string.Empty; MarkSceneDirty(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue("Frequency"), Description("Y 轴标题。")]
        public string YAxisTitle
        {
            get { return _yAxisTitle; }
            set { _yAxisTitle = value ?? string.Empty; MarkSceneDirty(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(""), Description("色条标题，例如 dB。")]
        public string ColorbarTitle
        {
            get { return _colorbarTitle; }
            set { _colorbarTitle = value ?? string.Empty; MarkSceneDirty(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(true), Description("在热图上方叠加网格线。")]
        public bool ShowGrid
        {
            get { return _showGrid; }
            set { _showGrid = value; MarkSceneDirty(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(true), Description("显示右侧色条。")]
        public bool ShowColorbar
        {
            get { return _showColorbar; }
            set { _showColorbar = value; MarkSceneDirty(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(true), Description("悬停时显示单元格数据。")]
        public bool ShowTooltip
        {
            get { return _showTooltip; }
            set { _showTooltip = value; MarkSceneDirty(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(5), Description("每轴网格分段数。")]
        public int GridPlaneCount
        {
            get { return _gridPlaneCount; }
            set { _gridPlaneCount = value < 1 ? 1 : (value > 12 ? 12 : value); MarkSceneDirty(); }
        }

        [Category("VogueHeatmap3D"), DefaultValue(96), Description("单边最大绘制单元格数，超过自动抽稀以保证帧率。")]
        public int MaxCells
        {
            get { return _maxCells; }
            set
            {
                _maxCells = value < 8 ? 8 : (value > 256 ? 256 : value);
                DataChanged();
            }
        }

        /// <summary>一次性设置数据与坐标范围。</summary>
        public void SetData(float[,] values, float xMin, float xMax, float yMin, float yMax)
        {
            _values = values;
            _xMin = xMin;
            _xMax = xMax;
            _yMin = yMin;
            _yMax = yMax;
            DataChanged();
        }

        public void RefreshData()
        {
            DataChanged();
        }

        public override void ResetCamera()
        {
            Camera.Yaw = VogueCamera.DefaultYaw;
            Camera.Pitch = 58f;
            _autoFramePending = true;
            MarkSceneDirty();
        }

        private void DataChanged()
        {
            ComputeValueRange();
            _autoFramePending = true;
            MarkSceneDirty();
        }

        private void ComputeValueRange()
        {
            float min = float.MaxValue;
            float max = float.MinValue;
            if (_values != null)
            {
                int rows = _values.GetLength(0);
                int cols = _values.GetLength(1);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        float v = _values[r, c];
                        if (!VogueMesh.IsFinite(v))
                        {
                            continue;
                        }
                        if (v < min) min = v;
                        if (v > max) max = v;
                    }
                }
            }

            if (min > max)
            {
                min = 0f;
                max = 1f;
            }
            if (Math.Abs(max - min) < 1e-9f)
            {
                max = min + 1f;
            }

            _effectiveValueMin = _valueMin ?? min;
            _effectiveValueMax = _valueMax ?? max;
            if (_effectiveValueMax <= _effectiveValueMin)
            {
                _effectiveValueMax = _effectiveValueMin + 1f;
            }
        }

        private bool HasData()
        {
            return _values != null && _values.GetLength(0) >= 2 && _values.GetLength(1) >= 2;
        }

        private Vec3 DataToWorld(float x, float y)
        {
            return new Vec3(x, 0f, -y);
        }

        private void FrameData()
        {
            float cx = (_xMin + _xMax) * 0.5f;
            float cy = (_yMin + _yMax) * 0.5f;
            float hx = Math.Abs(_xMax - _xMin) * 0.5f;
            float hy = Math.Abs(_yMax - _yMin) * 0.5f;

            Vec3 center = DataToWorld(cx, cy);
            Vec3 right = Camera.Right;
            Vec3 up = Camera.Up;

            float extentRight = 0f;
            float extentUp = 0f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i & 1) == 0 ? -hx : hx;
                float sy = (i & 2) == 0 ? -hy : hy;
                Vec3 offset = new Vec3(sx, 0f, -sy);
                extentRight = Math.Max(extentRight, Math.Abs(Vec3.Dot(offset, right)));
                extentUp = Math.Max(extentUp, Math.Abs(Vec3.Dot(offset, up)));
            }

            float aspect = Math.Max(0.2f, ViewAspect);
            float tanHalf = (float)Math.Tan(Camera.Fov * Math.PI / 360.0);
            float fit = Math.Max(Math.Max(extentUp / tanHalf, extentRight / (tanHalf * aspect)), 0.001f);

            Camera.Target = center;
            Camera.Distance = fit / 0.78f * 1.06f;
        }

        protected override bool HitTest(Point location, out object tag)
        {
            tag = null;
            if (!HasData())
            {
                return false;
            }

            Vec3 origin;
            Vec3 direction;
            Camera.GetWorldRay(location.X, location.Y, Width, Height, out origin, out direction);
            if (Math.Abs(direction.Y) < 1e-5f)
            {
                return false;
            }

            float t = -origin.Y / direction.Y;
            if (t <= 0f)
            {
                return false;
            }

            Vec3 hit = origin + direction * t;
            float dataX = hit.X;
            float dataY = -hit.Z;
            int rows = _values.GetLength(0);
            int cols = _values.GetLength(1);
            float spanX = _xMax - _xMin;
            float spanY = _yMax - _yMin;
            if (Math.Abs(spanX) < 1e-9f || Math.Abs(spanY) < 1e-9f)
            {
                return false;
            }
            if (dataX < _xMin || dataX > _xMax || dataY < _yMin || dataY > _yMax)
            {
                return false;
            }

            int col = (int)((dataX - _xMin) / spanX * (cols - 1) + 0.5f);
            int row = (int)((dataY - _yMin) / spanY * (rows - 1) + 0.5f);
            if (col < 0) col = 0;
            if (col > cols - 1) col = cols - 1;
            if (row < 0) row = 0;
            if (row > rows - 1) row = rows - 1;

            tag = new VogueHeatmapHit
            {
                Column = col,
                Row = row,
                X = dataX,
                Y = dataY,
                Value = _values[row, col]
            };
            return true;
        }

        internal VogueHeatmapHit? HitTestForSample(Point location)
        {
            object tag;
            if (HitTest(location, out tag) && tag is VogueHeatmapHit)
            {
                return (VogueHeatmapHit)tag;
            }
            return null;
        }

        internal int MeshTriangleCountForSample { get { return _mesh == null ? 0 : _mesh.TriangleCount; } }

        internal void BuildSceneForSample()
        {
            BuildScene();
        }

        internal void SetHoverStateForSample(Point location)
        {
            VogueHeatmapHit? hit = HitTestForSample(location);
            if (hit.HasValue)
            {
                SetHoverState(hit.Value, location);
            }
            else
            {
                SetHoverState(null, location);
            }
            MarkSceneDirty();
        }
    }
}

