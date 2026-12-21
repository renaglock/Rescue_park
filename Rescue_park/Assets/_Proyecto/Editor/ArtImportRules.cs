using System;
using UnityEditor;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

namespace RescueRanch.EditorTools
{
    /// Todo lo que entra a Arte/, PNG o .aseprite, queda como pide la guía de pixel art del GDD: 16 PPU, Point y sin
    /// compresión ni mipmaps. Corre en cada importación, así que también deshace lo que se cambie a mano en el Inspector.
    public class ArtImportRules : AssetPostprocessor
    {
        /// La carpeta del arte del juego.
        public const string ArtFolder = "Assets/_Proyecto/Arte/";

        /// Píxeles por unidad: una casilla de 16 px mide 1 unidad.
        public const int PixelsPerUnit = 16;

        private static bool IsArt(string path) => path.StartsWith(ArtFolder, StringComparison.Ordinal);

        private void OnPreprocessTexture()
        {
            if (!IsArt(assetPath)) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
        }

        // El importador de Aseprite se marca como cambiado con cada asignación: solo se toca lo que no cumple.
        private void OnPreprocessAsset()
        {
            if (!IsArt(assetPath) || !(assetImporter is AsepriteImporter importer)) return;
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)) importer.spritePixelsPerUnit = PixelsPerUnit;
            if (importer.filterMode != FilterMode.Point) importer.filterMode = FilterMode.Point;
            if (importer.mipmapEnabled) importer.mipmapEnabled = false;
            var settings = importer.GetImporterPlatformSettings(BuildTarget.NoTarget);
            if (settings.textureCompression == TextureImporterCompression.Uncompressed) return;
            settings.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SetImporterPlatformSettings(settings);
        }
    }
}
