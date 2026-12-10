#nullable enable

using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Нейтральные материалы поля; отсутствие PNG сохраняет штатные процедурные рисунки.</summary>
    internal static class FieldCraftArt
    {
        private static Sprite? _stitch;
        private static Sprite? _nest;
        private static bool _stitchLoaded;
        private static bool _nestLoaded;

        internal static Sprite? Stitch => Load("stitch", ref _stitch, ref _stitchLoaded);
        internal static Sprite? Nest => Load("nest", ref _nest, ref _nestLoaded, new Vector4(64f, 48f, 64f, 54f));

        /// <summary>Создаёт целый спрайт без доступа к пикселям и без требований к Sprite importer.</summary>
        private static Sprite? Load(string name, ref Sprite? sprite, ref bool loaded, Vector4 border = default)
        {
            if (!loaded)
            {
                loaded = true;
                var texture = Resources.Load<Texture2D>("FieldCraft/" + name);
                if (texture != null)
                {
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
                }
            }
            return sprite;
        }
    }
}
