using System;
using System.Drawing;

namespace VogueControl
{
    /// <summary>
    /// 连续色带：按 0–1 归一化位置在若干停靠色之间线性插值，用于热图与色条。
    /// </summary>
    public sealed class VogueColorMap
    {
        private readonly Color[] _stops;

        public string Name { get; private set; }

        /// <summary>色带停靠色，至少 2 个。</summary>
        public Color[] Stops { get { return (Color[])_stops.Clone(); } }

        public VogueColorMap(string name, params Color[] stops)
        {
            if (stops == null || stops.Length < 2)
            {
                throw new ArgumentException("VogueColorMap 至少需要 2 个停靠色。", "stops");
            }
            Name = name ?? string.Empty;
            _stops = (Color[])stops.Clone();
            for (int i = 0; i < _stops.Length; i++)
            {
                _stops[i] = Color.FromArgb(255, _stops[i]);
            }
        }

        /// <summary>按 0–1 取值，返回不透明颜色；超出范围自动夹紧。</summary>
        public Color Sample(float t)
        {
            if (float.IsNaN(t))
            {
                t = 0f;
            }
            if (t <= 0f)
            {
                return _stops[0];
            }
            if (t >= 1f)
            {
                return _stops[_stops.Length - 1];
            }

            float scaled = t * (_stops.Length - 1);
            int index = (int)scaled;
            if (index >= _stops.Length - 1)
            {
                index = _stops.Length - 2;
            }
            float local = scaled - index;
            Color a = _stops[index];
            Color b = _stops[index + 1];
            return Color.FromArgb(
                255,
                (int)(a.R + (b.R - a.R) * local),
                (int)(a.G + (b.G - a.G) * local),
                (int)(a.B + (b.B - a.B) * local));
        }

        public int SampleArgb(float t)
        {
            return Sample(t).ToArgb();
        }

        /// <summary>黑金主色带：与 VogueTheme 的深底 + 金色强调一致。</summary>
        public static VogueColorMap BlackGold()
        {
            return new VogueColorMap("BlackGold",
                Color.FromArgb(20, 17, 28),
                Color.FromArgb(34, 26, 66),
                Color.FromArgb(94, 32, 74),
                Color.FromArgb(178, 72, 46),
                Color.FromArgb(226, 160, 52),
                Color.FromArgb(250, 238, 196));
        }

        public static VogueColorMap Viridis()
        {
            return new VogueColorMap("Viridis",
                Color.FromArgb(68, 1, 84),
                Color.FromArgb(59, 82, 139),
                Color.FromArgb(33, 145, 140),
                Color.FromArgb(94, 201, 98),
                Color.FromArgb(253, 231, 37));
        }

        public static VogueColorMap Inferno()
        {
            return new VogueColorMap("Inferno",
                Color.FromArgb(0, 0, 4),
                Color.FromArgb(87, 16, 110),
                Color.FromArgb(188, 55, 84),
                Color.FromArgb(249, 142, 9),
                Color.FromArgb(252, 255, 164));
        }

        public static VogueColorMap Ice()
        {
            return new VogueColorMap("Ice",
                Color.FromArgb(6, 10, 20),
                Color.FromArgb(20, 60, 110),
                Color.FromArgb(40, 140, 190),
                Color.FromArgb(150, 220, 235),
                Color.FromArgb(245, 253, 255));
        }

        /// <summary>预设色带，供设计器下拉选择。</summary>
        public static VogueColorMap FromPreset(VogueHeatmapPalette palette)
        {
            switch (palette)
            {
                case VogueHeatmapPalette.Viridis:
                    return Viridis();
                case VogueHeatmapPalette.Inferno:
                    return Inferno();
                case VogueHeatmapPalette.Ice:
                    return Ice();
                default:
                    return BlackGold();
            }
        }
    }

    public enum VogueHeatmapPalette
    {
        BlackGold,
        Viridis,
        Inferno,
        Ice
    }
}

