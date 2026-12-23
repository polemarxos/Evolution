using UnityEditor;
using UnityEngine;

namespace Evolution.EditorTools
{
    /// <summary>Import settings for the downloaded art, so it looks right without any manual setup.</summary>
    public class ArtImport : AssetPostprocessor
    {
        const string Root = "Assets/Evolution/Resources/Art/";
        // bumping this makes Unity re-import the art with the current settings (e.g. readable human meshes)
        public override uint GetVersion() => 3;

        void OnPreprocessModel()
        {
            if (assetPath.StartsWith("Assets/Evolution/ArtSource/Anim/"))
            {
                // Animation libraries: only their clips are used (copied into Resources by AnimRetarget at build time).
                var ai = (ModelImporter)assetImporter;
                ai.animationType = ModelImporterAnimationType.Legacy;
                ai.importAnimation = true;
                ai.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
                ai.materialImportMode = ModelImporterMaterialImportMode.None;
                ai.importCameras = false; ai.importLights = false;
                return;
            }
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter;
            bool animated = assetPath.Contains("/Humans/") || assetPath.Contains("/Animals/") || assetPath.Contains("/Fish/");
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.isReadable = assetPath.Contains("/Humans/") || assetPath.Contains("/Animals/");     // people's eyebrows get expression shapes at run time; animals are rounded and furred from their mesh
            mi.importBlendShapes = false;
            mi.importNormals = ModelImporterNormals.Import;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (animated)
            {
                // Legacy animation: clips play straight from the model with no controller assets.
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
                mi.generateAnimations = ModelImporterGenerateAnimations.GenerateAnimations;
            }
            else
            {
                mi.animationType = ModelImporterAnimationType.None;
                mi.importAnimation = false;
            }
        }

        void OnPreprocessAnimation()
        {
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            if (clips == null || clips.Length == 0) return;
            foreach (var c in clips)
            {
                string n = c.name;
                bool once = n.Contains("Death") || n.Contains("Hit") || n.Contains("Jump") || n.Contains("Throw") || n.Contains("LayToIdle") ||
                            n.Contains("PickUp") || n.Contains("Interact") || n.Contains("Attack") || n.Contains("Punch") || n.Contains("Yes") || n.Contains("Out_Of_Water");
                c.loopTime = !once;
                c.wrapMode = once ? WrapMode.ClampForever : WrapMode.Loop;
            }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ti = (TextureImporter)assetImporter;
            string p = assetPath.ToLowerInvariant();
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 1024;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            if (p.Contains("_nor") || p.Contains("normal"))
            {
                ti.textureType = TextureImporterType.NormalMap;
            }
            else if (p.Contains("roughness"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                bool cutout = p.EndsWith(".png") && (p.Contains("leaf") || p.Contains("twig") || p.Contains("grass") || p.Contains("fern") || p.Contains("nettle") || p.Contains("weed") || p.Contains("shrub") || p.Contains("flower"));
                if (cutout)
                {
                    ti.alphaIsTransparency = true;
                    ti.mipMapsPreserveCoverage = true;     // keeps leaves from thinning out in the distance
                    ti.alphaTestReferenceValue = 0.4f;
                    ti.wrapMode = TextureWrapMode.Clamp;
                }
            }
            if (p.Contains("/ground/") || p.Contains("/building/") || p.Contains("/water/")) { ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 8; }
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Root)) return;
            var ai = (AudioImporter)assetImporter;
            string p = assetPath.ToLowerInvariant();
            var s = ai.defaultSampleSettings;
            bool music = p.Contains("music_");
            bool loop = p.Contains("amb_") || p.Contains("_loop");
            s.loadType = music ? AudioClipLoadType.Streaming : loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis;
            s.quality = music ? 0.6f : 0.7f;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !music && !loop;
            ai.loadInBackground = music;
        }
    }
}
