using System.Collections.Generic;
using UnityEngine;

public static class Materiales
{
    static Material baseLit;
    static Material baseBrillante;
    static Material baseParticula;
    static Material baseParticulaAlfa;
    static Material baseTransparente;
    static Texture2D texturaParticula;
    static Dictionary<string, Material> guardados = new Dictionary<string, Material>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        baseLit = null;
        baseBrillante = null;
        baseParticula = null;
        baseParticulaAlfa = null;
        baseTransparente = null;
        baseRecorte = null;
        texturaParticula = null;
        guardados.Clear();
    }

    static Material Guardar(string clave, Material m)
    {
        m.hideFlags = HideFlags.DontUnloadUnusedAsset;
        guardados[clave] = m;
        return m;
    }

    static Material Buscar(string clave)
    {
        Material m;
        if (guardados.TryGetValue(clave, out m) && m != null)
        {
            return m;
        }
        return null;
    }

    static void Cargar()
    {
        if (baseLit != null && baseBrillante != null && baseParticula != null && baseTransparente != null)
        {
            return;
        }
        baseLit = Resources.Load<Material>("Materiales/BaseLit");
        baseBrillante = Resources.Load<Material>("Materiales/BaseUnlit");
        baseParticula = Resources.Load<Material>("Materiales/BaseParticula");
        baseParticulaAlfa = Resources.Load<Material>("Materiales/BaseParticulaAlfa");
        baseTransparente = Resources.Load<Material>("Materiales/BaseTransparente");

        if (baseLit == null)
        {
            baseLit = new Material(Shader.Find("HDRP/Lit"));
        }
        if (baseBrillante == null)
        {
            baseBrillante = new Material(baseLit);
        }
        if (baseParticula == null)
        {
            baseParticula = new Material(Shader.Find("UltimaMarea/Particula"));
        }
        if (baseParticulaAlfa == null)
        {
            baseParticulaAlfa = new Material(baseParticula);
        }
        if (baseTransparente == null)
        {
            baseTransparente = new Material(baseLit);
        }
    }

    public static Material Mate(Color color, float brillo = 0.15f)
    {
        Cargar();
        string clave = "L" + color.ToString() + brillo;
        Material viejo = Buscar(clave);
        if (viejo != null)
        {
            return viejo;
        }
        Material m = new Material(baseLit);
        m.name = "Mate " + clave;
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", brillo);
        m.enableInstancing = true;
        return Guardar(clave, m);
    }

    public static void DobleCara(Material m)
    {
        m.SetFloat("_DoubleSidedEnable", 1f);
        m.SetFloat("_CullMode", 0f);
        m.SetFloat("_CullModeForward", 0f);
        m.SetFloat("_DoubleSidedNormalMode", 1f);
        m.EnableKeyword("_DOUBLESIDED_ON");
        m.doubleSidedGI = true;
    }

    public static Material Brillante(Color color)
    {
        Cargar();
        string clave = "U" + color.ToString();
        Material viejo = Buscar(clave);
        if (viejo != null)
        {
            return viejo;
        }
        Material m = new Material(baseBrillante);
        m.name = "Brillante " + clave;
        m.SetColor("_BaseColor", Color.black);
        m.SetColor("_EmissiveColor", color * 1.5f);
        return Guardar(clave, m);
    }

    static Material baseRecorte;

    public static Material Recorte(Color color)
    {
        Cargar();
        if (baseRecorte == null)
        {
            baseRecorte = Resources.Load<Material>("Materiales/BaseRecorte");
        }
        if (baseRecorte == null)
        {
            baseRecorte = baseLit;
        }
        Material m = new Material(baseRecorte);
        m.SetColor("_BaseColor", color);
        m.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return m;
    }

    public static Material Transparente(Color color)
    {
        Cargar();
        Material m = new Material(baseTransparente);
        m.SetColor("_BaseColor", color);
        return m;
    }

    static void CrearTextura()
    {
        if (texturaParticula != null)
        {
            return;
        }
        int tam = 64;
        texturaParticula = new Texture2D(tam, tam);
        texturaParticula.hideFlags = HideFlags.DontUnloadUnusedAsset;
        for (int x = 0; x < tam; x++)
        {
            for (int y = 0; y < tam; y++)
            {
                float dx = (x - tam / 2f) / (tam / 2f);
                float dy = (y - tam / 2f) / (tam / 2f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d);
                a = a * a;
                texturaParticula.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        texturaParticula.Apply();
    }

    public static Material Particula(Color color)
    {
        Cargar();
        CrearTextura();
        Material m = new Material(baseParticula);
        m.SetColor("_BaseColor", color);
        m.SetTexture("_BaseMap", texturaParticula);
        return m;
    }

    public static Material ParticulaAlfa()
    {
        Cargar();
        CrearTextura();
        Material m = new Material(baseParticulaAlfa);
        m.SetTexture("_BaseMap", texturaParticula);
        return m;
    }
}
