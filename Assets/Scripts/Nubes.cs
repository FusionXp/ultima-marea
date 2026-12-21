using System.Collections.Generic;
using UnityEngine;

public class Nubes : MonoBehaviour
{
    Material mat;
    List<Transform> partes = new List<Transform>();
    List<Transform> nubes = new List<Transform>();

    void Start()
    {
        mat = Materiales.ParticulaAlfa();
        Random.State antes = Random.state;
        Random.InitState(31);
        for (int i = 0; i < 34; i++)
        {
            Transform nube = new GameObject("Nube").transform;
            nube.SetParent(transform, false);
            nube.position = new Vector3(Random.Range(-650f, 650f), Random.Range(95f, 140f), Random.Range(-650f, 650f));
            int bolas = Random.Range(5, 10);
            float ancho = Random.Range(25f, 55f);
            for (int k = 0; k < bolas; k++)
            {
                GameObject q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(nube, false);
                q.transform.localPosition = new Vector3(Random.Range(-ancho, ancho), Random.Range(-4f, 6f), Random.Range(-ancho * 0.4f, ancho * 0.4f));
                q.transform.localScale = Vector3.one * Random.Range(28f, 55f);
                Renderer r = q.GetComponent<Renderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                partes.Add(q.transform);
            }
            nubes.Add(nube);
        }
        Random.state = antes;
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (cam == null || Reloj.instancia == null)
        {
            return;
        }
        float luz = Reloj.instancia.Luz01();
        float h = Reloj.instancia.hora;
        float s = Mathf.Sin((h - 6f) / 12f * Mathf.PI);
        float tarde = Mathf.Clamp01(1f - Mathf.Abs(s) * 4f);
        Color c = Color.Lerp(new Color(0.12f, 0.14f, 0.2f), new Color(1f, 1f, 1f), luz);
        c = Color.Lerp(c, new Color(1f, 0.65f, 0.45f), tarde * 0.6f);
        if (Mar.instancia != null && Mar.instancia.mareaFuerte)
        {
            c = c * 0.55f;
        }
        c.a = Mathf.Lerp(0.25f, 0.55f, luz);
        mat.SetColor("_BaseColor", c);

        foreach (Transform n in nubes)
        {
            Vector3 p = n.position;
            p.x = p.x + Time.deltaTime * 2.5f;
            if (p.x > 700f)
            {
                p.x = -700f;
            }
            n.position = p;
        }
        Quaternion mirar = cam.transform.rotation;
        foreach (Transform q in partes)
        {
            q.rotation = mirar;
        }
    }
}
