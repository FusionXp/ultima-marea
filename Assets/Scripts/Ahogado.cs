using UnityEngine;

public class Ahogado : MonoBehaviour
{
    public static Ahogado actual;

    Material mat;
    float vida = 0;
    float alfa = 0;
    bool yendose = false;
    Color color = new Color(0.04f, 0.1f, 0.12f, 0f);

    void Start()
    {
        actual = this;
        mat = Materiales.Transparente(color);
        GameObject cuerpo = Formas.Pieza(PrimitiveType.Capsule, transform, new Vector3(0, 1f, 0), new Vector3(0.55f, 1f, 0.45f), color);
        GameObject cabeza = Formas.Pieza(PrimitiveType.Sphere, transform, new Vector3(0, 2.15f, 0), new Vector3(0.38f, 0.42f, 0.38f), color);
        GameObject brazo1 = Formas.Pieza(PrimitiveType.Capsule, transform, new Vector3(-0.38f, 1.1f, 0), new Vector3(0.14f, 0.55f, 0.14f), color);
        GameObject brazo2 = Formas.Pieza(PrimitiveType.Capsule, transform, new Vector3(0.38f, 1.1f, 0), new Vector3(0.14f, 0.55f, 0.14f), color);
        GameObject[] partes = { cuerpo, cabeza, brazo1, brazo2 };
        foreach (GameObject p in partes)
        {
            Renderer r = p.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void OnDestroy()
    {
        if (actual == this)
        {
            actual = null;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        vida = vida + dt;
        Camera cam = Camera.main;
        if (cam == null)
        {
            return;
        }
        Vector3 hacia = cam.transform.position - transform.position;
        hacia.y = 0;
        if (hacia.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(hacia);
        }
        float d = hacia.magnitude;

        bool alumbrado = Jugador.instancia.AntorchaEncendida() && d < 30f;
        if (!yendose && (d < 16f || alumbrado || vida > 45f || !Reloj.instancia.EsDeNoche()))
        {
            yendose = true;
            if (d < 30f)
            {
                Sonidos.instancia.Susto();
            }
        }

        float objetivo = yendose ? 0f : 0.7f;
        float velocidad = yendose ? 1.2f : 0.25f;
        alfa = Mathf.MoveTowards(alfa, objetivo, dt * velocidad);
        color.a = alfa;
        mat.SetColor("_BaseColor", color);
        transform.position = transform.position + Vector3.up * Mathf.Sin(Time.time * 0.8f) * 0.002f;

        if (yendose && alfa <= 0f)
        {
            Destroy(gameObject);
        }
    }
}
