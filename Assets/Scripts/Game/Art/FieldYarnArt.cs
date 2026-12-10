#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>
    /// Готовые цветные кадры клубка только для игрового поля. Порядок файлов совпадает
    /// с YarnColors; неизвестный цвет или отсутствующий кадр оставляет прежний растр.
    /// </summary>
    internal static class FieldYarnArt
    {
        // Тело занимает 408 из 480 пикселей исходного кадра; хвост не входит в диаметр.
        internal const float BodyFill = 0.85f;
        internal const float BodyCenterY = 229f / 480f;
        private static readonly Sprite?[] Sprites = new Sprite?[YarnColors.All.Length];
        private static readonly bool[] Loaded = new bool[YarnColors.All.Length];

        /// <summary>Без тонировки: PNG уже содержит итоговый цвет, свет и прозрачный ворс.</summary>
        internal static bool TryGet(Color color, out Sprite? sprite)
        {
            sprite = null;
            for (var i = 0; i < YarnColors.All.Length; i++)
            {
                var source = Palette.Hex(YarnColors.All[i].Hex);
                if (!Matches(color, source) && !Matches(color, Palette.Vivid(source))) { continue; }
                if (!Loaded[i])
                {
                    Loaded[i] = true;
                    var texture = Resources.Load<Texture2D>("FieldYarn/ball_" + i);
                    if (texture != null)
                    {
                        Sprites[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                    }
                }
                sprite = Sprites[i];
                return sprite != null;
            }
            return false;
        }

        private static bool Matches(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.005f && Mathf.Abs(a.g - b.g) < 0.005f && Mathf.Abs(a.b - b.b) < 0.005f;
    }
}
