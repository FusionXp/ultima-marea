using UnityEngine;

public static class Formas
{
    static Font fuente;

    public static GameObject Pieza(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Color color)
    {
        GameObject g = GameObject.CreatePrimitive(tipo);
        Object.Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        g.GetComponent<Renderer>().sharedMaterial = Materiales.Mate(color);
        return g;
    }

    public static GameObject PiezaBrillante(PrimitiveType tipo, Transform padre, Vector3 pos, Vector3 escala, Color color)
    {
        GameObject g = Pieza(tipo, padre, pos, escala, color);
        g.GetComponent<Renderer>().sharedMaterial = Materiales.Brillante(color);
        g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return g;
    }

    public static GameObject Roca(Transform padre, Vector3 pos, float tam, Mesh malla, Color color)
    {
        GameObject g = new GameObject("Roca");
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
        g.transform.localScale = new Vector3(tam, tam * Random.Range(0.6f, 1f), tam * Random.Range(0.8f, 1.2f));
        g.AddComponent<MeshFilter>().sharedMesh = malla;
        g.AddComponent<MeshRenderer>().sharedMaterial = Materiales.Mate(color);
        return g;
    }

    public static Mesh MallaRoca(int semilla)
    {
        Random.State antes = Random.state;
        Random.InitState(semilla);
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] p = {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        int[] caras = {
            0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
            1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
            3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
            4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
        };
        for (int i = 0; i < p.Length; i++)
        {
            p[i] = p[i].normalized * Random.Range(0.75f, 1.15f);
            p[i].y = p[i].y * 0.7f;
        }
        Vector3[] v = new Vector3[caras.Length];
        int[] tri = new int[caras.Length];
        for (int i = 0; i < caras.Length; i += 3)
        {
            Vector3 a = p[caras[i]];
            Vector3 b = p[caras[i + 1]];
            Vector3 c = p[caras[i + 2]];
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Vector3 centro = (a + b + c) / 3f;
            if (Vector3.Dot(normal, centro) < 0)
            {
                Vector3 temp = b;
                b = c;
                c = temp;
            }
            v[i] = a;
            v[i + 1] = b;
            v[i + 2] = c;
            tri[i] = i;
            tri[i + 1] = i + 1;
            tri[i + 2] = i + 2;
        }
        Mesh m = new Mesh();
        m.vertices = v;
        m.triangles = tri;
        m.RecalculateNormals();
        m.RecalculateBounds();
        Random.state = antes;
        return m;
    }

    public static GameObject Letrero(Transform padre, Vector3 pos, Quaternion rot, string texto, float tam, Color color)
    {
        string clave = System.Text.RegularExpressions.Regex.Replace(texto.ToLower(), "[^a-z0-9]+", "_").Trim('_');
        Texture2D imagen = Resources.Load<Texture2D>("Letreros/" + clave);
        if (imagen != null)
        {
            int lineas = texto.Split('\n').Length;
            float alto = lineas * tam * 6.4f * 1.15f;
            float ancho = alto * imagen.width / (float)imagen.height;
            GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Texto";
            q.transform.SetParent(padre, false);
            q.transform.localPosition = pos;
            q.transform.localRotation = rot;
            q.transform.localScale = new Vector3(ancho, alto, 1f);
            Material m = Materiales.Recorte(color);
            m.SetTexture("_BaseColorMap", imagen);
            Materiales.DobleCara(m);
            q.GetComponent<MeshRenderer>().sharedMaterial = m;
            q.AddComponent<MostrarDeFrente>();
            return q;
        }
        if (fuente == null)
        {
            fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        GameObject g = new GameObject("Texto");
        g.transform.SetParent(padre, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        TextMesh tm = g.AddComponent<TextMesh>();
        tm.font = fuente;
        tm.text = texto;
        tm.fontSize = 64;
        tm.characterSize = tam;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        g.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        g.AddComponent<MostrarDeFrente>();
        return g;
    }
}
