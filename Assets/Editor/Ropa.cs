using UnityEditor;
using UnityEngine;

public class Ropa
{
    [MenuItem("Ultima Marea/Ropa naufrago")]
    public static void Cambiar()
    {
        string dir = "Assets/Resources/Personaje/Nico";
        Texture2D camisa = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/Texturas/naufrago_camisa.png");
        Texture2D shortT = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/Texturas/naufrago_short.png");
        Texture2D zapatos = AssetDatabase.LoadAssetAtPath<Texture2D>(dir + "/Texturas/naufrago_zapatos.png");
        int cambiados = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new string[] { dir }))
        {
            string ruta = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            Texture t = m.GetTexture("_BaseColorMap");
            if (t == null)
            {
                continue;
            }
            string n = t.name.ToLower();
            Texture2D nueva = null;
            if (n.Contains("elvware") || n.Contains("naufrago_camisa"))
            {
                nueva = camisa;
                m.SetFloat("_Smoothness", 0.15f);
            }
            if (n.Contains("shorttex") || n.Contains("naufrago_short"))
            {
                nueva = shortT;
                m.SetFloat("_Smoothness", 0.12f);
            }
            if (n.Contains("runningshoes") || n.Contains("naufrago_zapatos"))
            {
                nueva = zapatos;
                m.SetFloat("_Smoothness", 0.1f);
            }
            if (nueva != null)
            {
                m.SetTexture("_BaseColorMap", nueva);
                m.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(m);
                cambiados++;
                Debug.Log("ROPA " + ruta + " -> " + nueva.name);
            }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("ROPA lista " + cambiados);
    }
}
