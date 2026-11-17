#if UNITY_EDITOR
using UnityEditor;

/// <summary>Воспроизводимые настройки двух экспортов шкатулки и её карт.</summary>
internal sealed class ChestImport : AssetPostprocessor
{
    private const string Folder = "Assets/Resources/Chest/";

    private void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(Folder) || !assetPath.EndsWith(".fbx")) { return; }
        var model = (ModelImporter)assetImporter;
        var reward = assetPath.StartsWith(Folder + "Rewards/");
        model.animationType = reward ? ModelImporterAnimationType.None : ModelImporterAnimationType.Generic;
        model.importAnimation = !reward;
        model.importCameras = false;
        model.importLights = false;
        model.materialImportMode = ModelImporterMaterialImportMode.None;
        if (reward) { return; }
        var clips = model.defaultClipAnimations;
        foreach (var clip in clips) { clip.loopTime = false; }
        if (clips.Length > 0) { model.clipAnimations = clips; }
    }

    private void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(Folder + "Textures/") && !assetPath.StartsWith(Folder + "Rewards/Textures/")) { return; }
        var texture = (TextureImporter)assetImporter;
        if (assetPath.EndsWith("_normal.png"))
        {
            texture.textureType = TextureImporterType.NormalMap;
            texture.sRGBTexture = false;
        }
        else
        {
            texture.sRGBTexture = !assetPath.EndsWith("_orm.png");
        }
    }
}
#endif
