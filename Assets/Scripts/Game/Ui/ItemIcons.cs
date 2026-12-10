#nullable enable

using System;
using System.Collections.Generic;
using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    public enum ItemIcon
    {
        Scissors, Undo, Slot, Time, Coin, Star, Gift, Book, Gem, Basket, Trophy, Yarn,
        Lock, Key, Knot, Snowflake, Link,

        /// <summary>Моль: в листах её нет, поэтому всегда запасной моно-знак.</summary>
        Moth,

        Chest, Hoop, SilverMedal, GoldMedal,
    }

    /// <summary>Общие предметные изображения. Старые рисовалки остаются запасным источником.</summary>
    public static class ItemIcons
    {
        private static readonly Dictionary<ItemIcon, Sprite> Sprites = new Dictionary<ItemIcon, Sprite>();
        private static readonly Dictionary<string, Sprite> Variants = new Dictionary<string, Sprite>();

        /// <summary>Неудачные загрузки: отсутствующий лист или нечитаемая текстура больше не грузятся каждый кадр.</summary>
        private static readonly HashSet<ItemIcon> Failed = new HashSet<ItemIcon>();

        /// <summary>Пиксели листа на время прогрева: один `GetPixels32` на лист вместо копии каждой ячейки.</summary>
        private static readonly Dictionary<Texture2D, Color32[]> SheetPixels = new Dictionary<Texture2D, Color32[]>();

        /// <summary>Пиксели исходного листа для тонирования: без `GetPixel` на каждый пиксель варианта.</summary>
        private static readonly Dictionary<Texture2D, Color32[]> SourcePixels = new Dictionary<Texture2D, Color32[]>();

        /// <summary>Переиспользуемые буферы обхода: максимум ячейки, а не новая пара массивов на предмет.</summary>
        private static bool[] _visited = System.Array.Empty<bool>();
        private static int[] _queue = System.Array.Empty<int>();

        private static bool _warmed;

        public static Sprite Get(ItemIcon item, Func<Sprite> fallback) => TryGet(item, out var sprite) ? sprite! : fallback();

        public static bool TryGet(ItemIcon item, out Sprite? sprite)
        {
            if (Sprites.TryGetValue(item, out sprite) && sprite != null) { return true; }
            if (Failed.Contains(item)) { sprite = null; return false; }
            // Новая партия — самостоятельные прозрачные кадры. Если файла ещё нет,
            // прежний атлас и процедурная рисовалка сохраняют полностью рабочий путь.
            if (TryWorkshop(item, out sprite)) { Sprites[item] = sprite!; return true; }
            if (!Source(item, out var path, out var cell)) { Failed.Add(item); sprite = null; return false; }
            var texture = Resources.Load<Texture2D>(path);
            if (texture == null) { Failed.Add(item); sprite = null; return false; }
            var column = cell % 4;
            var row = cell / 4;
            // Границы проходят по просветам между предметами в утверждённых листах 1448×1086.
            var left = Mathf.RoundToInt(ColumnEdge(column) * texture.width / 1448f);
            var right = Mathf.RoundToInt(ColumnEdge(column + 1) * texture.width / 1448f);
            var bottom = texture.height - Mathf.RoundToInt(RowEdge(row + 1) * texture.height / 1086f);
            var top = texture.height - Mathf.RoundToInt(RowEdge(row) * texture.height / 1086f);
            var rect = new Rect(left, bottom, right - left, top - bottom);
            // Без доступа к пикселям не найти предмет в ячейке, а целая ячейка с льняным фоном — не спрайт.
            if (!texture.isReadable) { Failed.Add(item); sprite = null; return false; }
            if (!TryBounds(SheetPixelsFor(texture), texture.width, rect, out rect)) { Failed.Add(item); sprite = null; return false; }
            sprite = Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "item:" + item;
            Sprites[item] = sprite;
            return true;
        }

        private static int ColumnEdge(int edge) => edge switch
        {
            0 => 0, 1 => 354, 2 => 710, 3 => 1057, _ => 1448,
        };

        private static int RowEdge(int edge) => edge switch
        {
            0 => 0, 1 => 370, 2 => 710, _ => 1086,
        };

        /// <summary>Адресная замена готовых предметов без изменения ячеек старого атласа и моно-знаков.</summary>
        private static bool TryWorkshop(ItemIcon item, out Sprite? sprite)
        {
            sprite = null;
            var file = item switch
            {
                ItemIcon.Scissors => "scissors", ItemIcon.Undo => "undo", ItemIcon.Slot => "slot",
                ItemIcon.Time => "time", ItemIcon.Coin => "coin", ItemIcon.Star => "star",
                ItemIcon.Gift => "gift", ItemIcon.Basket => "basket", ItemIcon.Book => "album",
                ItemIcon.SilverMedal => "silver-medal", ItemIcon.GoldMedal => "gold-medal",
                ItemIcon.Key => "key", ItemIcon.Lock => "lock", ItemIcon.Gem => "gem",
                ItemIcon.Hoop => "hoop", ItemIcon.Trophy => "trophy", ItemIcon.Knot => "knot",
                ItemIcon.Snowflake => "ice", ItemIcon.Link => "linked",
                _ => null,
            };
            if (file == null) { return false; }
            var texture = Resources.Load<Texture2D>("ItemIcons/WorkshopV2/" + file);
            if (texture == null) { return false; }
            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = "item:" + item;
            return true;
        }

        /// <summary>
        /// Прогреть все предметные спрайты один раз на главном потоке: PNG декодируется и режется до первого
        /// показа панели, справки или сундука, а отсутствующие в листах предметы запоминаются как неудачные.
        /// Пиксели листа читаются одним массивом на лист и освобождаются после прогрева.
        /// </summary>
        public static void Warm()
        {
            if (_warmed) { return; }
            _warmed = true;
            try
            {
                foreach (ItemIcon item in Enum.GetValues(typeof(ItemIcon)))
                {
                    if (item == ItemIcon.Moth) { continue; }
                    TryGet(item, out _);
                }
            }
            finally
            {
                // Спрайты держат текстуры, а копия пикселей после нарезки не нужна.
                SheetPixels.Clear();
            }
        }

        public static bool IsItem(Sprite sprite) => sprite.name.StartsWith("item:", StringComparison.Ordinal);

        private static Color32[] SheetPixelsFor(Texture2D texture)
        {
            if (SheetPixels.TryGetValue(texture, out var pixels)) { return pixels; }
            pixels = texture.GetPixels32();
            SheetPixels[texture] = pixels;
            return pixels;
        }

        private static bool TryBounds(Color32[] pixels, int textureWidth, Rect cell, out Rect bounds)
        {
            var width = (int)cell.width;
            var height = (int)cell.height;
            var area = width * height;
            if (_visited.Length < area)
            {
                _visited = new bool[area];
                _queue = new int[area];
            }

            var visited = _visited;
            var queue = _queue;
            Array.Clear(visited, 0, area);
            var originX = (int)cell.x;
            var originY = (int)cell.y;
            var best = 0;
            var minX = 0;
            var minY = 0;
            var maxX = width - 1;
            var maxY = height - 1;
            for (var start = 0; start < area; start++)
            {
                var startX = originX + start % width;
                var startY = originY + start / width;
                if (visited[start] || pixels[startY * textureWidth + startX].a < 21) { continue; }
                var read = 0;
                var count = 1;
                queue[0] = start;
                visited[start] = true;
                var left = start % width;
                var right = left;
                var bottom = start / width;
                var top = bottom;
                while (read < count)
                {
                    var at = queue[read++];
                    var x = at % width;
                    var y = at / width;
                    left = Math.Min(left, x); right = Math.Max(right, x);
                    bottom = Math.Min(bottom, y); top = Math.Max(top, y);
                    for (var direction = 0; direction < 4; direction++)
                    {
                        var nx = x + (direction == 0 ? -1 : direction == 1 ? 1 : 0);
                        var ny = y + (direction == 2 ? -1 : direction == 3 ? 1 : 0);
                        if (nx < 0 || nx >= width || ny < 0 || ny >= height) { continue; }
                        var next = ny * width + nx;
                        if (visited[next] || pixels[(originY + ny) * textureWidth + originX + nx].a < 21) { continue; }
                        visited[next] = true;
                        queue[count++] = next;
                    }
                }
                if (count <= best) { continue; }
                best = count;
                minX = left; maxX = right; minY = bottom; maxY = top;
            }
            bounds = cell;
            if (best < 4) { return false; }
            var side = Mathf.Ceil(Mathf.Max(maxX - minX + 1, maxY - minY + 1) * 1.12f);
            var cropWidth = Mathf.Min(side, width);
            var cropHeight = Mathf.Min(side, height);
            var x0 = Mathf.Clamp((minX + maxX + 1f - cropWidth) / 2f, 0f, width - cropWidth);
            var y0 = Mathf.Clamp((minY + maxY + 1f - cropHeight) / 2f, 0f, height - cropHeight);
            bounds = new Rect(cell.x + x0, cell.y + y0, cropWidth, cropHeight);
            return true;
        }

        public static bool TryGet(Icon icon, out Sprite? sprite)
        {
            ItemIcon? item = icon switch
            {
                Icon.Scissors => ItemIcon.Scissors,
                Icon.Undo => ItemIcon.Undo,
                Icon.PlusSlot => ItemIcon.Slot,
                Icon.Clock => ItemIcon.Time,
                Icon.Star => ItemIcon.Star,
                Icon.Gift => ItemIcon.Gift,
                Icon.Album => ItemIcon.Book,
                Icon.Trophy => ItemIcon.Trophy,
                Icon.Yarn => ItemIcon.Yarn,
                Icon.Chest => ItemIcon.Chest,
                Icon.Lock => ItemIcon.Lock,
                Icon.Key => ItemIcon.Key,
                Icon.Knot => ItemIcon.Knot,
                Icon.Snowflake => ItemIcon.Snowflake,
                Icon.Link => ItemIcon.Link,
                Icon.Moth => ItemIcon.Moth,
                _ => null,
            };
            sprite = null;
            return item.HasValue && TryGet(item.Value, out sprite);
        }

        public static bool TryGet(MenuGlyph glyph, out Sprite? sprite)
        {
            ItemIcon? item = glyph switch
            {
                MenuGlyph.Album => ItemIcon.Book,
                MenuGlyph.Yarn => ItemIcon.Yarn,
                MenuGlyph.Gift => ItemIcon.Gift,
                MenuGlyph.Chest => ItemIcon.Chest,
                MenuGlyph.Pattern => ItemIcon.Hoop,
                _ => null,
            };
            sprite = null;
            return item.HasValue && TryGet(item.Value, out sprite);
        }

        public static Sprite Yarn(Color main, Color secondary, YarnLook look, Func<Sprite> fallback) =>
            Variant(ItemIcon.Yarn, main, secondary, look, fallback);

        public static Sprite Gem(Color color, Func<Sprite> fallback) =>
            Variant(ItemIcon.Gem, color, color, YarnLook.Plain, fallback);

        public static Sprite Trophy(bool gold, Func<Sprite> fallback) => gold
            ? Get(ItemIcon.Trophy, fallback)
            : Variant(ItemIcon.Trophy, Palette.Hex("#BCC8CE"), Palette.Hex("#BCC8CE"), YarnLook.Plain, fallback);

        public static Sprite Medal(BadgeArt art, bool gold, Func<Sprite> fallback)
        {
            var item = gold ? ItemIcon.GoldMedal : ItemIcon.SilverMedal;
            if (!TryGet(item, out var source) || source == null || !source.texture.isReadable) { return fallback(); }
            var key = "medal" + art + gold;
            if (Variants.TryGetValue(key, out var existing) && existing != null) { return existing; }
            var emblem = IconRaster.BadgeCenter(art);
            const int size = 192;
            // У отдельного рендера медали ленты смещают оптический центр щитка.
            var workshop = source.texture.name == (gold ? "gold-medal" : "silver-medal");
            var centerX = workshop ? 0.584f : 0.50f;
            var centerY = workshop ? 0.625f : 0.55f;
            var radius = workshop ? 0.22f : 0.28f;
            var sampleOffset = workshop ? 0.5f : 0f;
            var face = workshop
                ? (gold ? Palette.Hex("#B6676F") : Palette.Hex("#96A48F"))
                : (gold ? Palette.Hex("#A47835") : Palette.Hex("#687D80"));
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var color = Sample(source, x, y, size);
                    var u = (x + sampleOffset - size * centerX) / (size * radius);
                    var v = (y + sampleOffset - size * centerY) / (size * radius);
                    var distance = u * u + v * v;
                    if (distance < 1f)
                    {
                        // Цветной центр сохраняет узнаваемость каждой эмблемы и закрывает исходный знак на атласе.
                        var ex = Mathf.Clamp(Mathf.RoundToInt(96f + u * 55f), 0, emblem.Width - 1);
                        var ey = Mathf.Clamp(Mathf.RoundToInt(108f + v * 55f), 0, emblem.Height - 1);
                        var mark = emblem[ex, ey];
                        var center = Color.Lerp(face, new Color(mark.R, mark.G, mark.B, 1f), mark.A);
                        var coverage = workshop ? 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.90f, 1f, distance)) : 1f;
                        color = Color.Lerp(color, center, coverage);
                    }
                    pixels[y * size + x] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            texture.filterMode = FilterMode.Bilinear;
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "item:" + key;
            Variants[key] = sprite;
            return sprite;
        }

        private static Sprite Variant(ItemIcon item, Color main, Color secondary, YarnLook look, Func<Sprite> fallback)
        {
            if (!TryGet(item, out var source) || source == null || !source.texture.isReadable) { return fallback(); }
            var key = item + ColorUtility.ToHtmlStringRGB(main) + ColorUtility.ToHtmlStringRGB(secondary) + look;
            if (Variants.TryGetValue(key, out var existing) && existing != null) { return existing; }
            const int size = 192;
            var pixels = new Color[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var original = Sample(source, x, y, size);
                    var light = original.r * 0.299f + original.g * 0.587f + original.b * 0.114f;
                    var blend = look == YarnLook.Plain ? 0f : 0.5f + 0.5f * Mathf.Sin((x + y * 0.7f) * 0.11f);
                    var tint = Color.Lerp(main, secondary, blend);
                    if (look == YarnLook.Rainbow) { tint = Color.HSVToRGB((float)(x + y) / (size * 2), 0.65f, 1f); }
                    var color = tint * Mathf.Clamp(light / 0.72f, 0f, 1.3f);
                    color.a = original.a;
                    pixels[y * size + x] = color;
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "item:" + key;
            Variants[key] = sprite;
            return sprite;
        }

        private static Color Sample(Sprite sprite, int x, int y, int size)
        {
            var rect = sprite.rect;
            var extent = Mathf.Max(rect.width, rect.height);
            var px = rect.center.x + (x + 0.5f - size / 2f) * extent / size;
            var py = rect.center.y + (y + 0.5f - size / 2f) * extent / size;
            if (px < rect.xMin || px >= rect.xMax || py < rect.yMin || py >= rect.yMax) { return Color.clear; }
            // Пиксели листа читаются один раз: иначе вариант 192×192 делает 36 864 вызова GetPixel.
            if (!SourcePixels.TryGetValue(sprite.texture, out var pixels))
            {
                pixels = sprite.texture.GetPixels32();
                SourcePixels[sprite.texture] = pixels;
            }

            return pixels[(int)py * sprite.texture.width + (int)px];
        }

        private static bool Source(ItemIcon item, out string path, out int cell)
        {
            var tool = item switch
            {
                ItemIcon.Scissors => 0, ItemIcon.Undo => 1, ItemIcon.Slot => 2, ItemIcon.Time => 3,
                ItemIcon.Yarn => 4, ItemIcon.Coin => 8, ItemIcon.Star => 9,
                ItemIcon.Chest => 10, ItemIcon.Gift => 11,
                _ => -1,
            };
            if (tool >= 0) { path = "ItemIcons/WorkshopTools"; cell = tool; return true; }
            path = "ItemIcons/WorkshopCollection";
            cell = item switch
            {
                ItemIcon.Book => 0, ItemIcon.Basket => 1, ItemIcon.Hoop => 2, ItemIcon.Trophy => 3,
                ItemIcon.SilverMedal => 4, ItemIcon.GoldMedal => 5, ItemIcon.Key => 6, ItemIcon.Lock => 7,
                ItemIcon.Gem => 8, ItemIcon.Knot => 9, ItemIcon.Snowflake => 10, ItemIcon.Link => 11,
                _ => -1,
            };
            return cell >= 0;
        }
    }
}
