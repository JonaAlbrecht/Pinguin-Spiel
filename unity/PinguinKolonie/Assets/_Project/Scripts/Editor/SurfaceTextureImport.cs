using UnityEditor;
using UnityEngine;

namespace SFE.Game.EditorTools
{
    /// <summary>
    /// Import der gescannten Oberflächen (<c>Resources/Surfaces</c>, ADR-34): Die Regeln stehen hier und nicht in den
    /// .meta-Dateien, damit ein neues Bild ohne Handarbeit richtig ankommt (docs/04 Abschnitt 6.4).
    /// </summary>
    public sealed class SurfaceTextureImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Surfaces/")) return;
            var t = (TextureImporter)assetImporter;
            bool normal = assetPath.Contains("_Normal.");
            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal;
            // Glanz = Helligkeit der Struktur: Riefen sind dunkel und rau (ArtStyle.Surfaces.ApplyTo liest ihn aus dem Alpha-Kanal).
            t.alphaSource = normal ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromGrayScale;
            t.alphaIsTransparency = false;
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;
            t.mipmapEnabled = true;
            t.isReadable = false;
            t.maxTextureSize = 1024;
            t.textureCompression = normal ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed;
        }
    }
}
