using System.Collections.Generic;
using UnityEngine;

public static class Modelos
{
    static Dictionary<string, GameObject> guardados = new Dictionary<string, GameObject>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        guardados.Clear();
    }

    public static GameObject Cargar(string ruta)
    {
        if (guardados.ContainsKey(ruta) && guardados[ruta] != null)
        {
            return guardados[ruta];
        }
        GameObject g = Resources.Load<GameObject>(ruta);
        guardados[ruta] = g;
        if (g == null)
        {
            Debug.LogWarning("No se encontró el modelo " + ruta);
        }
        return g;
    }

    public static Bounds Limites(GameObject g)
    {
        Renderer[] rs = g.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0)
        {
            return new Bounds(g.transform.position, Vector3.one);
        }
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs)
        {
            b.Encapsulate(r.bounds);
        }
        return b;
    }

    public static GameObject Crear(string ruta, Transform padre, Vector3 pos, float altura, float giro)
    {
        GameObject prefab = Cargar(ruta);
        if (prefab == null)
        {
            return null;
        }
        GameObject g = Object.Instantiate(prefab, padre);
        g.name = ruta;
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, giro, 0);
        Bounds b = Limites(g);
        float h = Mathf.Max(0.0001f, b.size.y);
        g.transform.localScale = g.transform.localScale * (altura / h);
        b = Limites(g);
        g.transform.position = g.transform.position + new Vector3(0, pos.y - b.min.y, 0);
        Material respaldo = null;
        int barra = ruta.LastIndexOf('/');
        string nombre = barra >= 0 ? ruta.Substring(barra + 1) : ruta;
        respaldo = Resources.Load<Material>("Vegetacion/Veg_" + nombre);
        if (respaldo == null)
        {
            foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m != null && respaldo == null)
                    {
                        respaldo = m;
                    }
                }
            }
        }
        if (respaldo == null)
        {
            respaldo = Materiales.Mate(new Color(0.4f, 0.45f, 0.3f), 0.1f);
        }
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (mats[i] == null)
                {
                    mats[i] = respaldo;
                }
                mats[i] = Recolorear(mats[i]);
            }
            r.sharedMaterials = mats;
        }
        return g;
    }

    static Material Recolorear(Material m)
    {
        if (m == null)
        {
            return m;
        }
        string n = m.name.ToLower();
        if (n.StartsWith("veg_") || n.StartsWith("mat_") || n.StartsWith("nico") || n.StartsWith("bigotes"))
        {
            return m;
        }
        if (n.Contains("leafsdark"))
        {
            return Materiales.Mate(new Color(0.2f, 0.42f, 0.16f), 0.1f);
        }
        if (n.Contains("leaf"))
        {
            return Materiales.Mate(new Color(0.3f, 0.58f, 0.2f), 0.1f);
        }
        if (n.Contains("grass"))
        {
            return Materiales.Mate(new Color(0.38f, 0.64f, 0.24f), 0.05f);
        }
        if (n.Contains("bark") || n.Contains("wood"))
        {
            return Materiales.Mate(new Color(0.55f, 0.4f, 0.27f), 0.1f);
        }
        return m;
    }

    public static void ColisionDeMalla(GameObject g)
    {
        foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>())
        {
            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
        }
    }

    public static void ColisionConvexa(GameObject g)
    {
        foreach (MeshFilter mf in g.GetComponentsInChildren<MeshFilter>())
        {
            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = true;
        }
    }

    public static void SinSombras(GameObject g)
    {
        foreach (Renderer r in g.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
