using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class Vegetacion : AssetPostprocessor
{
    const string destino = "Assets/Resources/Vegetacion";

    void OnPreprocessModel()
    {
        if (assetPath.Contains("/PH/") || assetPath.Contains("/Palmeras/"))
        {
            ModelImporter m = (ModelImporter)assetImporter;
            m.materialImportMode = assetPath.Contains("/PH/") ? ModelImporterMaterialImportMode.ImportViaMaterialDescription : ModelImporterMaterialImportMode.None;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            m.isReadable = true;
        }
        if (assetPath.Contains("/Fauna/") || assetPath.Contains("/Cabina/") || assetPath.Contains("/Modelos/") || assetPath.Contains("/Faro/"))
        {
            ModelImporter m = (ModelImporter)assetImporter;
            m.isReadable = true;
        }
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.Contains("/PH/") && !assetPath.Contains("/Vegetacion/"))
        {
            return;
        }
        TextureImporter t = (TextureImporter)assetImporter;
        t.maxTextureSize = 2048;
        t.anisoLevel = 4;
        if (assetPath.Contains("_nor"))
        {
            t.textureType = TextureImporterType.NormalMap;
        }
        if (assetPath.Contains("_mask"))
        {
            t.sRGBTexture = false;
        }
        if (assetPath.Contains("_color"))
        {
            t.alphaIsTransparency = true;
            t.mipMapsPreserveCoverage = true;
            t.alphaTestReferenceValue = 0.4f;
        }
    }

    [MenuItem("Ultima Marea/Preparar props")]
    public static void PrepararProps()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Props"))
        {
            AssetDatabase.CreateFolder("Assets", "Props");
        }
        foreach (string n in new string[] { "cofre", "hacha" })
        {
            string viejo = "Assets/Resources/Modelos/" + n + ".fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(viejo) != null)
            {
                AssetDatabase.DeleteAsset("Assets/Props/" + n + ".fbx");
                Debug.Log("PROPS mover " + n + " " + AssetDatabase.MoveAsset(viejo, "Assets/Props/" + n + ".fbx"));
            }
        }
        HacerProp("Assets/Props/cofre.fbx", "Assets/Resources/Modelos/Cofre.prefab", "Veg_treasure_chest");
        HacerProp("Assets/Props/hacha.fbx", "Assets/Resources/Modelos/Hacha.prefab", "Veg_hatchet");
        AssetDatabase.SaveAssets();
        Debug.Log("PROPS listos");
    }

    static void HacerProp(string fbx, string prefab, string material)
    {
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        Material m = AssetDatabase.LoadAssetAtPath<Material>(destino + "/" + material + ".mat");
        if (modelo == null || m == null)
        {
            Debug.Log("PROPS falta " + fbx + " o " + material);
            return;
        }
        GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        PrefabUtility.UnpackPrefabInstance(copia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                mats[i] = m;
            }
            r.sharedMaterials = mats;
        }
        PrefabUtility.SaveAsPrefabAsset(copia, prefab);
        Object.DestroyImmediate(copia);
        Debug.Log("PROPS " + prefab);
    }

    [MenuItem("Ultima Marea/Preparar arboles")]
    public static void PrepararArboles()
    {
        if (!Directory.Exists("Assets/Arboles"))
        {
            Debug.Log("ARBOLES no hay carpeta");
            return;
        }
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Arboles"))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Arboles");
        }
        int hechos = 0;
        foreach (string f in Directory.GetFiles("Assets/Arboles", "*.fbx"))
        {
            string ruta = f.Replace("\\", "/");
            string nombre = Path.GetFileNameWithoutExtension(ruta);
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (modelo == null)
            {
                continue;
            }
            Material hojas = AssetDatabase.LoadAssetAtPath<Material>(destino + "/Veg_" + nombre + "_leaves.mat");
            Material ramas = AssetDatabase.LoadAssetAtPath<Material>(destino + "/Veg_" + nombre + "_branches.mat");
            if (ramas == null)
            {
                ramas = AssetDatabase.LoadAssetAtPath<Material>(destino + "/Veg_" + nombre + "_branch.mat");
            }
            Material tronco = AssetDatabase.LoadAssetAtPath<Material>(destino + "/Veg_" + nombre + ".mat");
            GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            PrefabUtility.UnpackPrefabInstance(copia, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            List<Renderer> lod0 = new List<Renderer>();
            List<Renderer> lod1 = new List<Renderer>();
            foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
            {
                Material m = tronco;
                if (r.name.Contains("_hojas"))
                {
                    m = hojas;
                }
                if (r.name.Contains("_ramas"))
                {
                    m = ramas;
                }
                Material[] mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
                if (r.name.EndsWith("LOD1"))
                {
                    lod1.Add(r);
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                else
                {
                    lod0.Add(r);
                }
            }
            LODGroup grupo = copia.GetComponent<LODGroup>();
            if (grupo == null)
            {
                grupo = copia.AddComponent<LODGroup>();
            }
            LOD[] lods = new LOD[2];
            lods[0] = new LOD(0.12f, lod0.ToArray());
            lods[1] = new LOD(0.004f, lod1.ToArray());
            grupo.SetLODs(lods);
            grupo.RecalculateBounds();
            PrefabUtility.SaveAsPrefabAsset(copia, "Assets/Resources/Arboles/" + nombre + ".prefab");
            Object.DestroyImmediate(copia);
            Debug.Log("ARBOL " + nombre + " lod0=" + lod0.Count + " lod1=" + lod1.Count + " hojas=" + (hojas != null) + " ramas=" + (ramas != null) + " tronco=" + (tronco != null));
            hechos++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log("ARBOLES listos " + hechos);
        ArreglarHojas();
    }

    [MenuItem("Ultima Marea/Arreglar hojas")]
    public static void ArreglarHojas()
    {
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Resources" }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            string nombre = Path.GetFileNameWithoutExtension(ruta).ToLower();
            bool hoja = nombre.Contains("leaves") || nombre.Contains("leaf") || nombre.Contains("hojas") || nombre.Contains("grass") || nombre.Contains("fern") || nombre.Contains("shrub") || nombre.Contains("calathea") || nombre.Contains("anthurium") || nombre.Contains("sorrel");
            if (!hoja)
            {
                continue;
            }
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (m == null)
            {
                continue;
            }
            if (m.HasProperty("_AlphaCutoff"))
            {
                m.SetFloat("_AlphaCutoff", 0.4f);
                EditorUtility.SetDirty(m);
            }
            Texture t = m.HasProperty("_BaseColorMap") ? m.GetTexture("_BaseColorMap") : null;
            if (t == null)
            {
                continue;
            }
            TextureImporter ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) as TextureImporter;
            if (ti != null && (!ti.mipMapsPreserveCoverage || ti.alphaTestReferenceValue != 0.4f))
            {
                ti.mipMapsPreserveCoverage = true;
                ti.alphaTestReferenceValue = 0.4f;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
                n++;
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("HOJAS arregladas " + n);
    }

    [MenuItem("Ultima Marea/Preparar vegetacion")]
    public static void Preparar()
    {
        if (!AssetDatabase.IsValidFolder(destino))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Vegetacion");
        }
        int hechos = 0;
        if (Directory.Exists("Assets/PH"))
        {
            foreach (string carpeta in Directory.GetDirectories("Assets/PH"))
            {
                if (PrepararPH(carpeta.Replace("\\", "/")))
                {
                    hechos++;
                }
            }
        }
        hechos += PrepararPalmeras();
        hechos += PrepararModelos();
        AssetDatabase.SaveAssets();
        Debug.Log("VEGETACION lista: " + hechos);
    }

    static Texture2D Leer(string ruta)
    {
        if (!File.Exists(ruta))
        {
            return null;
        }
        Texture2D t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        t.LoadImage(File.ReadAllBytes(ruta));
        Texture2D copia = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        copia.SetPixels32(t.GetPixels32());
        copia.Apply();
        return copia;
    }

    static Texture2D Guardar(Texture2D t, string ruta)
    {
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Material MaterialSet(string carpeta, string nombre, string set)
    {
        string baseN = set == "" ? nombre : nombre + "_" + set;
        Texture2D difuso = Leer(carpeta + "/" + baseN + "_diff.jpg");
        if (difuso == null)
        {
            return null;
        }
        Texture2D alfa = Leer(carpeta + "/" + baseN + "_alpha.png");
        Texture2D arm = Leer(carpeta + "/" + baseN + "_arm.jpg");
        bool vidrio = set.Contains("glass");
        bool llama = set.Contains("flame");

        Color32[] c = difuso.GetPixels32();
        if (alfa != null)
        {
            if (alfa.width != difuso.width)
            {
                alfa = Escalar(alfa, difuso.width, difuso.height);
            }
            Color32[] a = alfa.GetPixels32();
            for (int i = 0; i < c.Length; i++)
            {
                c[i].a = a[i].r;
            }
        }
        difuso.SetPixels32(c);
        Texture2D color = Guardar(difuso, carpeta + "/" + baseN + "_color.png");

        Texture2D mascara = null;
        if (arm != null)
        {
            Color32[] m = arm.GetPixels32();
            for (int i = 0; i < m.Length; i++)
            {
                byte ao = m[i].r;
                byte rugoso = m[i].g;
                byte metal = m[i].b;
                m[i] = new Color32(metal, ao, 0, (byte)(255 - rugoso));
            }
            arm.SetPixels32(m);
            mascara = Guardar(arm, carpeta + "/" + baseN + "_mask.png");
        }
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(carpeta + "/" + baseN + "_nor.jpg");

        Material mat = new Material(Shader.Find("HDRP/Lit"));
        mat.SetTexture("_BaseColorMap", color);
        mat.SetColor("_BaseColor", Color.white);
        if (normal != null)
        {
            mat.SetTexture("_NormalMap", normal);
            mat.SetFloat("_NormalScale", 1f);
        }
        if (mascara != null)
        {
            mat.SetTexture("_MaskMap", mascara);
            mat.SetFloat("_SmoothnessRemapMin", 0f);
            mat.SetFloat("_SmoothnessRemapMax", vidrio ? 1f : 0.6f);
            mat.SetFloat("_AORemapMin", 0f);
            mat.SetFloat("_AORemapMax", 1f);
            mat.SetFloat("_MetallicRemapMin", 0f);
            mat.SetFloat("_MetallicRemapMax", 1f);
        }
        if (vidrio)
        {
            mat.SetFloat("_SurfaceType", 1f);
            mat.SetFloat("_BlendMode", 0f);
            mat.SetFloat("_DoubleSidedEnable", 1f);
            mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.35f));
            mat.renderQueue = 3000;
        }
        else if (alfa != null)
        {
            mat.SetFloat("_AlphaCutoffEnable", 1f);
            mat.SetFloat("_AlphaCutoff", 0.45f);
            mat.SetFloat("_DoubleSidedEnable", 1f);
            mat.SetFloat("_DoubleSidedNormalMode", 0f);
        }
        if (llama)
        {
            mat.SetColor("_EmissiveColor", new Color(1f, 0.6f, 0.25f) * 800f);
            mat.SetTexture("_EmissiveColorMap", color);
        }
        mat.enableInstancing = true;
        HDMaterial.ValidateMaterial(mat);
        return GuardarMat(mat, destino + "/Veg_" + baseN + ".mat");
    }

    static Texture2D Escalar(Texture2D t, int ancho, int alto)
    {
        RenderTexture rt = RenderTexture.GetTemporary(ancho, alto, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(t, rt);
        RenderTexture antes = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D r = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        r.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
        r.Apply();
        RenderTexture.active = antes;
        RenderTexture.ReleaseTemporary(rt);
        return r;
    }

    static bool PrepararPH(string carpeta)
    {
        string nombre = Path.GetFileName(carpeta);
        string fbx = carpeta + "/" + nombre + ".fbx";
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (modelo == null)
        {
            Debug.Log("VEGETACION falta " + fbx);
            return false;
        }
        System.Collections.Generic.Dictionary<string, Material> sets = new System.Collections.Generic.Dictionary<string, Material>();
        foreach (string f in Directory.GetFiles(carpeta, "*_diff.jpg"))
        {
            string archivo = Path.GetFileNameWithoutExtension(f);
            string resto = archivo.Substring(0, archivo.Length - 5);
            string set = resto.Length > nombre.Length ? resto.Substring(nombre.Length + 1) : "";
            Material m = MaterialSet(carpeta, nombre, set);
            if (m != null)
            {
                sets[set] = m;
            }
        }
        if (sets.Count == 0)
        {
            Debug.Log("VEGETACION sin texturas " + nombre);
            return false;
        }
        Material primero = null;
        foreach (Material m in sets.Values)
        {
            if (primero == null)
            {
                primero = m;
            }
        }
        if (sets.ContainsKey(""))
        {
            primero = sets[""];
        }

        GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        int triangulos = 0;
        foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                Material viejo = r.sharedMaterials[i];
                string n = viejo != null ? viejo.name.ToLower() : "";
                Material elegido = primero;
                foreach (var par in sets)
                {
                    if (par.Key != "" && n.Contains(par.Key.ToLower()))
                    {
                        elegido = par.Value;
                    }
                }
                if (elegido == primero && n.Contains("branch"))
                {
                    foreach (var par in sets)
                    {
                        if (par.Key.Contains("branch"))
                        {
                            elegido = par.Value;
                        }
                    }
                }
                mats[i] = elegido;
            }
            r.sharedMaterials = mats;
            MeshFilter mf = r.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                triangulos = triangulos + mf.sharedMesh.triangles.Length / 3;
            }
        }
        PrefabUtility.SaveAsPrefabAsset(copia, destino + "/" + nombre + ".prefab");
        Object.DestroyImmediate(copia);
        Debug.Log("VEGETACION " + nombre + " sets=" + sets.Count + " tris=" + triangulos);
        return true;
    }

    public static Material GuardarMat(Material m, string ruta)
    {
        Material viejo = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (viejo == null)
        {
            AssetDatabase.CreateAsset(m, ruta);
            return m;
        }
        viejo.shader = m.shader;
        viejo.CopyPropertiesFromMaterial(m);
        viejo.shaderKeywords = m.shaderKeywords;
        viejo.renderQueue = m.renderQueue;
        viejo.enableInstancing = m.enableInstancing;
        HDMaterial.ValidateMaterial(viejo);
        EditorUtility.SetDirty(viejo);
        return viejo;
    }

    static Material Mat(string nombre, Color color, float brillo)
    {
        string ruta = destino + "/" + nombre + ".mat";
        Material m = new Material(Shader.Find("HDRP/Lit"));
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", brillo);
        m.enableInstancing = true;
        return GuardarMat(m, ruta);
    }

    static Texture2D TexturaHoja()
    {
        int ancho = 64;
        int alto = 256;
        Texture2D t = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        Color basee = new Color(0.55f, 0.62f, 0.22f);
        Color medio = new Color(0.24f, 0.45f, 0.12f);
        Color punta = new Color(0.42f, 0.42f, 0.16f);
        for (int y = 0; y < alto; y++)
        {
            float v = y / (float)(alto - 1);
            Color c = v < 0.35f ? Color.Lerp(basee, medio, v / 0.35f) : Color.Lerp(medio, punta, Mathf.Pow((v - 0.35f) / 0.65f, 2.5f));
            for (int x = 0; x < ancho; x++)
            {
                float u = x / (float)(ancho - 1);
                float centro = 1f - Mathf.Abs(u - 0.5f) * 2f;
                float nervio = Mathf.Pow(centro, 18f) * 0.25f;
                float vetas = Mathf.PerlinNoise(u * 40f, v * 3f) * 0.12f - 0.06f;
                Color final = c * (0.85f + centro * 0.15f + vetas) + new Color(nervio, nervio, nervio * 0.5f);
                final.a = 1f;
                t.SetPixel(x, y, final);
            }
        }
        t.Apply();
        return Guardar(t, destino + "/hoja_palma_color.png");
    }

    static Texture2D TexturaRayas()
    {
        Texture2D t = new Texture2D(256, 128, TextureFormat.RGBA32, false);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                float u = x / 255f;
                float v = y / 127f;
                float raya = Mathf.Sin(u * 50f + Mathf.PerlinNoise(u * 6f, v * 4f) * 6f);
                raya = Mathf.SmoothStep(0.55f, 0.95f, raya);
                float pelo = Mathf.PerlinNoise(u * 120f, v * 60f) * 0.12f;
                Color c = Color.Lerp(new Color(0.95f, 0.58f, 0.25f), new Color(0.62f, 0.3f, 0.09f), raya) * (0.94f + pelo);
                c.a = 1f;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Guardar(t, destino + "/gato_color.png");
    }

    static Texture2D TexturaHojaAncha()
    {
        int tam = 128;
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float u = x / (float)(tam - 1) - 0.5f;
                float v = y / (float)(tam - 1);
                float ancho = 0.5f * Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.8f));
                bool dentro = Mathf.Abs(u) < ancho * 0.95f && v > 0.02f;
                float nervio = Mathf.Abs(u) < 0.015f ? 0.15f : 0f;
                float vena = Mathf.Abs(Mathf.Sin((v * 14f - Mathf.Abs(u) * 10f))) < 0.12f ? 0.06f : 0f;
                Color c = Color.Lerp(new Color(0.12f, 0.3f, 0.07f), new Color(0.3f, 0.5f, 0.12f), v * 0.6f + Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.4f);
                c = c + new Color(nervio + vena, nervio + vena, nervio * 0.5f);
                c.a = dentro ? 1f : 0f;
                t.SetPixel(x, y, c);
            }
        }
        t.Apply();
        return Guardar(t, destino + "/hoja_selva_color.png");
    }

    static Material Emisivo(string nombre, Color color)
    {
        Material m = Mat(nombre, Color.black, 0.6f);
        m.SetColor("_EmissiveColor", color);
        m.SetFloat("_EmissiveExposureWeight", 0.4f);
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    static int PrepararModelos()
    {
        if (!Directory.Exists("Assets/Resources/Modelos"))
        {
            return 0;
        }
        System.Collections.Generic.Dictionary<string, Material> mapa = new System.Collections.Generic.Dictionary<string, Material>();
        mapa["Casco"] = Mat("Barco_Casco", new Color(0.82f, 0.82f, 0.78f), 0.5f);
        mapa["Franja"] = Mat("Barco_Franja", new Color(0.45f, 0.05f, 0.04f), 0.45f);
        mapa["Madera"] = Mat("Barco_Madera", new Color(0.38f, 0.26f, 0.15f), 0.25f);
        mapa["Cabina"] = Mat("Barco_Cabina", new Color(0.75f, 0.74f, 0.7f), 0.4f);
        mapa["Ventana"] = Emisivo("Barco_Luz", new Color(6f, 4.2f, 2.2f));
        mapa["Metal"] = Mat("Barco_Metal", new Color(0.3f, 0.3f, 0.32f), 0.6f);
        mapa["Salvavidas"] = Mat("Barco_Salvavidas", new Color(0.9f, 0.35f, 0.05f), 0.3f);

        Material naranja = Mat("Gato_Naranja", Color.white, 0.3f);
        naranja.SetTexture("_BaseColorMap", TexturaRayas());
        HDMaterial.ValidateMaterial(naranja);
        mapa["Gato_Naranja"] = naranja;
        mapa["Gato_Blanco"] = Mat("Gato_Blanco", new Color(0.93f, 0.9f, 0.84f), 0.3f);
        mapa["Gato_Ojo"] = Mat("Gato_Ojo", new Color(0.55f, 0.75f, 0.15f), 0.95f);
        mapa["Gato_Nariz"] = Mat("Gato_Nariz", new Color(0.85f, 0.45f, 0.5f), 0.6f);

        Material tronco = Mat("Arbol_Tronco", Color.white, 0.15f);
        Texture2D corteza = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Texturas/arbol_diff.jpg");
        Texture2D cortezaN = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Texturas/arbol_nor.jpg");
        tronco.SetTexture("_BaseColorMap", corteza);
        tronco.SetTexture("_NormalMap", cortezaN);
        HDMaterial.ValidateMaterial(tronco);
        mapa["Arbol_Tronco"] = tronco;
        Material hojas = Mat("Arbol_Hojas", Color.white, 0.35f);
        hojas.SetTexture("_BaseColorMap", TexturaHojaAncha());
        hojas.SetFloat("_AlphaCutoffEnable", 1f);
        hojas.SetFloat("_AlphaCutoff", 0.5f);
        hojas.SetFloat("_DoubleSidedEnable", 1f);
        hojas.SetFloat("_DoubleSidedNormalMode", 1f);
        HDMaterial.ValidateMaterial(hojas);
        mapa["Arbol_Hojas"] = hojas;

        int n = 0;
        foreach (string f in Directory.GetFiles("Assets/Resources/Modelos", "*.fbx"))
        {
            string ruta = f.Replace("\\", "/");
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (modelo == null)
            {
                continue;
            }
            GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null)
                    {
                        continue;
                    }
                    string nombre = mats[i].name.Replace(" (Instance)", "");
                    foreach (string clave in mapa.Keys)
                    {
                        if (nombre.StartsWith(clave))
                        {
                            mats[i] = mapa[clave];
                        }
                    }
                }
                r.sharedMaterials = mats;
            }
            PrefabUtility.SaveAsPrefabAsset(copia, destino + "/" + Path.GetFileNameWithoutExtension(ruta) + ".prefab");
            Object.DestroyImmediate(copia);
            n++;
        }
        return n;
    }

    static int PrepararPalmeras()
    {
        if (!Directory.Exists("Assets/Resources/Palmeras"))
        {
            return 0;
        }
        Material tronco = Mat("Palma_Tronco", new Color(0.75f, 0.68f, 0.6f), 0.1f);
        Texture2D corteza = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Texturas/palma_diff.jpg");
        Texture2D cortezaN = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Texturas/palma_nor.jpg");
        if (corteza != null)
        {
            tronco.SetTexture("_BaseColorMap", corteza);
            tronco.SetColor("_BaseColor", Color.white);
        }
        if (cortezaN != null)
        {
            tronco.SetTexture("_NormalMap", cortezaN);
            tronco.SetFloat("_NormalScale", 1.3f);
        }
        HDMaterial.ValidateMaterial(tronco);

        Material hojas = Mat("Palma_Hojas", Color.white, 0.35f);
        hojas.SetTexture("_BaseColorMap", TexturaHoja());
        hojas.SetFloat("_DoubleSidedEnable", 1f);
        hojas.SetFloat("_DoubleSidedNormalMode", 1f);
        HDMaterial.ValidateMaterial(hojas);

        Material coco = Mat("Palma_Coco", new Color(0.35f, 0.32f, 0.14f), 0.25f);
        HDMaterial.ValidateMaterial(coco);

        int n = 0;
        foreach (string f in Directory.GetFiles("Assets/Resources/Palmeras", "*.fbx"))
        {
            string ruta = f.Replace("\\", "/");
            GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
            foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
            {
                Material[] mats = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = i == 0 ? tronco : (i == 1 ? hojas : coco);
                }
                r.sharedMaterials = mats;
            }
            PrefabUtility.SaveAsPrefabAsset(copia, destino + "/" + Path.GetFileNameWithoutExtension(ruta) + ".prefab");
            Object.DestroyImmediate(copia);
            n++;
        }
        return n;
    }
}
