using System;
using UnityEditor;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Toda la música entra igual: comprimida y sin cargarse sola. El MusicManager carga cada pista antes de programarla, así que en
    /// memoria solo están la que suena, la que viene y los jingles.
    public class MusicImportRules : AssetPostprocessor
    {
        /// En PC y Android, Vorbis cerca de los 25 MB que pide docs/musica.md.
        public const float Quality = 0.3f;
        /// En la Web, AAC a 96 kbps: es lo mínimo que da Unity, también para un clip mono.
        public const float WebQuality = 0f;

        /// Súbelo al cambiar algo de aquí: Unity vuelve a importar la música que ya está.
        public override uint GetVersion() => 3;

        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(MusicGenerator.Folder, StringComparison.Ordinal)) return;
            var importer = (AudioImporter)assetImporter;
            importer.loadInBackground = true;
            // Según la plataforma activa, porque Unity no aplica desde aquí los ajustes propios de cada una. selectedBuildTarget hace que
            // la música se vuelva a importar al cambiarla.
            var web = context.selectedBuildTarget == BuildTarget.WebGL;
            var settings = importer.defaultSampleSettings;
            // En la Web, un clip comprimido suena con la etiqueta de audio del navegador: ni parte a la hora programada ni une bien el
            // loop. Descomprimido usa el reloj del audio, aunque ocupa más memoria (Chrome ya lo hace siempre).
            settings.loadType = web ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = web ? AudioCompressionFormat.AAC : AudioCompressionFormat.Vorbis;
            settings.quality = web ? WebQuality : Quality;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = false;
            importer.defaultSampleSettings = settings;
        }
    }
}
