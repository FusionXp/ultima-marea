using System.Collections.Generic;
using UnityEngine;

public class Cesped : MonoBehaviour
{
    public Mesh malla;
    public Material material;
    public float distancia = 180f;
    public float distanciaViento = 28f;

    float celda = 16f;
    Dictionary<Vector2Int, Celda> celdas = new Dictionary<Vector2Int, Celda>();
    RenderParams parametros;
    Matrix4x4[] temporal = new Matrix4x4[1000];

    class Celda
    {
        public List<Matrix4x4[]> grupos = new List<Matrix4x4[]>();
        public Vector3[] pos;
        public Quaternion[] rot;
        public Vector3[] esc;
    }

    public void Agregar(List<Matrix4x4> todas)
    {
        Dictionary<Vector2Int, List<Matrix4x4>> temp = new Dictionary<Vector2Int, List<Matrix4x4>>();
        foreach (Matrix4x4 m in todas)
        {
            Vector3 p = m.GetColumn(3);
            Vector2Int k = new Vector2Int(Mathf.FloorToInt(p.x / celda), Mathf.FloorToInt(p.z / celda));
            if (!temp.ContainsKey(k))
            {
                temp[k] = new List<Matrix4x4>();
            }
            temp[k].Add(m);
        }
        foreach (var par in temp)
        {
            Celda c = new Celda();
            for (int i = 0; i < par.Value.Count; i += 1000)
            {
                c.grupos.Add(par.Value.GetRange(i, Mathf.Min(1000, par.Value.Count - i)).ToArray());
            }
            int n = par.Value.Count;
            c.pos = new Vector3[n];
            c.rot = new Quaternion[n];
            c.esc = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Matrix4x4 m = par.Value[i];
                c.pos[i] = m.GetColumn(3);
                c.rot[i] = m.rotation;
                c.esc[i] = m.lossyScale;
            }
            celdas[par.Key] = c;
        }
        parametros = new RenderParams(material);
        parametros.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        parametros.receiveShadows = true;
        parametros.worldBounds = new Bounds(Vector3.zero, Vector3.one * 1000f);
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (cam == null || malla == null)
        {
            return;
        }
        Vector3 c = cam.transform.position;
        float t = Time.time;
        int r = Mathf.CeilToInt(distancia / celda);
        int cx = Mathf.FloorToInt(c.x / celda);
        int cz = Mathf.FloorToInt(c.z / celda);
        for (int x = cx - r; x <= cx + r; x++)
        {
            for (int z = cz - r; z <= cz + r; z++)
            {
                Celda celdaActual;
                if (!celdas.TryGetValue(new Vector2Int(x, z), out celdaActual))
                {
                    continue;
                }
                float dx = (x + 0.5f) * celda - c.x;
                float dz = (z + 0.5f) * celda - c.z;
                float d2 = dx * dx + dz * dz;
                if (d2 > distancia * distancia)
                {
                    continue;
                }
                if (d2 < distanciaViento * distanciaViento)
                {
                    DibujarConViento(celdaActual, t);
                    continue;
                }
                foreach (Matrix4x4[] g in celdaActual.grupos)
                {
                    Graphics.RenderMeshInstanced(parametros, malla, 0, g);
                }
            }
        }
    }

    void DibujarConViento(Celda c, float t)
    {
        int n = c.pos.Length;
        int usados = 0;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = c.pos[i];
            float ola = Mathf.Sin(t * 1.6f + p.x * 0.21f + p.z * 0.13f);
            float rafaga = Mathf.Sin(t * 0.37f + p.x * 0.05f) * 0.5f + 0.5f;
            float angulo = ola * (3f + rafaga * 6f);
            Quaternion viento = Quaternion.Euler(angulo, 0, angulo * 0.6f);
            temporal[usados] = Matrix4x4.TRS(p, viento * c.rot[i], c.esc[i]);
            usados++;
            if (usados == 1000)
            {
                Graphics.RenderMeshInstanced(parametros, malla, 0, temporal, usados);
                usados = 0;
            }
        }
        if (usados > 0)
        {
            Graphics.RenderMeshInstanced(parametros, malla, 0, temporal, usados);
        }
    }
}
