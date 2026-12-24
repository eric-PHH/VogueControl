using System.Drawing;

namespace VogueControl
{
    public sealed class VogueTheme
    {
        public Color BackgroundTop = Color.FromArgb(11, 11, 15);
        public Color BackgroundBottom = Color.FromArgb(20, 16, 24);
        public Color Surface = Color.FromArgb(26, 23, 32);
        public Color Grid = Color.FromArgb(42, 39, 51);
        public Color Axis = Color.FromArgb(58, 53, 69);
        public Color Text = Color.FromArgb(237, 230, 214);
        public Color TextMuted = Color.FromArgb(154, 146, 132);
        public Color Accent = Color.FromArgb(212, 175, 55);
        public Color AccentSoft = Color.FromArgb(240, 213, 140);
        public Color Highlight = Color.FromArgb(247, 231, 180);

        public Color[] SeriesPalette =
        {
            Color.FromArgb(212, 175, 55),
            Color.FromArgb(183, 110, 121),
            Color.FromArgb(140, 98, 57),
            Color.FromArgb(91, 75, 138),
            Color.FromArgb(122, 46, 63),
            Color.FromArgb(200, 198, 192)
        };

        public Color SeriesColor(int index)
        {
            if (SeriesPalette == null || SeriesPalette.Length == 0)
            {
                return Accent;
            }
            int i = index % SeriesPalette.Length;
            if (i < 0) i += SeriesPalette.Length;
            return SeriesPalette[i];
        }
    }
}
