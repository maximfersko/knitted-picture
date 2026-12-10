#nullable enable

using KnittedPicture.Core;
using UnityEngine;

namespace KnittedPicture.Game
{
    /// <summary>Материалы коллекционных мотков, отрендеренные с одной модели и камерой.</summary>
    internal static class CollectionYarnArt
    {
        private static readonly Sprite?[] Sprites = new Sprite?[YarnCatalog.All.Length];
        private static readonly bool[] Loaded = new bool[YarnCatalog.All.Length];

        internal static bool TryGet(int yarnId, out Sprite? sprite)
        {
            sprite = null;
            if (yarnId < 0 || yarnId >= Sprites.Length) { return false; }
            if (!Loaded[yarnId])
            {
                Loaded[yarnId] = true;
                var texture = Resources.Load<Texture2D>("CollectionYarn/yarn_" + yarnId);
                if (texture != null)
                {
                    texture.wrapMode = TextureWrapMode.Clamp;
                    Sprites[yarnId] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
                }
            }
            sprite = Sprites[yarnId];
            return sprite != null;
        }
    }
}
