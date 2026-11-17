#nullable enable

using System.Collections.Generic;
using KnittedPicture.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KnittedPicture.Game
{
    public enum TileState
    {
        Done,
        Current,
        Locked,
    }

    /// <summary>Маленькая картинка уровня (альбом, главная, победа) — одна текстура вместо сотни клеток.</summary>
    public static class MiniPicture
    {
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly List<string> HeroOrder = new List<string>();

        /// <summary>Ключ содержит сам рисунок, маску, палитру и режим загадки, а не только номер уровня.</summary>
        private static string ContentKey(LevelData level) => level.width + ":" + level.height + ":" + level.mystery + ":" +
            string.Join(",", level.colors) + ":" + string.Join("/", level.picture) + ":" + string.Join("/", level.canvas ?? System.Array.Empty<string>());

        /// <summary>
        /// Текстура миниатюры уровня из кэша по содержимому, виду и классу размера.
        /// </summary>
        internal static Texture2D TextureOf(LevelData level, bool faded, bool hero = false)
        {
            var key = ContentKey(level) + (faded ? ":f" : ":d") + (hero ? ":hero" : ":small");
            if (!Textures.TryGetValue(key, out var texture) || texture == null)
            {
                if (hero) { TrimHero(); }
                texture = Art.PictureTexture(level, done: !faded, maxSize: hero ? 512 : 128);
                Textures[key] = texture;
            }

            if (hero)
            {
                HeroOrder.Remove(key);
                HeroOrder.Add(key);
            }

            return texture;
        }

        /// <summary>Удалять только неиспользуемые крупные текстуры, оставляя место для новой пары.</summary>
        private static void TrimHero()
        {
            var used = new HashSet<Texture>();
            foreach (var image in Object.FindObjectsByType<RawImage>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (image.texture != null) { used.Add(image.texture); }
            }
            for (var i = 0; i < HeroOrder.Count && HeroOrder.Count >= 4;)
            {
                var key = HeroOrder[i];
                if (Textures.TryGetValue(key, out var texture) && texture != null && used.Contains(texture))
                {
                    i++;
                    continue;
                }
                if (texture != null) { Object.Destroy(texture); }
                Textures.Remove(key);
                HeroOrder.RemoveAt(i);
            }
        }

        public static RawImage Create(RectTransform parent, LevelData level, float cx, float cy, float size, bool faded = false)
        {
            var texture = TextureOf(level, faded);

            var rt = Ui.Node(parent, "Mini");
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.raycastTarget = false;
            // Клетки квадратные, пропорции совпадают с полем и силуэтом.
            var aspect = (float)level.width / level.height;
            var w = aspect >= 1 ? size : size * aspect;
            var h = aspect >= 1 ? size / aspect : size;
            Ui.PlaceCenter(rt, cx, cy, w, h);
            return raw;
        }

        /// <summary>Силуэт закрытой картинки цветом color: видно, что там будет, но не что именно.</summary>
        public static RawImage Silhouette(RectTransform parent, LevelData level, float cx, float cy, float size, Color color)
        {
            var key = ContentKey(level) + ":silhouette";
            if (!Textures.TryGetValue(key, out var texture) || texture == null)
            {
                texture = Art.SilhouetteTexture(level);
                Textures[key] = texture;
            }

            var rt = Ui.Node(parent, "Silhouette");
            var raw = rt.gameObject.AddComponent<RawImage>();
            raw.texture = texture;
            raw.color = color;
            raw.raycastTarget = false;
            // Клетки квадратные, как на поле.
            var aspect = (float)level.width / level.height;
            Ui.PlaceCenter(rt, cx, cy, aspect >= 1 ? size : size * aspect, aspect >= 1 ? size / aspect : size);
            return raw;
        }

        /// <summary>
        /// Деревянная полочка под рядом плиток: картинки «стоят» на ней, как в настоящем альбоме-витрине.
        /// Рисуется до плиток, чтобы они были поверх.
        /// </summary>
        public static void Shelf(RectTransform parent, float x, float y, float w)
        {
            var lip = Ui.Box(parent, "ShelfLip", 3, Palette.WoodDark);
            Ui.Place(lip.rectTransform, x, y + 2f, w, 8);
            var plank = Ui.Box(parent, "Shelf", 3, Palette.Wood);
            Ui.Place(plank.rectTransform, x, y, w, 7);
        }

        /// <summary>На сколько плашка звёзд выступает под плиткой: подписи ставим ниже.</summary>
        public const float StarsOverhang = 11f;

        /// <summary>
        /// Три звезды на белой плашке-«ленточке» по центру нижнего края плитки: ровный ряд,
        /// заработанные — золотые, пустые — серые; плашка не даёт им потеряться на картинке.
        /// </summary>
        public static void Stars(RectTransform parent, float cx, float cy, int stars, float size)
        {
            var gap = Mathf.Round(size * 0.2f);
            var w = 3 * size + 2 * gap + 12f;
            var h = size + 8f;
            var pill = Ui.Card(parent, "Stars", cx - w / 2f, cy - h / 2f, w, h, h / 2f, Palette.Card, Palette.CardShadow, 1.5f);
            for (var i = 0; i < 3; i++)
            {
                var star = Ui.Image(pill, "Star", Art.Icon(Icon.Star), i < stars ? Palette.Coin : Palette.Inactive);
                Ui.PlaceCenter(star.rectTransform, 6f + size / 2f + i * (size + gap), h / 2f, size, size);
            }
        }

        /// <summary>
        /// Картинка в рамке альбома frameId: рамка на весь size, картинка в проёме. Ловит тапы.
        /// У эпических и легендарных — живые эффекты (FrameFx): effects = false — без них (силуэт ненайденной),
        /// lite — облегчённо, для сетки альбома, где плиток много.
        /// </summary>
        public static Image Framed(RectTransform root, int frameId, float size, LevelData? level, bool effects = true, bool lite = false)
        {
            var image = Ui.Image(root, "Frame", Art2.Frame(frameId), Color.white, true);
            Ui.Place(image.rectTransform, 0, 0, size, size);
            if (level != null)
            {
                Create(root, level, size / 2f, size / 2f, size * FrameRaster.Opening);
            }

            if (effects)
            {
                FrameFx.Attach(root, frameId, size, lite);
            }

            return image;
        }

        /// <summary>Пяльцы и выбранные рамки для крупной сетки альбома.</summary>
        public static Tap AlbumTile(RectTransform parent, LevelData level, TileState state, float x, float y, float size, int stars, bool effects = true)
        {
            var root = Ui.Place(Ui.Node(parent, "Tile" + level.id), x, y, size, size);
            Ui.Stretch(Ui.Image(root, "Hit", null, Color.clear, true).rectTransform);
            var center = size / 2f;
            var frame = App.Instance != null ? App.Instance.Progress.SelectedFrame.Id : 0;
            if (state == TileState.Done && frame != 0)
            {
                Framed(root, frame, size, level, effects: effects, lite: true);
            }
            else
            {
                var locked = state == TileState.Locked;
                var cloth = Ui.Image(root, "Cloth", Art.Circle, locked ? MenuStyle.Surface : MenuStyle.Paper);
                Ui.PlaceCenter(cloth.rectTransform, center, center, size * 0.81f, size * 0.81f);
                if (locked)
                {
                    if (!level.mystery)
                    {
                        Silhouette(root, level, center, center, size * 0.54f, Palette.WithAlpha(MenuStyle.Quiet, 0.25f));
                    }

                    Ui.IconImage(root, Icon.Lock, MenuStyle.Quiet, center, center, size * 0.25f);
                }
                else
                {
                    var current = state == TileState.Current;
                    Create(root, level, center, center, size * 0.54f, faded: current);
                    if (current && level.mystery)
                    {
                        Ui.Label(root, "?", size * 0.33f, MenuStyle.Accent, 0, 0, size, size);
                    }
                }

                var hoop = Ui.Image(root, "Hoop", Art2.Hoop, locked ? Palette.WithAlpha(Color.white, 0.38f) : Color.white);
                Ui.PlaceCenter(hoop.rectTransform, center, center - size * 0.032f, size, size * 400f / 384f);
            }

            if (state == TileState.Done)
            {
                for (var i = 0; i < 3; i++)
                {
                    Ui.IconImage(root, Icon.Star, i < stars ? Palette.CoinShadow : MenuStyle.Line, center + (i - 1) * 15f, size + 8f, 12f);
                }
            }

            var tap = root.gameObject.AddComponent<Tap>();
            tap.PressFeedback = state != TileState.Locked;
            return tap;
        }

        /// <summary>Плитка прежней сетки: готовая картинка, текущая (бледная, в рамке) или замок.</summary>
        public static Tap Tile(RectTransform parent, LevelData level, TileState state, float x, float y, float size, int stars = 0)
        {
            // Готовая картинка — в деревянной рамке с белым паспарту, как на стене; текущая — бледный эскиз
            // в зелёной рамке; закрытая — силуэт, чтобы было любопытно, что там.
            // Багет готовой картинки — выбранная рамка альбома (AlbumFrames, покупается за монеты).
            var frame = App.Instance != null ? App.Instance.Progress.SelectedFrame : AlbumFrames.Get(0);
            var done = state == TileState.Done;
            var face = state == TileState.Locked ? Palette.Track : Palette.Surface;
            var root = done
                ? Ui.Place(Ui.Node(parent, "Tile" + level.id), x, y, size, size)
                : Ui.Card(parent, "Tile" + level.id, x, y, size, size, 14, face, Palette.CardShadow, state == TileState.Locked ? 0f : 2f, true);
            var inner = size - 14f;
            switch (state)
            {
                case TileState.Done:
                    // Рамка рисуется растром целиком (узор, форма, паспарту), картинка — в её проёме.
                    Framed(root, frame.Id, size, level, lite: true);
                    break;
                case TileState.Current:
                    Create(root, level, size / 2f, size / 2f, inner, faded: true);
                    if (level.mystery)
                    {
                        Ui.Label(root, "?", size * 0.4f, Palette.Ink2, 0, 0, size, size);
                    }

                    var ring = Ui.Image(root, "Ring", Art.RoundRectOutline(14, 3), Palette.Primary);
                    ring.type = Image.Type.Sliced;
                    ring.pixelsPerUnitMultiplier = Art.Density;
                    Ui.Place(ring.rectTransform, 0, 0, size, size);
                    break;
                default:
                    if (level.mystery)
                    {
                        Ui.IconImage(root, Icon.Lock, Palette.Ink3, size / 2f, size / 2f, size * 0.32f);
                    }
                    else
                    {
                        Silhouette(root, level, size / 2f, size / 2f, inner, Palette.WithAlpha(Palette.Ink3, 0.32f));
                        var lockBack = Ui.Image(root, "LockBack", Art.Circle, Palette.Card);
                        Ui.PlaceCenter(lockBack.rectTransform, size - 13f, size - 13f, 20f, 20f);
                        Ui.IconImage(root, Icon.Lock, Palette.Ink3, size - 13f, size - 13f, 12f);
                    }

                    break;
            }

            if (state == TileState.Done && stars > 0)
            {
                Stars(root, size / 2f, size, stars, Mathf.Clamp(size * 0.18f, 10f, 13f));
            }

            var tap = root.gameObject.AddComponent<Tap>();
            // Закрытая плитка тоже отвечает на тап — подсказкой, когда она откроется.
            tap.PressFeedback = state != TileState.Locked;
            return tap;
        }
    }
}
