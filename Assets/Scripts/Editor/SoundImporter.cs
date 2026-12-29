using UnityEditor;
using UnityEngine;

namespace EmberHook.Editor
{
    /// <summary>Import settings for everything in Assets/Audio.</summary>
    internal sealed class SoundImporter : AssetPostprocessor
    {
        /// <summary>Raise it when the settings below change, so Unity imports all audio again.</summary>
        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Audio/")) return;

            var importer = (AudioImporter)assetImporter;
            bool song = assetPath.StartsWith("Assets/Audio/Music/");
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            // Songs stay packed in memory. Streaming would not let four layers start on the same sample.
            settings.loadType = song ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = song ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.7f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false; // the short sounds are mono already
            importer.loadInBackground = false;
        }
    }
}
