using UnityEditor;
using UnityEngine;

namespace Cennet.EditorTools
{
    /// <summary>Import rules for the textures of the 3D world, by name.</summary>
    public class RealImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("Resources/Real/Tex")) return; var t = (TextureImporter)assetImporter; string n = System.IO.Path.GetFileNameWithoutExtension(assetPath); bool data = n.EndsWith("_nor") || n.EndsWith("_rough") || n.StartsWith("lm_") || n == "hair_atlas", lm = n.StartsWith("lm_");
            t.textureType = TextureImporterType.Default; t.sRGBTexture = !data; t.mipmapEnabled = !lm; t.wrapMode = lm || n == "eye" || n == "pages" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.anisoLevel = lm ? 1 : 8; t.maxTextureSize = 2048; t.textureCompression = lm ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; t.alphaIsTransparency = false; t.npotScale = TextureImporterNPOTScale.None;
            if (n == "hair_atlas" || n == "lash" || n.StartsWith("fern") || n.StartsWith("jacaranda_tree_leaves")) { t.mipMapsPreserveCoverage = true; t.alphaTestReferenceValue = .45f; }
        }
    }
}
