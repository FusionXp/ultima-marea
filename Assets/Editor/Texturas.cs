using UnityEditor;
using UnityEngine;

public class Texturas : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/Texturas/"))
        {
            return;
        }
        TextureImporter t = (TextureImporter)assetImporter;
        t.maxTextureSize = 2048;
        t.mipmapEnabled = true;
        t.anisoLevel = 8;
        if (assetPath.Contains("_nor"))
        {
            t.textureType = TextureImporterType.NormalMap;
        }
        if (assetPath.Contains("_mask"))
        {
            t.sRGBTexture = false;
        }
    }
}
