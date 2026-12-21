using System;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Toda la música entra igual: Vorbis (AAC en Web), comprimida en memoria y sin cargarse sola. El MusicManager carga cada
    /// pista antes de programarla, así que en memoria solo está la que suena y la que viene.
    public class MusicImportRules : AssetPostprocessor
    {
        /// Con esto las 26 partituras caben en la meta de peso de docs/musica.md.
        public const float Quality = 0.3f;

        /// Súbelo al cambiar algo de aquí: Unity vuelve a importar la música que ya está.
        public override uint GetVersion() => 1;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(MusicGenerator.Folder, StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = true;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = Quality;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
