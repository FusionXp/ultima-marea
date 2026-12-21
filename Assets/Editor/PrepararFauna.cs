using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static class PrepararFauna
{
    const string carpeta = "Assets/Resources/Fauna";

    [MenuItem("Ultima Marea/Preparar fauna")]
    public static void Preparar()
    {
        Material blanco = Hacer("GaviotaBlanco", "pluma_blanca.png", null, 0.25f, 5f);
        Material gris = Hacer("GaviotaGris", "pluma_gris.png", null, 0.25f, 5f);
        Material negro = Simple("GaviotaNegro", new Color(0.03f, 0.03f, 0.03f), 0.6f);
        Material pico = Simple("GaviotaPico", new Color(0.95f, 0.7f, 0.1f), 0.5f);
        Material rojo = Hacer("CangrejoRojo", "caparazon.png", "caparazon_nor.png", 0.55f, 9f);
        Material claro = Hacer("CangrejoClaro", "cangrejo_claro.png", "caparazon_nor.png", 0.45f, 9f);
        Material ojo = Simple("CangrejoOjo", new Color(0.01f, 0.01f, 0.01f), 0.9f);
        Remapear(carpeta + "/gaviota.fbx", new string[] { "GaviotaBlanco", "GaviotaGris", "GaviotaNegro", "GaviotaPico" }, new Material[] { blanco, gris, negro, pico });
        Remapear(carpeta + "/cangrejo.fbx", new string[] { "CangrejoRojo", "CangrejoClaro", "CangrejoOjo" }, new Material[] { rojo, claro, ojo });
        AssetDatabase.SaveAssets();
        Debug.Log("FAUNA lista");
    }

    static Material Hacer(string nombre, string color, string normal, float liso, float escala)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        TextureImporter ti = AssetImporter.GetAtPath(carpeta + "/Texturas/" + normal) as TextureImporter;
        if (ti != null && ti.textureType != TextureImporterType.NormalMap)
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.SaveAndReimport();
        }
        m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + "/Texturas/" + color));
        if (normal != null)
        {
            m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + "/Texturas/" + normal));
            m.SetFloat("_NormalScale", 0.8f);
        }
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_UVBase", 5f);
        m.SetFloat("_TexWorldScale", escala);
        HDMaterial.ValidateMaterial(m);
        return Vegetacion.GuardarMat(m, carpeta + "/Mat_" + nombre + ".mat");
    }

    static Material Simple(string nombre, Color c, float liso)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        HDMaterial.ValidateMaterial(m);
        return Vegetacion.GuardarMat(m, carpeta + "/Mat_" + nombre + ".mat");
    }

    static void Remapear(string fbx, string[] nombres, Material[] mats)
    {
        ModelImporter mi = AssetImporter.GetAtPath(fbx) as ModelImporter;
        if (mi == null)
        {
            Debug.Log("FAUNA falta " + fbx);
            return;
        }
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        for (int i = 0; i < nombres.Length; i++)
        {
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), nombres[i]), mats[i]);
        }
        mi.SaveAndReimport();
        Debug.Log("FAUNA remapeado " + fbx);
    }
}
