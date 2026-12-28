using UnityEditor;
using UnityEngine;

namespace EmberHook.Editor
{
    /// <summary>Applies the Art Bible's sprite settings to everything in Assets/Art.</summary>
    internal sealed class ArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Art/")) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single; // one file per frame
            importer.spritePixelsPerUnit = PixelScreen.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
        }
    }
}
