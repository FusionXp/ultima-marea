using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static class PrepararFaro
{
    const string carpeta = "Assets/Resources/Faro";
    const string texturas = "Assets/Resources/Faro/Texturas";

    [MenuItem("Ultima Marea/Preparar faro")]
    public static void Preparar()
    {
        Ajustar();
        Dictionary<string, Material> mats = new Dictionary<string, Material>();
        string[] pbr = { "white_plaster_rough_01", "red_plaster_weathered", "rusty_painted_metal", "metal_grate_rusty", "rustic_stone_wall", "weathered_planks", "river_small_rocks", "concrete_moss", "concrete_floor_damaged_01" };
        foreach (string n in pbr)
        {
            mats[n] = PBR(n);
        }
        mats["Vidrio"] = Transparente("Vidrio", new Color(0.75f, 0.85f, 0.9f, 0.12f), 0.95f);
        mats["Lente"] = Transparente("Lente", new Color(0.7f, 0.9f, 0.95f, 0.3f), 0.98f);
        mats["Lampara"] = Simple("Lampara", new Color(0.35f, 0.32f, 0.25f), 0.8f, 0.6f);
        mats["VentanaOscura"] = Simple("VentanaOscura", new Color(0.03f, 0.035f, 0.04f), 0.9f, 0f);
        Material letrero = new Material(Shader.Find("HDRP/Lit"));
        letrero.SetTexture("_BaseColorMap", Cargar("letrero_alcyone.png"));
        letrero.SetColor("_BaseColor", Color.white);
        letrero.SetFloat("_Smoothness", 0.2f);
        mats["Letrero"] = Guardar(letrero, "Letrero");

        Hacer(carpeta + "/faro.fbx", carpeta + "/Faro.prefab", mats);
        Hacer(carpeta + "/letrero.fbx", carpeta + "/Letrero.prefab", mats);
        AssetDatabase.SaveAssets();
        Debug.Log("FARO listo");
    }

    static void Ajustar()
    {
        if (!Directory.Exists(texturas))
        {
            return;
        }
        foreach (string f in Directory.GetFiles(texturas))
        {
            if (f.EndsWith(".meta"))
            {
                continue;
            }
            string ruta = f.Replace("\\", "/");
            TextureImporter ti = AssetImporter.GetAtPath(ruta) as TextureImporter;
            if (ti == null)
            {
                continue;
            }
            bool cambio = false;
            if (ruta.Contains("_nor") && ti.textureType != TextureImporterType.NormalMap)
            {
                ti.textureType = TextureImporterType.NormalMap;
                cambio = true;
            }
            if (ruta.Contains("_mask") && ti.sRGBTexture)
            {
                ti.sRGBTexture = false;
                cambio = true;
            }
            if (cambio)
            {
                ti.SaveAndReimport();
            }
        }
    }

    static Texture2D Cargar(string nombre)
    {
        return AssetDatabase.LoadAssetAtPath<Texture2D>(texturas + "/" + nombre);
    }

    static Texture2D Mascara(string nombre)
    {
        string destino = texturas + "/" + nombre + "_mask.png";
        if (File.Exists(destino))
        {
            return Cargar(nombre + "_mask.png");
        }
        string origen = texturas + "/" + nombre + "_arm.jpg";
        if (!File.Exists(origen))
        {
            return null;
        }
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(origen));
        Color32[] c = t.GetPixels32();
        for (int i = 0; i < c.Length; i++)
        {
            c[i] = new Color32(c[i].b, c[i].r, 0, (byte)(255 - c[i].g));
        }
        Texture2D m = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        m.SetPixels32(c);
        m.Apply();
        File.WriteAllBytes(destino, m.EncodeToPNG());
        AssetDatabase.ImportAsset(destino, ImportAssetOptions.ForceUpdate);
        TextureImporter ti = AssetImporter.GetAtPath(destino) as TextureImporter;
        ti.sRGBTexture = false;
        ti.SaveAndReimport();
        return Cargar(nombre + "_mask.png");
    }

    static Material Guardar(Material m, string nombre)
    {
        HDMaterial.ValidateMaterial(m);
        return Vegetacion.GuardarMat(m, carpeta + "/Mat_" + nombre + ".mat");
    }

    static Material PBR(string n)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetTexture("_BaseColorMap", Cargar(n + "_diff.jpg"));
        m.SetColor("_BaseColor", Color.white);
        Texture2D nor = Cargar(n + "_nor_gl.jpg");
        if (nor != null)
        {
            m.SetTexture("_NormalMap", nor);
            m.SetFloat("_NormalScale", 1.2f);
        }
        Texture2D mask = Mascara(n);
        if (mask != null)
        {
            m.SetTexture("_MaskMap", mask);
            m.SetFloat("_SmoothnessRemapMin", 0f);
            m.SetFloat("_SmoothnessRemapMax", 0.6f);
            m.SetFloat("_AORemapMin", 0f);
            m.SetFloat("_AORemapMax", 1f);
            m.SetFloat("_MetallicRemapMin", 0f);
            m.SetFloat("_MetallicRemapMax", 1f);
        }
        m.enableInstancing = true;
        return Guardar(m, n);
    }

    static Material Simple(string n, Color c, float liso, float metal)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", metal);
        return Guardar(m, n);
    }

    static Material Transparente(string n, Color c, float liso)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_SurfaceType", 1f);
        m.SetFloat("_BlendMode", 0f);
        m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1f);
        m.SetFloat("_DoubleSidedEnable", 1f);
        m.renderQueue = 3000;
        return Guardar(m, n);
    }

    static void Hacer(string fbx, string prefab, Dictionary<string, Material> mats)
    {
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (modelo == null)
        {
            Debug.Log("FARO falta " + fbx);
            return;
        }
        GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        PrefabUtility.UnpackPrefabInstance(copia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        int cambiados = 0;
        foreach (Renderer r in copia.GetComponentsInChildren<Renderer>(true))
        {
            Material[] lista = r.sharedMaterials;
            for (int i = 0; i < lista.Length; i++)
            {
                if (lista[i] == null)
                {
                    continue;
                }
                string nombre = lista[i].name.Replace(" (Instance)", "");
                foreach (KeyValuePair<string, Material> par in mats)
                {
                    if (nombre.StartsWith(par.Key))
                    {
                        lista[i] = par.Value;
                        cambiados++;
                    }
                }
            }
            r.sharedMaterials = lista;
            string rn = r.name;
            if (!rn.StartsWith("Vidrio") && !rn.StartsWith("Lente") && !rn.StartsWith("AroLente") && !rn.StartsWith("Lampara"))
            {
                MeshFilter mf = r.GetComponent<MeshFilter>();
                if (mf != null)
                {
                    MeshCollider mc = r.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }
        PrefabUtility.SaveAsPrefabAsset(copia, prefab);
        Object.DestroyImmediate(copia);
        Debug.Log("FARO prefab " + prefab + " materiales=" + cambiados);
    }
}
