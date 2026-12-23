#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Undertow.Editor
{
    /// <summary>
    /// Import rules for the game's generated assets: albedo maps are sRGB with mips and anisotropy, "_n" maps are
    /// normal maps, UI images stay uncompressed, audio is streamed or decompressed by length.
    /// ConfigureAllProjectAssets (build step 1) re-applies the rules to everything and bakes the HDRP materials.
    /// </summary>
    public sealed class UndertowAssetImportQuality : AssetPostprocessor
    {
        public const string TextureRoot = "Assets/_Project/Resources/Undertow/Textures/";
        public const string UiRoot = "Assets/_Project/Resources/Undertow/UI/";
        public const string WritingRoot = "Assets/_Project/Resources/Undertow/Writing/";
        public const string AudioRoot = "Assets/_Project/Resources/Undertow/Audio/";
        public const string EffectsRoot = "Assets/_Project/Resources/Undertow/Effects/";

        void OnPreprocessTexture()
        {
            var importer = (TextureImporter)assetImporter;
            if (assetPath.StartsWith(TextureRoot))
            {
                string file = Path.GetFileNameWithoutExtension(assetPath);
                bool mask = file.EndsWith("_m");
                bool normal = file.EndsWith("_n");
                bool drawing = file.StartsWith("drawing") || file == "portrait_a" || file == "familytree_a";
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal && !mask;
                importer.mipmapEnabled = true;
                importer.streamingMipmaps = true;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = normal ? 4 : 8;
                importer.wrapMode = drawing ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.isReadable = false;
                importer.alphaSource = mask || file == "foam_a" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            }
            else if (assetPath.StartsWith(WritingRoot))
            {
                // world lettering: "w_" files are white strokes on black and their brightness becomes the opacity,
                // so only the strokes are drawn on the wall; "p_" files are ordinary printed sheets
                bool sheet = Path.GetFileNameWithoutExtension(assetPath).StartsWith("p_");
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.streamingMipmaps = false;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.isReadable = false;
                importer.alphaSource = sheet ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromGrayScale;
                importer.alphaIsTransparency = !sheet;
            }
            else if (assetPath.StartsWith(EffectsRoot))
            {
                // tiling effect sheets (rain streaks): white on black, the brightness becomes the opacity
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = true;
                importer.streamingMipmaps = false;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 4;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.isReadable = false;
                importer.alphaSource = TextureImporterAlphaSource.FromGrayScale;
                importer.alphaIsTransparency = true;
            }
            else if (assetPath.StartsWith(UiRoot))
            {
                // full-resolution, uncompressed screen art (key art, logo, menu up to 4K); the ensign is cloth in the
                // world, so it gets mips and anisotropy to stay crisp and steady at a distance
                bool world = Path.GetFileNameWithoutExtension(assetPath).StartsWith("ensign_");
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = world;
                importer.maxTextureSize = 4096;
                importer.filterMode = world ? FilterMode.Trilinear : FilterMode.Bilinear;
                importer.anisoLevel = world ? 8 : 1;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.alphaIsTransparency = true;
            }
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(AudioRoot)) return;
            var importer = (AudioImporter)assetImporter;
            string file = Path.GetFileNameWithoutExtension(assetPath);
            bool longClip = file.StartsWith("amb_") || file.StartsWith("mus_") || file.StartsWith("lead_");
            // spoken lines (vo_<line>_<language>, 560+ of them): kept compressed and decoded while they play, so a
            // whole playthrough's worth of voices costs a few MB of memory instead of tens (2 GB machines)
            bool speech = file.StartsWith("vo_") && !file.StartsWith("vo_hum_");
            var s = importer.defaultSampleSettings;
            s.loadType = longClip ? AudioClipLoadType.Streaming : (speech ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad);
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = longClip || speech ? 0.6f : 0.75f;
            s.preloadAudioData = !longClip;
            importer.defaultSampleSettings = s;
            importer.loadInBackground = longClip;
            importer.forceToMono = false;
        }

        [MenuItem("Undertow/Configure Texture Importers and Bake Materials")]
        public static void ConfigureAllProjectAssets()
        {
            int n = 0;
            foreach (var root in new[] { TextureRoot, UiRoot, WritingRoot, AudioRoot, EffectsRoot })
            {
                if (!Directory.Exists(root)) continue;
                foreach (var path in Directory.GetFiles(root))
                {
                    if (path.EndsWith(".meta")) continue;
                    AssetDatabase.ImportAsset(path.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);
                    n++;
                }
            }
            int mats = UndertowProjectSetup.BakeMaterials();
            Debug.Log("[Undertow] re-imported " + n + " assets, baked " + mats + " HDRP materials.");
        }
    }
}
#endif
