using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ControladorGato
{
    const string clips = "Assets/Realistic Cat Demo/Cats/Cat_05/Animations/";
    const string ruta = "Assets/Resources/Personaje/Bigotes/GatoFluido.controller";

    [MenuItem("Ultima Marea/Controlador gato")]
    public static void Crear()
    {
        AssetDatabase.DeleteAsset(ruta);
        AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        ctrl.AddParameter("Vel", AnimatorControllerParameterType.Float);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        BlendTree arbol;
        AnimatorState loco = ctrl.CreateBlendTreeInController("Locomocion", out arbol, 0);
        arbol.blendType = BlendTreeType.Simple1D;
        arbol.blendParameter = "Vel";
        arbol.useAutomaticThresholds = false;
        arbol.AddChild(Clip("Idle"), 0f);
        arbol.AddChild(Clip("Walk"), 1.1f);
        arbol.AddChild(Clip("Run"), 4.2f);
        ChildMotion[] hijos = arbol.children;
        hijos[1].timeScale = 1f;
        hijos[2].timeScale = 1f;
        arbol.children = hijos;
        sm.defaultState = loco;

        string[] sueltos = { "Idle", "Walk", "Run", "Sitting_Idle", "Jump", "Attack_L", "Attack_R", "Get_Hit", "Dying" };
        foreach (string n in sueltos)
        {
            AnimatorState st = sm.AddState(n);
            st.motion = Clip(n);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("GATO controlador listo " + ruta);
    }

    static AnimationClip Clip(string n)
    {
        AnimationClip c = AssetDatabase.LoadAssetAtPath<AnimationClip>(clips + n + ".anim");
        if (c == null)
        {
            Debug.Log("GATO falta clip " + n);
        }
        return c;
    }
}
