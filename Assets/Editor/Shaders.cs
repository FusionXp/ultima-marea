using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static class Shaders
{
    [MenuItem("Ultima Marea/Incluir shaders")]
    public static void Incluir()
    {
        string[] nombres = { "UltimaMarea/Particula" };
        SerializedObject ajustes = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset"));
        SerializedProperty lista = ajustes.FindProperty("m_AlwaysIncludedShaders");
        for (int i = lista.arraySize - 1; i >= 0; i--)
        {
            Shader viejo = lista.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
            if (viejo != null && (viejo.name.StartsWith("HDRP/") || viejo.name == "GUI/Text Shader"))
            {
                lista.DeleteArrayElementAtIndex(i);
                Debug.Log("SHADER quitado " + viejo.name);
            }
        }
        foreach (string nombre in nombres)
        {
            Shader s = Shader.Find(nombre);
            if (s == null)
            {
                Debug.Log("SHADER no encontrado " + nombre);
                continue;
            }
            bool esta = false;
            for (int i = 0; i < lista.arraySize; i++)
            {
                if (lista.GetArrayElementAtIndex(i).objectReferenceValue == s)
                {
                    esta = true;
                }
            }
            if (!esta)
            {
                lista.InsertArrayElementAtIndex(lista.arraySize);
                lista.GetArrayElementAtIndex(lista.arraySize - 1).objectReferenceValue = s;
            }
            Debug.Log("SHADER incluido " + nombre);
        }
        ajustes.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
    }
}
