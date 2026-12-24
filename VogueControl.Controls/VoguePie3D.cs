using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.ComponentModel;

namespace VogueControl
{
    public sealed class VogueSlice
    {
        public string Label { get; set; }
        public float Value { get; set; }
        public Color Color { get; set; } = Color.Empty;
        public bool Exploded { get; set; }
    }

    public sealed partial class VoguePie3D : Vogue3DControl
    {
        public const float Radius = 1f;
        public const float ExplodeDistance = 0.12f;
        public const float HoverDistance = 0.08f;
        public const float HoverScale = 0.04f;

        private readonly List<VogueSlice> _slices = new List<VogueSlice>();
        private float[] _sliceStart = new float[0];
        private float[] _sliceSweep = new float[0];
        private float[] _slicePercent = new float[0];
        private float[] _grow = new float[0];
        private int _hoverIndex = -1;
        private float _totalValue;
        private bool _autoFramePending = true;
        private bool _donutMode;
        private float _innerRadiusRatio = 0.45f;
        private float _thickness = 0.18f;
        private bool _showLabels = true;
        private bool _hoverGrow = true;
        private float _startAngle = -90f;

        public VoguePie3D()
        {
            HoverChanged += OnPieHoverChanged;
        }

        [Browsable(false)]
        public IList<VogueSlice> Slices
        {
            get { return _slices; }
        }

        [Category("VoguePie3D"), DefaultValue(false), Description("环形模式。")]
        public bool DonutMode
        {
            get { return _donutMode; }
            set
            {
                if (_donutMode == value)
                {
                    return;
                }
                _donutMode = value;
                MarkSceneDirty();
            }
        }

        [Category("VoguePie3D"), DefaultValue(0.45f), Description("环形内径比例。")]
        public float InnerRadiusRatio
        {
            get { return _innerRadiusRatio; }
            set
            {
                _innerRadiusRatio = value < 0.2f ? 0.2f : (value > 0.8f ? 0.8f : value);
                MarkSceneDirty();
            }
        }

        [Category("VoguePie3D"), DefaultValue(0.18f), Description("切片厚度。")]
        public float Thickness
        {
            get { return _thickness; }
            set
            {
                _thickness = value < 0.01f ? 0.01f : value;
                _autoFramePending = true;
                MarkSceneDirty();
            }
        }

        [Category("VoguePie3D"), DefaultValue(true), Description("显示切片标签。")]
        public bool ShowLabels
        {
            get { return _showLabels; }
            set
            {
                _showLabels = value;
                Invalidate();
            }
        }

        [Category("VoguePie3D"), DefaultValue(true), Description("悬停外扩与轻微放大。")]
        public bool HoverGrow
        {
            get { return _hoverGrow; }
            set
            {
                _hoverGrow = value;
                MarkSceneDirty();
            }
        }

        [Category("VoguePie3D"), DefaultValue(0f), Description("起始角（度）。")]
        public float StartAngle
        {
            get { return _startAngle; }
            set
            {
                _startAngle = value;
                ComputeSlices();
                MarkSceneDirty();
            }
        }

        internal float TotalValue
        {
            get { return _totalValue; }
        }

        public void RefreshData()
        {
            _grow = new float[_slices.Count];
            _hoverIndex = -1;
            _autoFramePending = true;
            ComputeSlices();
            MarkSceneDirty();
        }

        public override void ResetCamera()
        {
            Camera.Reset();
            _autoFramePending = true;
            MarkSceneDirty();
        }

        internal float GetSliceStartAngle(int index)
        {
            return index >= 0 && index < _sliceStart.Length ? _sliceStart[index] : 0f;
        }

        internal void SetHoverStateForSample(int index, Point point)
        {
            EnsureSlices();
            if (index < 0 || index >= _slices.Count)
            {
                return;
            }
            EnsureGrowArray(_slices.Count);
            for (int i = 0; i < _grow.Length; i++)
            {
                _grow[i] = i == index ? 1f : 0f;
            }
            _hoverIndex = index;
            SetHoverState(index, point);
            MarkSceneDirty();
        }

        internal float GetSliceSweep(int index)
        {
            return index >= 0 && index < _sliceSweep.Length ? _sliceSweep[index] : 0f;
        }

        internal float GetSlicePercent(int index)
        {
            return index >= 0 && index < _slicePercent.Length ? _slicePercent[index] : 0f;
        }

        internal void EnsureGrowArray(int count)
        {
            if (_grow.Length == count)
            {
                return;
            }
            float[] old = _grow;
            _grow = new float[count];
            int copy = Math.Min(old.Length, count);
            for (int i = 0; i < copy; i++)
            {
                _grow[i] = old[i];
            }
        }

        internal void ComputeSlices()
        {
            int count = _slices.Count;
            if (_sliceStart.Length != count)
            {
                _sliceStart = new float[count];
                _sliceSweep = new float[count];
                _slicePercent = new float[count];
            }

            float total = 0f;
            for (int i = 0; i < count; i++)
            {
                float value = _slices[i].Value;
                if (VogueMesh.IsFinite(value) && value > 0f)
                {
                    total += value;
                }
            }
            _totalValue = total;

            float angle = (float)(_startAngle * Math.PI / 180.0);
            for (int i = 0; i < count; i++)
            {
                _sliceStart[i] = angle;
                float value = _slices[i].Value;
                if (total <= 0f || !VogueMesh.IsFinite(value) || value <= 0f)
                {
                    _sliceSweep[i] = 0f;
                    _slicePercent[i] = 0f;
                    continue;
                }
                float sweep = value / total * (float)(Math.PI * 2.0);
                _sliceSweep[i] = sweep;
                _slicePercent[i] = value / total;
                angle += sweep;
            }
        }

        private void EnsureSlices()
        {
            if (_sliceStart.Length != _slices.Count)
            {
                ComputeSlices();
            }
        }

        internal bool HasData()
        {
            EnsureSlices();
            return _totalValue > 0f;
        }

        internal int FindSliceAtAngle(float radians)
        {
            EnsureSlices();
            float angle = NormalizeAngle(radians);
            for (int i = 0; i < _sliceStart.Length; i++)
            {
                float sweep = _sliceSweep[i];
                if (sweep <= 1e-5f)
                {
                    continue;
                }
                float start = NormalizeAngle(_sliceStart[i]);
                float delta = NormalizeAngle(angle - start);
                if (delta <= sweep)
                {
                    return i;
                }
            }
            return -1;
        }

        internal static float NormalizeAngle(float radians)
        {
            float twoPi = (float)(Math.PI * 2.0);
            radians = radians % twoPi;
            if (radians < 0f)
            {
                radians += twoPi;
            }
            return radians;
        }

        private void OnPieHoverChanged(object sender, EventArgs e)
        {
            int index = HoverTag is int ? (int)HoverTag : -1;
            if (index == _hoverIndex)
            {
                return;
            }
            _hoverIndex = index;
            RequestAnimation();
        }

        protected override void OnAnimationTick(float deltaSeconds)
        {
            EnsureGrowArray(_slices.Count);
            if (_hoverIndex >= _grow.Length)
            {
                _hoverIndex = -1;
            }
            bool changed = false;
            float speed = Math.Min(1f, deltaSeconds / 0.2f);
            for (int i = 0; i < _grow.Length; i++)
            {
                float target = i == _hoverIndex ? 1f : 0f;
                float delta = (target - _grow[i]) * speed;
                if (Math.Abs(delta) > 1e-4f)
                {
                    _grow[i] += delta;
                    changed = true;
                }
                else if (_grow[i] != target)
                {
                    _grow[i] = target;
                    changed = true;
                }
            }
            if (changed)
            {
                MarkSceneDirty();
            }
            else
            {
                EndAnimation();
            }
        }
    }
}
