#nullable enable

using System;

namespace KnittedPicture.Game
{
    public enum MenuGlyph
    {
        Home, Album, Yarn, Gift, Chest, Missions, Pattern, Settings,
    }

    public static partial class IconRaster
    {
        /// <summary>Одноцветные знаки меню. Скруглённый штрих сохраняет силуэт в размере 22–24 точек.</summary>
        public static Raster Menu(MenuGlyph glyph)
        {
            const float halfStroke = 0.9f;
            return Raster.Render(24, 24, 4, (x, y) =>
            {
                var distance = float.MaxValue;
                void Add(float d) => distance = MathF.Min(distance, d);
                void Line(float ax, float ay, float bx, float by) =>
                    Add(Draw.Segment(x, y, ax, ay, bx, by) - halfStroke);
                void Box(float cx, float cy, float hw, float hh, float radius) =>
                    Add(MathF.Abs(Draw.RoundBox(x, y, cx, cy, hw, hh, radius)) - halfStroke);
                void Ring(float cx, float cy, float width, float height, float angle = 0f) =>
                    Add(MathF.Abs(Draw.Ellipse(x, y, cx, cy, width, height, angle)) - halfStroke);

                switch (glyph)
                {
                    case MenuGlyph.Home:
                        Line(3, 12, 12, 20);
                        Line(12, 20, 21, 12);
                        Line(5.5f, 13.5f, 5.5f, 4.5f);
                        Line(5.5f, 4.5f, 18.5f, 4.5f);
                        Line(18.5f, 4.5f, 18.5f, 13.5f);
                        Line(10, 4.5f, 10, 9.5f);
                        Line(10, 9.5f, 14, 9.5f);
                        Line(14, 9.5f, 14, 4.5f);
                        break;
                    case MenuGlyph.Album:
                        Box(12, 12, 7.4f, 8.2f, 1.6f);
                        Line(8, 4, 8, 20);
                        Ring(13.5f, 12.5f, 2.7f, 3.4f);
                        break;
                    case MenuGlyph.Yarn:
                        Ring(11.8f, 12, 7.1f, 6.5f);
                        Line(7, 16.8f, 15.3f, 6.7f);
                        Line(9.8f, 18.2f, 18.1f, 8.7f);
                        Line(5.5f, 13, 10.4f, 7.1f);
                        Line(14.5f, 6, 19, 4);
                        Line(19, 4, 21, 5.5f);
                        break;
                    case MenuGlyph.Gift:
                        Box(12, 8.5f, 7.3f, 4.5f, 1);
                        Box(12, 14.2f, 8.3f, 2.1f, 1);
                        Line(12, 4.3f, 12, 16.5f);
                        Line(12, 16.5f, 8, 17.3f);
                        Line(8, 17.3f, 7.7f, 19.8f);
                        Line(7.7f, 19.8f, 10, 20.1f);
                        Line(10, 20.1f, 12, 16.5f);
                        Line(12, 16.5f, 16, 17.3f);
                        Line(16, 17.3f, 16.3f, 19.8f);
                        Line(16.3f, 19.8f, 14, 20.1f);
                        Line(14, 20.1f, 12, 16.5f);
                        break;
                    case MenuGlyph.Chest:
                        Line(3.7f, 6, 3.7f, 14);
                        Line(3.7f, 6, 5.7f, 4.3f);
                        Line(5.7f, 4.3f, 18.3f, 4.3f);
                        Line(18.3f, 4.3f, 20.3f, 6);
                        Line(20.3f, 6, 20.3f, 14);
                        Line(3.7f, 14, 7.3f, 18.2f);
                        Line(7.3f, 18.2f, 16.7f, 18.2f);
                        Line(16.7f, 18.2f, 20.3f, 14);
                        Line(3.7f, 12, 10, 12);
                        Line(14, 12, 20.3f, 12);
                        Box(12, 11.5f, 2, 2, 0.7f);
                        break;
                    case MenuGlyph.Missions:
                        Box(12, 10.8f, 6.6f, 7.4f, 1.7f);
                        Box(12, 18.7f, 2.6f, 1.4f, 0.8f);
                        Line(8.7f, 11.7f, 11, 9.4f);
                        Line(11, 9.4f, 15.5f, 14);
                        Line(9, 6.6f, 15, 6.6f);
                        break;
                    case MenuGlyph.Pattern:
                        Ring(12, 10.6f, 7.2f, 7.2f);
                        Line(12, 18, 12, 21);
                        Line(10, 21, 14, 21);
                        Line(8.3f, 13.5f, 10.1f, 10.1f);
                        Line(10.1f, 10.1f, 12, 13.5f);
                        Line(12, 13.5f, 13.9f, 10.1f);
                        Line(13.9f, 10.1f, 15.7f, 13.5f);
                        break;
                    case MenuGlyph.Settings:
                        Ring(12, 12, 6.2f, 6.2f);
                        Ring(12, 12, 2.5f, 2.5f);
                        Line(12, 18, 12, 21);
                        Line(12, 3, 12, 6);
                        Line(3, 12, 6, 12);
                        Line(18, 12, 21, 12);
                        Line(5.7f, 5.7f, 7.7f, 7.7f);
                        Line(16.3f, 16.3f, 18.3f, 18.3f);
                        Line(5.7f, 18.3f, 7.7f, 16.3f);
                        Line(16.3f, 7.7f, 18.3f, 5.7f);
                        break;
                }

                return Rgba.White.WithAlpha(Draw.Cover(distance));
            });
        }
    }
}
