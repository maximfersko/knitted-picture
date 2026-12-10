#nullable enable

using UnityEditor;
using UnityEngine;

namespace KnittedPicture.Editor
{
    internal sealed class ItemIconImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/ItemIcons/", System.StringComparison.Ordinal) ||
                !assetPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)) { return; }
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = true;
            // Мипы и трилинейная фильтрация: без них предмет на 16–24 точках мерцает и рвётся.
            // Сжатие не включаем до замера памяти в Profiler: RGBA32 нужен для чтения пикселей и точной альфы.
            importer.mipmapEnabled = true;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
