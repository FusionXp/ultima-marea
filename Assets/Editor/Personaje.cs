using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using System.IO;

public class Personaje : AssetPostprocessor
{
    const string carpeta = "Assets/Resources/Personaje";

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(carpeta))
        {
            return;
        }
        ModelImporter m = (ModelImporter)assetImporter;
        m.animationType = ModelImporterAnimationType.Human;
        m.importAnimation = !assetPath.EndsWith("Remy.fbx") && !assetPath.EndsWith("Nico.fbx");
    }

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(carpeta))
        {
            return;
        }
        TextureImporter t = (TextureImporter)assetImporter;
        if (assetPath.Contains("_Normal"))
        {
            t.textureType = TextureImporterType.NormalMap;
        }
        if (assetPath.Contains("_mask"))
        {
            t.sRGBTexture = false;
        }
    }

    static Texture2D Leer(string ruta)
    {
        if (!File.Exists(ruta))
        {
            return null;
        }
        Texture2D t = new Texture2D(2, 2);
        t.LoadImage(File.ReadAllBytes(ruta));
        Texture2D c = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        c.SetPixels32(t.GetPixels32());
        c.Apply();
        return c;
    }

    static Texture2D Guardar(Texture2D t, string ruta)
    {
        File.WriteAllBytes(ruta, t.EncodeToPNG());
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(ruta);
    }

    static Material Material(string parte)
    {
        string tex = carpeta + "/Texturas/Remy_" + parte;
        Texture2D color = Leer(tex + "_Diffuse.png");
        Texture2D opaco = Leer(tex + "_Opacity.png");
        Texture2D brillo = Leer(tex + "_Gloss.png");
        Material m = new Material(Shader.Find("HDRP/Lit"));
        if (color != null)
        {
            if (opaco != null && opaco.width == color.width)
            {
                Color32[] a = color.GetPixels32();
                Color32[] o = opaco.GetPixels32();
                for (int i = 0; i < a.Length; i++)
                {
                    a[i].a = o[i].r;
                }
                color.SetPixels32(a);
                m.SetFloat("_AlphaCutoffEnable", 1f);
                m.SetFloat("_AlphaCutoff", 0.35f);
                m.SetFloat("_DoubleSidedEnable", 1f);
            }
            m.SetTexture("_BaseColorMap", Guardar(color, tex + "_color.png"));
        }
        Texture2D normal = AssetDatabase.LoadAssetAtPath<Texture2D>(tex + "_Normal.png");
        if (normal != null)
        {
            m.SetTexture("_NormalMap", normal);
        }
        if (brillo != null)
        {
            Color32[] g = brillo.GetPixels32();
            for (int i = 0; i < g.Length; i++)
            {
                g[i] = new Color32(0, 255, 0, g[i].r);
            }
            brillo.SetPixels32(g);
            m.SetTexture("_MaskMap", Guardar(brillo, tex + "_mask.png"));
            m.SetFloat("_SmoothnessRemapMax", 0.6f);
        }
        AssetDatabase.CreateAsset(m, carpeta + "/Remy_" + parte + ".mat");
        HDMaterial.ValidateMaterial(m);
        return m;
    }

    [MenuItem("Ultima Marea/Materiales de Remy")]
    public static void MaterialesRemy()
    {
        string[] partes = { "Body", "Top", "Bottom", "Shoes", "Hair" };
        Dictionary<string, Material> mats = new Dictionary<string, Material>();
        foreach (string p in partes)
        {
            AssetDatabase.DeleteAsset(carpeta + "/Remy_" + p + ".mat");
            mats[p.ToLower()] = Material(p);
        }
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(carpeta + "/Remy.fbx");
        GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
        {
            Material[] lista = r.sharedMaterials;
            for (int i = 0; i < lista.Length; i++)
            {
                string n = (r.name + " " + (lista[i] != null ? lista[i].name : "")).ToLower();
                foreach (string clave in mats.Keys)
                {
                    if (n.Contains(clave) || (clave == "top" && n.Contains("tops")) || (clave == "bottom" && n.Contains("bottoms")))
                    {
                        lista[i] = mats[clave];
                    }
                }
                Debug.Log("REMY " + n);
            }
            r.sharedMaterials = lista;
        }
        PrefabUtility.SaveAsPrefabAsset(copia, carpeta + "/RemyListo.prefab");
        Object.DestroyImmediate(copia);
        AssetDatabase.SaveAssets();
        Debug.Log("REMY listo");
    }

    [MenuItem("Ultima Marea/Preparar Nico")]
    public static void PrepararNico()
    {
        string dir = carpeta + "/Nico";
        string fbx = dir + "/Nico.fbx";
        ModelImporter imp = (ModelImporter)AssetImporter.GetAtPath(fbx);
        if (imp == null)
        {
            Debug.Log("NICO falta fbx");
            return;
        }
        imp.ExtractTextures(dir + "/Texturas");
        AssetDatabase.Refresh();
        AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);

        Texture2D piel = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/nico_piel.png");
        GameObject modelo = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        GameObject copia = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        int n = 0;
        foreach (Renderer r in copia.GetComponentsInChildren<Renderer>())
        {
            Material[] lista = r.sharedMaterials;
            for (int i = 0; i < lista.Length; i++)
            {
                Material viejo = lista[i];
                string nombre = (r.name + " " + (viejo != null ? viejo.name : "")).ToLower();
                Texture colorT = null;
                Texture normalT = null;
                if (viejo != null)
                {
                    foreach (string prop in viejo.GetTexturePropertyNames())
                    {
                        Texture t = viejo.GetTexture(prop);
                        if (t == null)
                        {
                            continue;
                        }
                        string tn = t.name.ToLower();
                        if (tn.Contains("normal") || tn.Contains("_nm") || prop.ToLower().Contains("normal"))
                        {
                            normalT = t;
                        }
                        else if (colorT == null && !tn.Contains("spec") && !tn.Contains("rough"))
                        {
                            colorT = t;
                        }
                    }
                }
                Material m = new Material(Shader.Find("HDRP/Lit"));
                bool esPiel = r.name.ToLower() == "human";
                if (esPiel && piel != null)
                {
                    colorT = piel;
                }
                if (colorT == null)
                {
                    string[,] mapa = { { "tshirt", "elvware3" }, { "trouser", "shorttex1" }, { "eyebrow", "eyebrow010" }, { "eyelash", "eyelashes01" }, { "high-poly", "brown_eye" }, { "shoes", "runningshoes" }, { "short02", "short02_diffuse" } };
                    for (int k = 0; k < mapa.GetLength(0); k++)
                    {
                        if (nombre.Contains(mapa[k, 0]))
                        {
                            colorT = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/Texturas/" + mapa[k, 1] + ".png");
                            break;
                        }
                    }
                }
                if (colorT != null)
                {
                    m.SetTexture("_BaseColorMap", colorT);
                }
                if (normalT != null)
                {
                    m.SetTexture("_NormalMap", normalT);
                }
                m.SetFloat("_Smoothness", esPiel ? 0.45f : 0.25f);
                if (nombre.Contains("hair") || nombre.Contains("short0") || nombre.Contains("eyebrow") || nombre.Contains("eyelash"))
                {
                    m.SetFloat("_AlphaCutoffEnable", 1f);
                    m.SetFloat("_AlphaCutoff", 0.3f);
                    m.SetFloat("_DoubleSidedEnable", 1f);
                    if (nombre.Contains("hair") || nombre.Contains("short0"))
                    {
                        m.SetColor("_BaseColor", new Color(0.1f, 0.085f, 0.08f));
                    }
                }
                string ruta = dir + "/Nico_" + n + ".mat";
                AssetDatabase.DeleteAsset(ruta);
                AssetDatabase.CreateAsset(m, ruta);
                HDMaterial.ValidateMaterial(m);
                lista[i] = m;
                Debug.Log("NICO " + nombre + " -> " + (colorT != null ? colorT.name : "sin textura"));
                n++;
            }
            r.sharedMaterials = lista;
        }
        PrefabUtility.SaveAsPrefabAsset(copia, dir + "/NicoListo.prefab");
        Object.DestroyImmediate(copia);
        AssetDatabase.SaveAssets();
        Debug.Log("NICO listo");
    }

    void OnPreprocessAnimation()
    {
        if (!assetPath.StartsWith(carpeta))
        {
            return;
        }
        ModelImporter m = (ModelImporter)assetImporter;
        ModelImporterClipAnimation[] clips = m.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].loopTime = true;
            clips[i].lockRootRotation = true;
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = true;
            clips[i].keepOriginalOrientation = true;
            clips[i].keepOriginalPositionY = true;
            clips[i].keepOriginalPositionXZ = true;
        }
        m.clipAnimations = clips;
    }

    static AnimationClip Clip(string archivo)
    {
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(carpeta + "/" + archivo))
        {
            AnimationClip c = o as AnimationClip;
            if (c != null && !c.name.StartsWith("__preview"))
            {
                return c;
            }
        }
        Debug.Log("PERSONAJE falta clip " + archivo);
        return null;
    }

    [MenuItem("Ultima Marea/Preparar personaje")]
    public static void Preparar()
    {
        ModelImporter remy = (ModelImporter)AssetImporter.GetAtPath(carpeta + "/Remy.fbx");
        if (remy != null)
        {
            remy.ExtractTextures(carpeta + "/Texturas");
            AssetDatabase.Refresh();
            AssetDatabase.ImportAsset(carpeta + "/Remy.fbx", ImportAssetOptions.ForceUpdate);
        }
        string ruta = carpeta + "/Jugador.controller";
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        ctrl.AddParameter("Velocidad", AnimatorControllerParameterType.Float);
        AnimatorControllerLayer[] capas = ctrl.layers;
        capas[0].iKPass = true;
        ctrl.layers = capas;

        BlendTree arbol;
        ctrl.CreateBlendTreeInController("Movimiento", out arbol, 0);
        arbol.blendParameter = "Velocidad";
        arbol.useAutomaticThresholds = false;
        arbol.AddChild(Clip("Idle.fbx"), 0f);
        arbol.AddChild(Clip("Walking.fbx"), 1.6f);
        arbol.AddChild(Clip("Running.fbx"), 5f);
        AssetDatabase.SaveAssets();
        Debug.Log("PERSONAJE listo");
    }
}
