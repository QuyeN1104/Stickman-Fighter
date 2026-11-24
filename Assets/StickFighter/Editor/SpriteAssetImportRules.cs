using UnityEditor;
using UnityEngine;

namespace StickFighter.Editor
{
    public sealed class SpriteAssetImportRules : AssetPostprocessor
    {
        private const string UiSpritesRoot = "Assets/StickFighter/Content/Sprites/UI/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(UiSpritesRoot, System.StringComparison.Ordinal)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.filterMode = FilterMode.Bilinear;
            importer.maxTextureSize = 256;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
        }
    }
}
