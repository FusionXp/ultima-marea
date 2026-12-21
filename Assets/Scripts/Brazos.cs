using UnityEngine;

public class Brazos : MonoBehaviour
{
    public Transform manoDer;
    public Transform manoIzq;
    public float caminar = 0f;
    public bool corriendo = false;
    public bool antorcha = false;
    public bool visible = true;
    public bool conHacha = false;
    public float pesoDer = 0f;
    public float pesoIzq = 0f;
    public Vector3 giroDer = new Vector3(0, -90f, 0);
    public Vector3 giroIzq = new Vector3(0, 90f, 0);
    public Vector3 corrDer = Vector3.zero;
    public Vector3 corrIzq = Vector3.zero;
    public float dedos = -0.8f;
    public Transform fijoDer;
    public Transform fijoIzq;
    public Transform objetoDer;
    public Transform objetoIzq;
    public float agarreDer = 0.14f;
    public float agarreIzq = 0.05f;
    public float cierre = 1f;
    public float palmaAdelante = 0.05f;
    public float palmaLado = 0.03f;
    public float ladoPalma = -1f;
    public string tipoFijo = "timon";
    public float giroHacha = -90f;
    public float inclinaHacha = 0f;
    public float agarreHacha = 0.1f;
    public float cierrePalo = 1f;
    public float giroPalma = 180f;
    public float desplazaHacha = -0.035f;
    public float anguloPalma = 65f;
    public float grosorMango = 0.03f;
    public float puntoPalma = 0.6f;

    Transform pivote;

    Transform brazoDer;
    Transform brazoIzq;
    float bob = 0f;
    float accion = 0f;
    string tipoAccion = "";
    Vector3 swayPos;
    float swayX;
    float swayY;

    Color piel = new Color(0.87f, 0.66f, 0.5f);
    Color manga = new Color(0.22f, 0.36f, 0.5f);
    Color puño = new Color(0.17f, 0.27f, 0.38f);

    System.Collections.Generic.List<Renderer> mallas = new System.Collections.Generic.List<Renderer>();

    public void OcultarMallas()
    {
        foreach (Renderer r in mallas)
        {
            r.enabled = false;
        }
    }

    void Awake()
    {
        pivote = new GameObject("Pivote").transform;
        pivote.SetParent(transform, false);
        brazoDer = CrearBrazo("BrazoDer", 1f);
        manoDer = brazoDer.Find("Mano");
        brazoIzq = CrearBrazo("BrazoIzq", -1f);
        manoIzq = brazoIzq.Find("Mano");
    }

    Transform CrearBrazo(string nombre, float lado)
    {
        Transform raiz = new GameObject(nombre).transform;
        raiz.SetParent(pivote, false);

        GameObject antebrazo = Formas.Pieza(PrimitiveType.Capsule, raiz, new Vector3(0, 0, -0.2f), new Vector3(0.09f, 0.22f, 0.09f), manga);
        antebrazo.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        GameObject puñoManga = Formas.Pieza(PrimitiveType.Cylinder, raiz, new Vector3(0, 0, -0.03f), new Vector3(0.1f, 0.025f, 0.1f), puño);
        puñoManga.transform.localRotation = Quaternion.Euler(90f, 0, 0);
        Formas.Pieza(PrimitiveType.Capsule, raiz, new Vector3(0, 0, 0.0f), new Vector3(0.065f, 0.04f, 0.065f), piel).transform.localRotation = Quaternion.Euler(90f, 0, 0);

        Transform mano = new GameObject("Mano").transform;
        mano.SetParent(raiz, false);
        mano.localPosition = new Vector3(0, 0, 0.06f);
        Formas.Pieza(PrimitiveType.Cube, mano, new Vector3(0, 0, 0.02f), new Vector3(0.078f, 0.032f, 0.09f), piel);
        for (int i = 0; i < 4; i++)
        {
            float x = (-0.027f + i * 0.018f) * lado;
            GameObject dedo = Formas.Pieza(PrimitiveType.Capsule, mano, new Vector3(x, -0.012f, 0.078f), new Vector3(0.017f, 0.028f, 0.017f), piel);
            dedo.transform.localRotation = Quaternion.Euler(65f, 0, 0);
        }
        GameObject pulgar = Formas.Pieza(PrimitiveType.Capsule, mano, new Vector3(-0.045f * lado, 0.002f, 0.035f), new Vector3(0.02f, 0.03f, 0.02f), piel);
        pulgar.transform.localRotation = Quaternion.Euler(55f, 0, 40f * lado);

        foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mallas.Add(r);
        }
        return raiz;
    }

    public void Accion(string tipo)
    {
        tipoAccion = tipo;
        accion = 1f;
    }

    public bool Ocupado()
    {
        return accion > 0.05f;
    }

    public void Mirar(Vector2 delta)
    {
        swayX = Mathf.Clamp(swayX - delta.x * 0.0006f, -0.04f, 0.04f);
        swayY = Mathf.Clamp(swayY - delta.y * 0.0006f, -0.04f, 0.04f);
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        brazoDer.gameObject.SetActive(visible);
        brazoIzq.gameObject.SetActive(visible);

        float mirar = transform.localEulerAngles.x;
        if (mirar > 180f)
        {
            mirar = mirar - 360f;
        }
        pivote.localRotation = Quaternion.Euler(Mathf.Clamp(mirar, -35f, 40f) - mirar, 0, 0);

        float quiereDer = conHacha ? 1f : 0f;
        float quiereIzq = antorcha ? 1f : 0f;
        if (fijoDer != null)
        {
            quiereDer = 1f;
        }
        if (fijoIzq != null)
        {
            quiereIzq = 1f;
        }
        if (accion > 0)
        {
            float curvaAccion = Mathf.Sin((1f - accion) * Mathf.PI);
            if (tipoAccion != "golpe")
            {
                quiereDer = Mathf.Max(quiereDer, curvaAccion);
            }
            if (tipoAccion == "beber")
            {
                quiereIzq = Mathf.Max(quiereIzq, curvaAccion);
            }
        }
        if (!visible)
        {
            quiereDer = 0f;
            quiereIzq = 0f;
        }
        pesoDer = Mathf.MoveTowards(pesoDer, quiereDer, dt * 4f);
        pesoIzq = Mathf.MoveTowards(pesoIzq, quiereIzq, dt * 4f);
        if (!visible)
        {
            return;
        }

        float velBob = 0f;
        if (caminar > 0.1f)
        {
            velBob = corriendo ? 11f : 7.5f;
        }
        bob = bob + dt * velBob;
        float fuerza = Mathf.Clamp01(caminar) * (corriendo ? 1.2f : 0.8f);
        float respira = Mathf.Sin(Time.time * 1.6f) * 0.004f;

        swayX = Mathf.Lerp(swayX, 0, dt * 6f);
        swayY = Mathf.Lerp(swayY, 0, dt * 6f);
        swayPos = Vector3.Lerp(swayPos, new Vector3(swayX, swayY, 0), dt * 10f);

        Vector3 pasoDer = new Vector3(Mathf.Cos(bob) * 0.018f, -Mathf.Abs(Mathf.Sin(bob)) * 0.022f, 0) * fuerza;
        Vector3 pasoIzq = new Vector3(Mathf.Cos(bob + Mathf.PI) * 0.018f, -Mathf.Abs(Mathf.Sin(bob + Mathf.PI)) * 0.022f, 0) * fuerza;
        if (corriendo && caminar > 0.1f)
        {
            pasoDer.z = Mathf.Sin(bob) * 0.02f;
            pasoIzq.z = -Mathf.Sin(bob) * 0.02f;
        }

        Vector3 posDer = new Vector3(0.22f, -0.21f, 0.37f) + pasoDer + swayPos + Vector3.up * respira;
        if (conHacha)
        {
            posDer = new Vector3(0.2f, -0.2f, 0.29f) + pasoDer * 0.6f + swayPos + Vector3.up * respira;
        }
        Vector3 rotDer = new Vector3(4f, -10f, -4f);
        Vector3 posIzq = new Vector3(-0.24f, -0.25f, 0.33f) + pasoIzq + swayPos + Vector3.up * respira;
        Vector3 rotIzq = new Vector3(8f, 10f, 6f);
        if (antorcha)
        {
            posIzq = new Vector3(-0.21f, -0.19f, 0.29f) + pasoIzq * 0.6f + swayPos;
            rotIzq = new Vector3(-12f, 8f, 4f);
        }

        if (accion > 0)
        {
            accion = Mathf.MoveTowards(accion, 0, dt * (tipoAccion == "golpe" ? 2.2f : 1.8f));
            float t = 1f - accion;
            float curva = Mathf.Sin(t * Mathf.PI);
            if (tipoAccion == "recoger")
            {
                posDer = posDer + new Vector3(-0.08f, -0.12f, 0.16f) * curva;
                rotDer = rotDer + new Vector3(40f, 10f, 0) * curva;
            }
            else if (tipoAccion == "comer")
            {
                posDer = Vector3.Lerp(posDer, new Vector3(0.06f, -0.1f, 0.2f), curva);
                rotDer = Vector3.Lerp(rotDer, new Vector3(-50f, -35f, -20f), curva);
            }
            else if (tipoAccion == "beber")
            {
                posDer = Vector3.Lerp(posDer, new Vector3(0.07f, -0.14f, 0.22f), curva);
                posIzq = Vector3.Lerp(posIzq, new Vector3(-0.07f, -0.14f, 0.22f), curva);
                rotDer = Vector3.Lerp(rotDer, new Vector3(-40f, -30f, 0), curva);
                rotIzq = Vector3.Lerp(rotIzq, new Vector3(-40f, 30f, 0), curva);
            }
            else if (tipoAccion == "acariciar")
            {
                posDer = posDer + new Vector3(-0.05f, -0.15f + Mathf.Sin(t * 25f) * 0.02f, 0.2f) * curva;
                rotDer = rotDer + new Vector3(45f, 0, 0) * curva;
            }
            else if (tipoAccion == "golpe")
            {
                float giro;
                if (t < 0.3f)
                {
                    giro = -55f * Mathf.SmoothStep(0, 1, t / 0.3f);
                }
                else if (t < 0.48f)
                {
                    giro = Mathf.Lerp(-55f, 80f, (t - 0.3f) / 0.18f);
                }
                else
                {
                    giro = Mathf.Lerp(80f, 0f, Mathf.SmoothStep(0, 1, (t - 0.48f) / 0.52f));
                }
                rotDer = rotDer + new Vector3(giro, -giro * 0.15f, 0);
                posDer = posDer + new Vector3(-0.04f * Mathf.Abs(giro) / 80f, giro < 0 ? -giro * 0.0012f : -giro * 0.0008f, giro > 0 ? giro * 0.0012f : 0);
            }
        }

        brazoDer.localPosition = Vector3.Lerp(brazoDer.localPosition, posDer, dt * 18f);
        brazoDer.localRotation = Quaternion.Slerp(brazoDer.localRotation, Quaternion.Euler(rotDer), dt * 18f);
        brazoIzq.localPosition = Vector3.Lerp(brazoIzq.localPosition, posIzq, dt * 14f);
        brazoIzq.localRotation = Quaternion.Slerp(brazoIzq.localRotation, Quaternion.Euler(rotIzq), dt * 14f);
    }
}
