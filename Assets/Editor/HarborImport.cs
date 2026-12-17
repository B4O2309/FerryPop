using UnityEditor;
using UnityEngine;

namespace FerryPop.Editor
{
    // Preserve UV positions. Only the pieces repeatedly reduced to small sizes need mips.
    sealed class HarborImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Resources/Art/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.npotScale = TextureImporterNPOTScale.None;
            t.alphaIsTransparency = true;
            string file = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            bool small = file == "Pod" || file == "Fender";
            bool large = file == "Engine" || file == "Vent" || file == "Tower";
            bool tile = file == "Fleet" || small || large;
            t.mipmapEnabled = tile;
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = tile ? FilterMode.Trilinear : FilterMode.Bilinear;
            t.maxTextureSize = file == "Balloon" ? 128 : small ? 512 : large ? 1024 : 2048;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/Resources/Audio/")) return;
            var a = (AudioImporter)assetImporter;
            var s = a.defaultSampleSettings;
            s.loadType = AudioClipLoadType.DecompressOnLoad;
            s.preloadAudioData = true;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = 0.75f;
            a.defaultSampleSettings = s;
        }
    }
}
