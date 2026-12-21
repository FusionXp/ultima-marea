using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public static class PrepararCabina
{
    const string carpeta = "Assets/Resources/Cabina";
    const string texturas = "Assets/Resources/Cabina/Texturas";

    [MenuItem("Ultima Marea/Preparar cabina")]
    public static void Preparar()
    {
        AjustarTexturas();
        Dictionary<string, Material> mats = new Dictionary<string, Material>();
        string[] maderas = { "wood_floor_deck", "old_planks_02", "dark_wooden_planks", "worn_planks", "weathered_planks", "rusty_metal_02", "cliff_side" };
        foreach (string n in maderas)
        {
            mats[n] = MaterialPBR(n);
        }
        mats["Vidrio"] = Vidrio();
        mats["Laton"] = Simple("Laton", new Color(0.78f, 0.56f, 0.26f), 0.72f, 1f);
        mats["PinturaBlanca"] = Simple("PinturaBlanca", new Color(0.78f, 0.77f, 0.72f), 0.35f, 0f);
        mats["Cuerda"] = Simple("Cuerda", new Color(0.5f, 0.41f, 0.28f), 0.1f, 0f);
        mats["Cojin"] = Simple("Cojin", new Color(0.18f, 0.22f, 0.3f), 0.15f, 0f);
        mats["Radio"] = Simple("Radio", new Color(0.08f, 0.09f, 0.08f), 0.45f, 0.3f);
        mats["Pantalla"] = Emisivo("Pantalla", new Color(0.2f, 1f, 0.5f), 40f);
        mats["Llama"] = Emisivo("Llama", new Color(1f, 0.6f, 0.25f), 3000f);
        mats["OlaAgua"] = Agua();
        mats["OlaEspuma"] = Espuma();
        mats["Rio"] = Rio();
        mats["Carta"] = Papel("Carta", "carta_nautica.png");
        mats["Boceto"] = Papel("Boceto", "boceto_cuaderno.png");
        mats["Nombre"] = Calcomania("Nombre", "nombre_gaviota.png");
        mats["CascoPintado"] = CascoPintado();
        mats["Impermeable"] = Simple("Impermeable", new Color(0.85f, 0.6f, 0.05f), 0.55f, 0f);
        mats["Extintor"] = Simple("Extintor", new Color(0.55f, 0.04f, 0.03f), 0.6f, 0f);
        mats["Red"] = Simple("Red", new Color(0.22f, 0.25f, 0.18f), 0.1f, 0f);
        mats["LuzRoja"] = Emisivo("LuzRoja", new Color(1f, 0.05f, 0.02f), 600f);
        mats["LuzVerde"] = Emisivo("LuzVerde", new Color(0.05f, 1f, 0.2f), 600f);
        mats["LuzBlanca"] = Emisivo("LuzBlanca", new Color(1f, 0.95f, 0.8f), 800f);
        mats["Charco"] = Charco();
        mats["Botella"] = Simple("Botella", new Color(0.06f, 0.2f, 0.08f), 0.9f, 0f);

        Hacer(carpeta + "/gaviota_cabina.fbx", carpeta + "/GaviotaCabina.prefab", mats);
        Hacer(carpeta + "/ola_gigante.fbx", carpeta + "/OlaGigante.prefab", mats);
        AssetDatabase.SaveAssets();
        Debug.Log("CABINA lista");
    }

    static void AjustarTexturas()
    {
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
            if ((ruta.Contains("_mask") || ruta.Contains("espuma")) && ti.sRGBTexture)
            {
                ti.sRGBTexture = false;
                cambio = true;
            }
            int tam = ruta.Contains("casco") ? 4096 : 2048;
            if (ti.maxTextureSize != tam)
            {
                ti.maxTextureSize = tam;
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
        ti.maxTextureSize = 2048;
        ti.SaveAndReimport();
        return Cargar(nombre + "_mask.png");
    }

    static Material Guardar(Material m, string nombre)
    {
        string ruta = carpeta + "/Mat_" + nombre + ".mat";
        HDMaterial.ValidateMaterial(m);
        return Vegetacion.GuardarMat(m, ruta);
    }

    static Material MaterialPBR(string n)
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

    static Material CascoPintado()
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetTexture("_BaseColorMap", Cargar("casco_pintado.png"));
        m.SetColor("_BaseColor", Color.white);
        Texture2D nor = Cargar("casco_pintado_nor.png");
        if (nor != null)
        {
            m.SetTexture("_NormalMap", nor);
            m.SetFloat("_NormalScale", 1.4f);
        }
        m.SetFloat("_Smoothness", 0.22f);
        m.enableInstancing = true;
        return Guardar(m, "CascoPintado");
    }

    static Material Simple(string n, Color c, float liso, float metal)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", liso);
        m.SetFloat("_Metallic", metal);
        return Guardar(m, n);
    }

    static Material Emisivo(string n, Color c, float fuerza)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", c * 0.3f);
        m.SetColor("_EmissiveColor", c * fuerza);
        m.SetColor("_EmissiveColorLDR", c);
        m.SetFloat("_EmissiveIntensity", fuerza);
        m.EnableKeyword("_EMISSIVE_COLOR_MAP");
        return Guardar(m, n);
    }

    static Material Papel(string n, string textura)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetTexture("_BaseColorMap", Cargar(textura));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.15f);
        m.SetFloat("_DoubleSidedEnable", 1f);
        return Guardar(m, n);
    }

    static Material Calcomania(string n, string textura)
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetTexture("_BaseColorMap", Cargar(textura));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Smoothness", 0.3f);
        m.SetFloat("_AlphaCutoffEnable", 1f);
        m.SetFloat("_AlphaCutoff", 0.35f);
        m.EnableKeyword("_ALPHATEST_ON");
        return Guardar(m, n);
    }

    static Material Charco()
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", new Color(0.04f, 0.06f, 0.06f, 0.45f));
        m.SetFloat("_Smoothness", 0.97f);
        m.SetTexture("_NormalMap", Cargar("ola_nor.png"));
        m.SetFloat("_NormalScale", 0.4f);
        m.SetTextureScale("_BaseColorMap", new Vector2(2f, 2f));
        Transparente(m);
        return Guardar(m, "Charco");
    }

    static void Transparente(Material m)
    {
        m.SetFloat("_SurfaceType", 1f);
        m.SetFloat("_BlendMode", 0f);
        m.SetFloat("_AlphaCutoffEnable", 0f);
        m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1f);
        m.SetFloat("_DoubleSidedEnable", 1f);
        m.SetFloat("_DoubleSidedNormalMode", 1f);
        m.renderQueue = 3000;
    }

    static Material Vidrio()
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", new Color(0.6f, 0.68f, 0.72f, 0.05f));
        m.SetFloat("_Smoothness", 0.85f);
        m.SetTexture("_NormalMap", Cargar("lluvia_vidrio_nor.png"));
        m.SetFloat("_NormalScale", 0.7f);
        m.SetTextureScale("_BaseColorMap", new Vector2(4f, 4f));
        Transparente(m);
        return Guardar(m, "Vidrio");
    }

    static Material Agua()
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", new Color(0.03f, 0.1f, 0.11f, 1f));
        m.SetFloat("_Smoothness", 0.93f);
        m.SetColor("_EmissiveColor", new Color(0.02f, 0.06f, 0.07f) * 30f);
        m.SetTexture("_NormalMap", Cargar("ola_nor.png"));
        m.SetFloat("_NormalScale", 1.3f);
        m.SetTextureScale("_BaseColorMap", new Vector2(0.15f, 0.15f));
        m.SetFloat("_DoubleSidedEnable", 1f);
        m.SetFloat("_DoubleSidedNormalMode", 1f);
        return Guardar(m, "OlaAgua");
    }

    static Material Rio()
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", new Color(0.03f, 0.12f, 0.12f, 1f));
        m.SetFloat("_Smoothness", 0.96f);
        m.SetTexture("_NormalMap", Cargar("ola_nor.png"));
        m.SetFloat("_NormalScale", 0.6f);
        m.SetTextureScale("_BaseColorMap", new Vector2(1f, 1f));
        return Guardar(m, "Rio");
    }

    static Material Espuma()
    {
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", new Color(0.62f, 0.68f, 0.68f, 1f));
        m.SetFloat("_Smoothness", 0.55f);
        m.SetColor("_EmissiveColor", new Color(0.5f, 0.6f, 0.65f) * 25f);
        m.SetTexture("_NormalMap", Cargar("ola_nor.png"));
        m.SetFloat("_NormalScale", 2f);
        m.SetTextureScale("_BaseColorMap", new Vector2(0.3f, 0.3f));
        m.SetFloat("_DoubleSidedEnable", 1f);
        m.SetFloat("_DoubleSidedNormalMode", 1f);
        return Guardar(m, "OlaEspuma");
    }

    static void Hacer(string fbx, string prefab, Dictionary<string, Material> mats)
    {
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (modelo == null)
        {
            Debug.Log("CABINA falta " + fbx);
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
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        PrefabUtility.SaveAsPrefabAsset(copia, prefab);
        Object.DestroyImmediate(copia);
        Debug.Log("CABINA prefab " + prefab + " materiales=" + cambiados);
    }
}
