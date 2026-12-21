using UnityEngine;

public class Ave : MonoBehaviour
{
    Vector3 centro;
    float radio;
    float alto;
    float vel;
    float ang;
    Transform alaIzq;
    Transform alaDer;
    Renderer[] partes;
    Quaternion baseI = Quaternion.identity;
    Quaternion baseD = Quaternion.identity;
    Vector3 ejeAla = Vector3.forward;
    public static float giroModelo = 180f;

    public void Iniciar(Vector3 c)
    {
        centro = c;
        radio = Random.Range(15f, 45f);
        alto = Random.Range(22f, 40f);
        vel = Random.Range(0.2f, 0.4f);
        if (Random.value < 0.5f)
        {
            vel = -vel;
        }
        ang = Random.Range(0f, 6.28f);

        GameObject prefab = Resources.Load<GameObject>("Fauna/gaviota");
        if (prefab != null)
        {
            GameObject g = Instantiate(prefab, transform);
            g.transform.localPosition = Vector3.zero;
            g.transform.localRotation = Quaternion.Euler(0, giroModelo, 0);
            g.transform.localScale = Vector3.one * 1.6f;
            foreach (Transform t in g.GetComponentsInChildren<Transform>())
            {
                if (t.name == "AlaI") alaIzq = t;
                if (t.name == "AlaD") alaDer = t;
            }
            if (alaIzq != null && alaDer != null)
            {
                baseI = alaIzq.localRotation;
                baseD = alaDer.localRotation;
                ejeAla = alaIzq.parent.InverseTransformDirection(transform.forward);
                partes = GetComponentsInChildren<Renderer>();
                return;
            }
            Destroy(g);
        }
        Color blanco = new Color(0.95f, 0.95f, 0.95f);
        Formas.Pieza(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.16f, 0.12f, 0.45f), blanco);
        alaIzq = new GameObject("AlaI").transform;
        alaIzq.SetParent(transform, false);
        Formas.Pieza(PrimitiveType.Cube, alaIzq, new Vector3(-0.35f, 0, 0), new Vector3(0.7f, 0.03f, 0.22f), blanco);
        alaDer = new GameObject("AlaD").transform;
        alaDer.SetParent(transform, false);
        Formas.Pieza(PrimitiveType.Cube, alaDer, new Vector3(0.35f, 0, 0), new Vector3(0.7f, 0.03f, 0.22f), blanco);
        partes = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        ang = ang + vel * Time.deltaTime;
        Vector3 p = centro + new Vector3(Mathf.Cos(ang) * radio, alto + Mathf.Sin(ang * 3f) * 2f, Mathf.Sin(ang) * radio);
        Vector3 dir = p - transform.position;
        transform.position = p;
        if (dir.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, vel > 0 ? -15f : 15f);
        }
        float aleteo = Mathf.Sin(Time.time * 8f + ang) * 30f;
        alaIzq.localRotation = baseI * Quaternion.AngleAxis(-aleteo, ejeAla);
        alaDer.localRotation = baseD * Quaternion.AngleAxis(aleteo, ejeAla);

        bool visible = !Reloj.instancia.EsDeNoche();
        foreach (Renderer r in partes)
        {
            r.enabled = visible;
        }
    }
}
