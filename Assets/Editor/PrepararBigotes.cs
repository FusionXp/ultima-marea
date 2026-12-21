using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class PrepararBigotes
{
    const string carpeta = "Assets/Resources/Personaje/Bigotes";
    const string origen = "Assets/Realistic Cat Demo/Prefabs/HDRP/HD/Cat_05.prefab";

    [MenuItem("Ultima Marea/Preparar Bigotes")]
    public static void Preparar()
    {
        string rutaTextura = carpeta + "/bigotes_albedo.png";
        TextureImporter ti = AssetImporter.GetAtPath(rutaTextura) as TextureImporter;
        if (ti != null)
        {
            ti.sRGBTexture = true;
            ti.maxTextureSize = 4096;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }
        Texture2D textura = AssetDatabase.LoadAssetAtPath<Texture2D>(rutaTextura);

        string destino = carpeta + "/BigotesGato.prefab";
        AssetDatabase.DeleteAsset(destino);
        AssetDatabase.CopyAsset(origen, destino);

        Dictionary<Material, Material> copias = new Dictionary<Material, Material>();
        GameObject raiz = PrefabUtility.LoadPrefabContents(destino);
        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (m == null || !m.HasProperty("_BaseMap"))
                {
                    continue;
                }
                if (!copias.ContainsKey(m))
                {
                    string ruta = carpeta + "/Bigotes_" + m.name + ".mat";
                    Material nuevo = new Material(m);
                    nuevo.SetTexture("_BaseMap", textura);
                    copias[m] = Vegetacion.GuardarMat(nuevo, ruta);
                }
                mats[i] = copias[m];
            }
            r.sharedMaterials = mats;
        }
        Animator a = raiz.GetComponentInChildren<Animator>();
        if (a != null)
        {
            a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        }
        foreach (MonoBehaviour mb in raiz.GetComponentsInChildren<MonoBehaviour>(true))
        {
            Debug.Log("BIGOTES script " + mb.GetType().Name);
        }
        PrefabUtility.SaveAsPrefabAsset(raiz, destino);
        PrefabUtility.UnloadPrefabContents(raiz);
        AssetDatabase.SaveAssets();
        Debug.Log("BIGOTES listo materiales=" + copias.Count);
    }
}
