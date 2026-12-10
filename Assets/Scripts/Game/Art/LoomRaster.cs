#nullable enable

using System;

namespace KnittedPicture.Game
{
    /// <summary>
    /// Станок 2.0 и бустеры: деревянный брусок-«таблетка» (9-slice), выточенная лунка под клубок,
    /// свечение лунки (последнее место, мест нет, «Разгон»), две спицы на станке; цветные иконки
    /// бустеров — латунные ножницы, фиолетовая стрелка отмены из нити, лунка с плюсом, часы.
    /// </summary>
    public static class LoomRaster
    {
        /// <summary>Брусок станка для 9-slice: медовое дерево, блик сверху, тень снизу, края 96 пикселей.</summary>
        public static Raster Bar()
        {
            const int w = 224;
            const int h = 192;
            var r = new Raster(w, h);
            var light = Rgba.Hex("#F2CF97");
            var dark = Rgba.Hex("#D59A58");
            r.Paint((x, y) =>
            {
                var d = Draw.RoundBox(x, y, w / 2f, h / 2f + 6f, w / 2f - 2f, h / 2f - 8f, 90f);
                var shadow = Draw.RoundBox(x, y, w / 2f, h / 2f - 2f, w / 2f - 4f, h / 2f - 8f, 90f);
                var cover = Draw.Cover(d);
                if (cover <= 0f)
                {
                    // Тень-подложка снизу.
                    var s = Draw.Cover(shadow);
                    return s > 0f ? dark.Shade(-0.35f).WithAlpha(s) : Rgba.Clear;
                }

                var v = (y - 14f) / (h - 20f);
                var grain = Draw.Noise(x / 70f, y / 4f) * 0.7f + Draw.Noise(x / 20f, y / 2f) * 0.3f;
                var c = Rgba.Lerp(dark, light, 0.35f + 0.5f * v + 0.15f * grain);
                c = c.Shade(-0.15f * Draw.SmoothStep(-8f, 0f, d));
                var shine = Draw.Clamp01(1f - MathF.Abs(y - (h - 26f)) / 5f) * Draw.Clamp01((-d - 10f) / 10f);
                c = Rgba.Lerp(c, Rgba.White, shine * 0.45f);
                return c.WithAlpha(cover);
            });
            return r;
        }

        /// <summary>Лунка под клубок: выточенная чаша, тень сверху внутри, светлая кромка снизу.</summary>
        public static Raster Well()
        {
            const int s = 128;
            var r = new Raster(s, s);
            var inside = Rgba.Hex("#D9A266");
            var rim = Rgba.Hex("#F8DDB0");
            r.Paint((x, y) =>
            {
                var d = Draw.Circle(x, y, s / 2f, s / 2f, s / 2f - 4f);
                var cover = Draw.Cover(d);
                if (cover <= 0f)
                {
                    return Rgba.Clear;
                }

                var ny = (y - s / 2f) / (s / 2f);
                var depth = Draw.Clamp01(0.5f + 0.5f * ny);
                var c = inside.Shade(-0.25f * depth + 0.1f * (1f - depth));
                var edge = Draw.SmoothStep(-7f, -1f, d);
                c = Rgba.Lerp(c, ny < 0f ? rim : inside.Shade(-0.3f), edge);
                return c.WithAlpha(cover);
            });
            return r;
        }

        /// <summary>Мягкое кольцо-свечение лунки: белое, красится цветом тревоги или «Разгона».</summary>
        public static Raster Glow()
        {
            const int s = 128;
            var r = new Raster(s, s);
            r.Paint((x, y) =>
            {
                var d = Draw.Circle(x, y, s / 2f, s / 2f, 44f);
                var ring = MathF.Abs(d) - 3f;
                var a = Draw.Cover(ring) * 0.95f + Draw.Clamp01(1f - MathF.Abs(d) / 18f) * 0.45f;
                return Rgba.White.WithAlpha(Draw.Clamp01(a));
            });
            return r;
        }

        /// <summary>Спица станка: тонкая, с латунным шариком на конце (лежит наискосок над бруском).</summary>
        public static Raster Needle()
        {
            const int w = 256;
            const int h = 24;
            var r = new Raster(w, h);
            var wood = Rgba.Hex("#E9B977");
            var brass = Rgba.Hex("#D9A441");
            r.Paint((x, y) =>
            {
                var rod = Draw.Capsule(x, y, 10f, h / 2f, w - 22f, h / 2f, 1.2f, 3.6f, out var t, out var across);
                var knob = Draw.Circle(x, y, w - 14f, h / 2f, 8f);
                var result = Rgba.Clear;
                var rc = Draw.Cover(rod);
                if (rc > 0f)
                {
                    var c = wood.Shade(-0.25f * across + 0.1f);
                    result = c.WithAlpha(rc);
                }

                var kc = Draw.Cover(knob);
                if (kc > 0f)
                {
                    var lit = Draw.Clamp01((y - h / 2f + 8f) / 16f);
                    result = Rgba.Over(brass.Shade(-0.25f + 0.4f * lit).WithAlpha(kc), result);
                }

                return result;
            });
            return r;
        }

        public enum BoosterArt
        {
            Scissors,
            Undo,
            Slot,
            Time,
        }

        /// <summary>Матовые предметные знаки используют общие силуэты инструментов.</summary>
        public static Raster Booster(BoosterArt art)
        {
            var icon = art switch
            {
                BoosterArt.Scissors => Icon.Scissors,
                BoosterArt.Undo => Icon.Undo,
                BoosterArt.Slot => Icon.PlusSlot,
                BoosterArt.Time => Icon.Clock,
                _ => throw new ArgumentOutOfRangeException(nameof(art)),
            };
            var brass = Rgba.Hex("#AA7D37");
            var steel = Rgba.Hex("#536A67");
            var sage = Rgba.Hex("#36594D");
            var wood = Rgba.Hex("#947344");
            return Raster.Render(32, 32, 4, (x, y) =>
            {
                var u = x * 0.75f;
                var v = y * 0.75f;
                var distance = IconRaster.UiDistance(icon, u, v) / 0.75f;
                var color = art switch
                {
                    BoosterArt.Scissors => v < 10f ? brass : steel,
                    BoosterArt.Undo => sage,
                    BoosterArt.Slot => MathF.Abs(u - 12f) < 5f && MathF.Abs(v - 12f) < 5f ? sage : wood,
                    _ => MathF.Abs(u - 12f) < 4.5f && v < 17f ? steel : brass,
                };
                return color.Shade(0.035f * (v / 24f - 0.5f)).WithAlpha(Draw.Cover(distance));
            });
        }
    }
}
