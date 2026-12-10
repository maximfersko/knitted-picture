#nullable enable

using System;

namespace KnittedPicture.Game
{
    public enum Icon
    {
        Pause,
        Scissors,
        Undo,
        PlusSlot,
        Lock,
        Key,
        Video,
        Home,
        Restart,
        SoundOn,
        SoundOff,
        Album,
        Back,
        Close,
        Moth,
        Knot,
        Link,
        Clock,
        Check,
        Settings,
        Star,
        Hand,
        Snowflake,
        Bolt,
        Gift,
        Chest,
        Trophy,
        Info,
        Vibrate,
        Bell,
        Music,
        Play,
        Yarn,
        Missions,
        Pattern,
        Stitch,
    }

    /// <summary>Собственные знаки мастерской. Сетка 24 точки, штрих 2 точки, координата y направлена вверх.</summary>
    public static partial class IconRaster
    {
        public static Raster Ui(Icon icon) => Raster.Render(24, 24, 4,
            (x, y) => Rgba.White.WithAlpha(Draw.Cover(UiDistance(icon, x, y))));

        /// <summary>Общая геометрия моно-знаков и предметных значков инструментов.</summary>
        public static float UiDistance(Icon icon, float x, float y)
        {
            const float halfStroke = 1f;
            var distance = float.MaxValue;
            void Add(float d) => distance = MathF.Min(distance, d);
            void Line(float ax, float ay, float bx, float by) => Add(Draw.Segment(x, y, ax, ay, bx, by) - halfStroke);
            void Box(float cx, float cy, float hw, float hh, float radius) =>
                Add(MathF.Abs(Draw.RoundBox(x, y, cx, cy, hw, hh, radius)) - halfStroke);
            void Ring(float cx, float cy, float rx, float ry, float angle = 0f) =>
                Add(MathF.Abs(Draw.Ellipse(x, y, cx, cy, rx, ry, angle)) - halfStroke);
            void Arc(float cx, float cy, float radius, float from, float to)
            {
                var angle = MathF.Atan2(y - cy, x - cx);
                var first = from * MathF.PI / 180f;
                var last = to * MathF.PI / 180f;
                while (angle < first) { angle += 2f * MathF.PI; }
                while (angle > first + 2f * MathF.PI) { angle -= 2f * MathF.PI; }
                var circle = MathF.Abs(Draw.Circle(x, y, cx, cy, radius)) - halfStroke;
                var start = Draw.Circle(x, y, cx + radius * MathF.Cos(first), cy + radius * MathF.Sin(first), halfStroke);
                var end = Draw.Circle(x, y, cx + radius * MathF.Cos(last), cy + radius * MathF.Sin(last), halfStroke);
                Add(angle <= last ? circle : MathF.Min(start, end));
            }

            switch (icon)
            {
                case Icon.Pause:
                    Add(Draw.RoundBox(x, y, 8.5f, 12f, 1.4f, 7f, 1.4f));
                    Add(Draw.RoundBox(x, y, 15.5f, 12f, 1.4f, 7f, 1.4f));
                    break;
                case Icon.Scissors:
                    Ring(6.8f, 6.8f, 3.2f, 3.2f);
                    Ring(17.2f, 6.8f, 3.2f, 3.2f);
                    Line(8.7f, 9.2f, 18.8f, 20f);
                    Line(15.3f, 9.2f, 5.2f, 20f);
                    break;
                case Icon.Undo:
                    Arc(13f, 11f, 7f, -65f, 165f);
                    Line(6.2f, 12.8f, 5.4f, 19f);
                    Line(6.2f, 12.8f, 12.4f, 13.6f);
                    break;
                case Icon.PlusSlot:
                    Box(12f, 12f, 8f, 8f, 3.5f);
                    Line(12f, 8f, 12f, 16f);
                    Line(8f, 12f, 16f, 12f);
                    break;
                case Icon.Lock:
                    Box(12f, 9f, 6.2f, 4.8f, 1.7f);
                    Arc(12f, 15f, 4f, 0f, 180f);
                    Line(8f, 14f, 8f, 15f);
                    Line(16f, 14f, 16f, 15f);
                    Line(12f, 7.8f, 12f, 10.2f);
                    break;
                case Icon.Key:
                    Ring(7.7f, 16.3f, 3.8f, 3.8f);
                    Line(10.5f, 13.5f, 20f, 4f);
                    Line(15.7f, 8.3f, 18.4f, 11f);
                    break;
                case Icon.Video:
                    Box(12f, 12f, 8.5f, 6.7f, 2.4f);
                    Add(Draw.Triangle(x, y, 10f, 8.5f, 15.6f, 12f, 10f, 15.5f));
                    break;
                case Icon.Home:
                    Line(3.5f, 12.3f, 12f, 20f);
                    Line(12f, 20f, 20.5f, 12.3f);
                    Line(5.8f, 13.8f, 5.8f, 4.5f);
                    Line(5.8f, 4.5f, 18.2f, 4.5f);
                    Line(18.2f, 4.5f, 18.2f, 13.8f);
                    Line(10f, 4.5f, 10f, 9.5f);
                    Line(10f, 9.5f, 14f, 9.5f);
                    Line(14f, 9.5f, 14f, 4.5f);
                    break;
                case Icon.Restart:
                    Arc(12f, 11.5f, 7.5f, -145f, 155f);
                    Line(5.2f, 14.7f, 5.2f, 20f);
                    Line(5.2f, 14.7f, 10.5f, 14.7f);
                    break;
                case Icon.SoundOn:
                case Icon.SoundOff:
                    Line(3.5f, 9.2f, 3.5f, 14.8f);
                    Line(3.5f, 14.8f, 6.5f, 14.8f);
                    Line(6.5f, 14.8f, 11f, 19f);
                    Line(11f, 19f, 11f, 5f);
                    Line(11f, 5f, 6.5f, 9.2f);
                    Line(6.5f, 9.2f, 3.5f, 9.2f);
                    if (icon == Icon.SoundOn)
                    {
                        Arc(11.5f, 12f, 4.2f, -43f, 43f);
                        Arc(11.5f, 12f, 8.2f, -43f, 43f);
                    }
                    else
                    {
                        Line(16f, 9f, 21f, 15f);
                        Line(16f, 15f, 21f, 9f);
                    }
                    break;
                case Icon.Album:
                    Box(12f, 12f, 7.4f, 8f, 1.5f);
                    Line(8.2f, 4f, 8.2f, 20f);
                    Box(13.7f, 12.4f, 2.8f, 3.1f, 1f);
                    break;
                case Icon.Back:
                    Line(15f, 19f, 8f, 12f);
                    Line(8f, 12f, 15f, 5f);
                    break;
                case Icon.Close:
                    Line(6f, 6f, 18f, 18f);
                    Line(6f, 18f, 18f, 6f);
                    break;
                case Icon.Moth:
                    Ring(7.2f, 13.5f, 3.8f, 5.1f, -25f);
                    Ring(16.8f, 13.5f, 3.8f, 5.1f, 25f);
                    Line(12f, 7f, 12f, 16f);
                    Line(12f, 17f, 9.5f, 20.5f);
                    Line(12f, 17f, 14.5f, 20.5f);
                    break;
                case Icon.Knot:
                    Ring(8.5f, 12f, 3.8f, 3.1f, 35f);
                    Ring(15.5f, 12f, 3.8f, 3.1f, 35f);
                    Line(5.3f, 10f, 3f, 6.5f);
                    Line(18.7f, 14f, 21f, 17.5f);
                    break;
                case Icon.Link:
                    Ring(8.4f, 9.5f, 4.8f, 3.3f, 42f);
                    Ring(15.6f, 14.5f, 4.8f, 3.3f, 42f);
                    break;
                case Icon.Clock:
                    Ring(12f, 11f, 7.8f, 7.8f);
                    Line(12f, 11f, 12f, 15.8f);
                    Line(12f, 11f, 15.3f, 9f);
                    Line(10f, 21f, 14f, 21f);
                    Line(12f, 18.8f, 12f, 21f);
                    break;
                case Icon.Check:
                    Line(4.8f, 12f, 9.8f, 6.5f);
                    Line(9.8f, 6.5f, 19.2f, 17.5f);
                    break;
                case Icon.Settings:
                    var dx = x - 12f;
                    var dy = y - 12f;
                    var angle = MathF.Atan2(dy, dx);
                    var radius = 7.5f + 0.8f * MathF.Cos(angle * 8f);
                    Add(MathF.Abs(MathF.Sqrt(dx * dx + dy * dy) - radius) - halfStroke);
                    Ring(12f, 12f, 2.7f, 2.7f);
                    break;
                case Icon.Star:
                    Add(Star5(x - 12f, y - 11.8f, 9f, 0.47f));
                    break;
                case Icon.Hand:
                    Add(Draw.RoundBox(x, y, 12.6f, 7.8f, 5.2f, 4.1f, 2.8f));
                    Line(9.5f, 8f, 9.5f, 20f);
                    Line(12.8f, 8f, 12.8f, 13.8f);
                    Line(16f, 8f, 16f, 12.8f);
                    Line(6.8f, 5.5f, 3.7f, 11.2f);
                    break;
                case Icon.Snowflake:
                    for (var i = 0; i < 3; i++)
                    {
                        var a = i * MathF.PI / 3f;
                        Line(12f - 8f * MathF.Cos(a), 12f - 8f * MathF.Sin(a),
                            12f + 8f * MathF.Cos(a), 12f + 8f * MathF.Sin(a));
                    }
                    Line(9.5f, 18f, 12f, 16.3f);
                    Line(14.5f, 18f, 12f, 16.3f);
                    Line(9.5f, 6f, 12f, 7.7f);
                    Line(14.5f, 6f, 12f, 7.7f);
                    break;
                case Icon.Bolt:
                    Add(Draw.Triangle(x, y, 13.8f, 21f, 4.7f, 10.5f, 12f, 10.5f));
                    Add(Draw.Triangle(x, y, 10.2f, 3f, 19.3f, 13.5f, 12f, 13.5f));
                    break;
                case Icon.Gift:
                    Box(12f, 8.5f, 7f, 4.5f, 1.3f);
                    Box(12f, 14.2f, 8f, 2f, 1f);
                    Line(12f, 4.5f, 12f, 16.2f);
                    Ring(9.2f, 18f, 2.7f, 1.9f, -20f);
                    Ring(14.8f, 18f, 2.7f, 1.9f, 20f);
                    break;
                case Icon.Chest:
                    Box(12f, 8f, 8f, 4.2f, 1.2f);
                    Arc(12f, 12.2f, 8f, 0f, 180f);
                    Line(4f, 12.2f, 20f, 12.2f);
                    Box(12f, 11.2f, 1.6f, 1.9f, 0.6f);
                    break;
                case Icon.Trophy:
                    Arc(12f, 15f, 5.6f, 180f, 360f);
                    Line(6.4f, 15f, 6.4f, 19.5f);
                    Line(6.4f, 19.5f, 17.6f, 19.5f);
                    Line(17.6f, 19.5f, 17.6f, 15f);
                    Arc(6.4f, 16f, 3f, 90f, 270f);
                    Arc(17.6f, 16f, 3f, -90f, 90f);
                    Line(12f, 9.4f, 12f, 4f);
                    Line(8f, 4f, 16f, 4f);
                    break;
                case Icon.Info:
                    Ring(12f, 12f, 8.2f, 8.2f);
                    Add(Draw.Circle(x, y, 12f, 16f, 1.2f));
                    Line(12f, 7.4f, 12f, 11.6f);
                    break;
                case Icon.Vibrate:
                    Box(12f, 12f, 4.3f, 7.3f, 1.6f);
                    Line(10.6f, 7.3f, 13.4f, 7.3f);
                    Line(3f, 8f, 4.3f, 11f);
                    Line(4.3f, 11f, 3f, 14f);
                    Line(21f, 10f, 19.7f, 13f);
                    Line(19.7f, 13f, 21f, 16f);
                    break;
                case Icon.Bell:
                    Arc(12f, 13f, 5.6f, 0f, 180f);
                    Line(6.4f, 13f, 6.4f, 7f);
                    Line(17.6f, 13f, 17.6f, 7f);
                    Line(4.5f, 6.5f, 19.5f, 6.5f);
                    Line(12f, 18.6f, 12f, 21f);
                    Add(Draw.Circle(x, y, 12f, 3.5f, 1.3f));
                    break;
                case Icon.Music:
                    Add(Draw.Ellipse(x, y, 6.7f, 6.1f, 2.7f, 2.2f, 15f));
                    Add(Draw.Ellipse(x, y, 16.2f, 7.8f, 2.7f, 2.2f, 15f));
                    Line(9.3f, 6.5f, 9.3f, 18f);
                    Line(18.8f, 8.2f, 18.8f, 20f);
                    Line(9.3f, 18f, 18.8f, 20f);
                    break;
                case Icon.Play:
                    Add(Draw.Triangle(x, y, 8f, 5.4f, 18.2f, 12f, 8f, 18.6f));
                    break;
                case Icon.Yarn:
                    Ring(11.4f, 12.2f, 7.2f, 6.8f);
                    Line(6.6f, 16.8f, 15.6f, 6.7f);
                    Line(10.6f, 18.7f, 18.3f, 10f);
                    Line(4.6f, 12.6f, 10.8f, 5.9f);
                    Line(14.4f, 6f, 19f, 3.8f);
                    Line(19f, 3.8f, 21f, 5.2f);
                    break;
                case Icon.Missions:
                    Box(12f, 10.8f, 6.6f, 7.4f, 1.7f);
                    Box(12f, 18.7f, 2.6f, 1.4f, 0.8f);
                    Line(8.6f, 12f, 10.9f, 9.8f);
                    Line(10.9f, 9.8f, 15.2f, 14f);
                    Line(9f, 6.5f, 15f, 6.5f);
                    break;
                case Icon.Stitch:
                    Line(5f, 19f, 12f, 6f);
                    Line(12f, 6f, 19f, 19f);
                    Line(8f, 6f, 16f, 6f);
                    break;
                case Icon.Pattern:
                    Ring(12f, 10.6f, 7.2f, 7.2f);
                    Line(12f, 18f, 12f, 21f);
                    Line(10f, 21f, 14f, 21f);
                    Line(8.4f, 13.3f, 10.2f, 9.8f);
                    Line(10.2f, 9.8f, 12f, 13.3f);
                    Line(12f, 13.3f, 13.8f, 9.8f);
                    Line(13.8f, 9.8f, 15.6f, 13.3f);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(icon));
            }

            return distance;
        }
    }
}
