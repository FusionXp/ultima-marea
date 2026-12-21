using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

[InitializeOnLoad]
public static class Constructor
{
    const string rutaHDRP = "Assets/Settings/HDRP_UltimaMarea.asset";

    static Constructor()
    {
        EditorApplication.delayCall += Revisar;
    }

    static void Revisar()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }
        if (!File.Exists(rutaHDRP))
        {
            PasarAHDRP();
        }
        if (!File.Exists("Assets/Scenes/Isla.unity"))
        {
            Construir();
        }
    }

    [MenuItem("Ultima Marea/Construir escena")]
    public static void Construir()
    {
        CrearMateriales();
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Juego").AddComponent<Juego>();
        EditorSceneManager.SaveScene(escena, "Assets/Scenes/Isla.unity");
        EditorBuildSettings.scenes = new EditorBuildSettingsScene[] { new EditorBuildSettingsScene("Assets/Scenes/Isla.unity", true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Ultima Marea/Pasar a HDRP")]
    public static void PasarAHDRP()
    {
        HDRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(rutaHDRP);
        if (asset == null)
        {
            asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(asset, rutaHDRP);
        }

        SerializedObject so = new SerializedObject(asset);
        Activar(so, "m_RenderPipelineSettings.supportWater", true);
        Activar(so, "m_RenderPipelineSettings.supportVolumetricClouds", true);
        Activar(so, "m_RenderPipelineSettings.supportVolumetrics", true);
        Activar(so, "m_RenderPipelineSettings.supportSSAO", true);
        Activar(so, "m_RenderPipelineSettings.supportSSR", true);
        Activar(so, "m_RenderPipelineSettings.supportSSGI", true);
        Activar(so, "m_RenderPipelineSettings.supportContactShadows", true);
        Activar(so, "m_RenderPipelineSettings.supportScreenSpaceShadows", true);
        Activar(so, "m_RenderPipelineSettings.supportTransparentBackface", true);
        Activar(so, "m_RenderPipelineSettings.supportTransparentDepthPrepass", true);
        Activar(so, "m_RenderPipelineSettings.supportTransparentDepthPostpass", true);
        Numero(so, "m_RenderPipelineSettings.hdShadowInitParams.maxDirectionalShadowMapResolution", 4096);
        Numero(so, "m_RenderPipelineSettings.hdShadowInitParams.directionalShadowsDepthBits", 32);
        Numero(so, "m_RenderPipelineSettings.waterSimulationResolution", 128);
        so.ApplyModifiedPropertiesWithoutUndo();

        GraphicsSettings.defaultRenderPipeline = asset;
        string[] niveles = QualitySettings.names;
        int actual = QualitySettings.GetQualityLevel();
        for (int i = 0; i < niveles.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = asset;
            QualitySettings.shadowDistance = 250f;
        }
        QualitySettings.SetQualityLevel(actual, false);
        PlayerSettings.colorSpace = ColorSpace.Linear;

        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();

        CrearMateriales();
        AssetDatabase.ImportAsset("Assets/Resources/Naturaleza", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        AssetDatabase.ImportAsset("Assets/Resources/Supervivencia", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive);
        Debug.Log("HDRP listo");
    }

    static void Activar(SerializedObject so, string ruta, bool valor)
    {
        SerializedProperty p = so.FindProperty(ruta);
        if (p == null)
        {
            Debug.Log("HDRP: no existe " + ruta);
            return;
        }
        p.boolValue = valor;
    }

    static void Numero(SerializedObject so, string ruta, int valor)
    {
        SerializedProperty p = so.FindProperty(ruta);
        if (p == null)
        {
            Debug.Log("HDRP: no existe " + ruta);
            return;
        }
        p.intValue = valor;
    }

    static Material CrearMaterial(string nombre, string shader)
    {
        string ruta = "Assets/Resources/Materiales/" + nombre + ".mat";
        AssetDatabase.DeleteAsset(ruta);
        Material m = new Material(Shader.Find(shader));
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    [MenuItem("Ultima Marea/Rehacer materiales")]
    public static void CrearMateriales()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Materiales"))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Materiales");
        }
        AssetDatabase.DeleteAsset("Assets/Resources/Materiales/Agua.mat");
        AssetDatabase.DeleteAsset("Assets/Resources/Materiales/Cielo.mat");
        AssetDatabase.DeleteAsset("Assets/Shaders/Agua.shader");

        Material lit = CrearMaterial("BaseLit", "HDRP/Lit");
        lit.enableInstancing = true;
        HDMaterial.ValidateMaterial(lit);

        Material brillo = CrearMaterial("BaseUnlit", "HDRP/Lit");
        brillo.SetColor("_BaseColor", Color.black);
        brillo.SetColor("_EmissiveColor", Color.white);
        brillo.SetFloat("_EmissiveExposureWeight", 0f);
        brillo.SetFloat("_Smoothness", 0f);
        HDMaterial.ValidateMaterial(brillo);

        Material transparente = CrearMaterial("BaseTransparente", "HDRP/Lit");
        HDMaterial.SetSurfaceType(transparente, true);
        transparente.SetFloat("_BlendMode", 0f);
        transparente.SetFloat("_SurfaceType", 1f);
        HDMaterial.ValidateMaterial(transparente);

        Material recorte = CrearMaterial("BaseRecorte", "HDRP/Lit");
        recorte.SetFloat("_AlphaCutoffEnable", 1f);
        recorte.SetFloat("_AlphaCutoff", 0.5f);
        recorte.SetFloat("_DoubleSidedEnable", 1f);
        recorte.SetFloat("_DoubleSidedNormalMode", 1f);
        recorte.enableInstancing = true;
        HDMaterial.ValidateMaterial(recorte);

        Material particula = CrearMaterial("BaseParticula", "UltimaMarea/Particula");
        particula.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        particula.SetFloat("_DstBlend", (float)BlendMode.One);
        particula.SetFloat("_Brillo", 2f);
        particula.renderQueue = 3100;

        Material alfa = CrearMaterial("BaseParticulaAlfa", "UltimaMarea/Particula");
        alfa.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        alfa.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        alfa.SetFloat("_Brillo", 1f);
        alfa.renderQueue = 3050;

        AssetDatabase.SaveAssets();
    }
}
