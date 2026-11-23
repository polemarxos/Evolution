using UnityEditor;
using UnityEngine;

namespace Evolution.EditorTools
{
    /// <summary>Import settings for the downloaded art, so it looks right without any manual setup.</summary>
    public class ArtImport : AssetPostprocessor
    {
        const string Root = "Assets/Evolution/Resources/Art/";

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Root)) return;
            var mi = (ModelImporter)assetImporter;
            bool animated = assetPath.Contains("/Humans/") || assetPath.Contains("/Animals/") || assetPath.Contains("/Fish/");
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.isReadable = false;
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
                bool cutout = p.EndsWith(".png") && (p.Contains("leaf") || p.Contains("twig") || p.Contains("grass") || p.Contains("fern") || p.Contains("nettle") || p.Contains("weed") || p.Contains("shrub"));
                if (cutout)
                {
                    ti.alphaIsTransparency = true;
                    ti.mipMapsPreserveCoverage = true;     // keeps leaves from thinning out in the distance
                    ti.alphaTestReferenceValue = 0.4f;
                    ti.wrapMode = TextureWrapMode.Clamp;
                }
            }
            if (p.Contains("/ground/")) { ti.wrapMode = TextureWrapMode.Repeat; ti.anisoLevel = 8; }
        }
    }
}
