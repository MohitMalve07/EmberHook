using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EmberHook.Editor
{
    /// <summary>
    /// Applies the Art Bible's sprite settings to everything in Assets/Art.
    /// Pivots and borders come from the manifest that the EmberHook generator writes.
    /// </summary>
    internal sealed class ArtImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/Art/";
        private const string ManifestPath = Folder + "art_manifest.json";

        [Serializable]
        private sealed class Manifest
        {
            public Item[] items;
        }

        [Serializable]
        private sealed class Item
        {
            public string file;
            public float pivotX;
            public float pivotY;
            public float[] border;
            public bool repeat;
        }

        private static Dictionary<string, Item> _items;
        private static DateTime _readAt;

        /// <summary>Raise it when the settings below change, so Unity imports all art again.</summary>
        public override uint GetVersion() => 2;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Folder)) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single; // one file per frame
            importer.spritePixelsPerUnit = PixelScreen.PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;

            context.DependsOnSourceAsset(ManifestPath);
            if (!Items().TryGetValue(assetPath.Substring(Folder.Length), out Item item)) return;
            importer.wrapMode = item.repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(item.pivotX, item.pivotY);
            settings.spriteBorder = new Vector4(item.border[0], item.border[1], item.border[2], item.border[3]);
            importer.SetTextureSettings(settings);
        }

        private static Dictionary<string, Item> Items()
        {
            DateTime written = File.GetLastWriteTimeUtc(ManifestPath);
            if (_items != null && _readAt == written) return _items;
            _items = new Dictionary<string, Item>();
            _readAt = written;
            if (!File.Exists(ManifestPath)) return _items;
            foreach (Item item in JsonUtility.FromJson<Manifest>(File.ReadAllText(ManifestPath)).items) _items[item.file] = item;
            return _items;
        }
    }
}
