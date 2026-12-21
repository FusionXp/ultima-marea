using UnityEngine;

public class Cangrejo : MonoBehaviour
{
    Vector3 casa;
    Vector3 objetivo;
    float espera = 0f;
    float fase = 0f;
    float rapidez = 0f;
    Transform[] patas = new Transform[8];
    Quaternion[] basePatas = new Quaternion[8];
    Transform pinzaI;
    Transform pinzaD;
    Quaternion basePI;
    Quaternion basePD;

    public void Iniciar(Vector3 lugar)
    {
        casa = lugar;
        objetivo = lugar;
        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            if (t.name.StartsWith("Pata") && t.name.Length == 5)
            {
                int i = t.name[4] - '0';
                if (i >= 0 && i < 8)
                {
                    patas[i] = t;
                    basePatas[i] = t.localRotation;
                }
            }
            if (t.name == "PinzaI")
            {
                pinzaI = t;
                basePI = t.localRotation;
            }
            if (t.name == "PinzaD")
            {
                pinzaD = t;
                basePD = t.localRotation;
            }
        }
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void NuevoObjetivo()
    {
        Vector2 c = Random.insideUnitCircle * 5f;
        objetivo = casa + new Vector3(c.x, 0, c.y);
        espera = Random.Range(1f, 4f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (Jugador.instancia == null)
        {
            return;
        }
        Vector3 aJugador = transform.position - Jugador.instancia.transform.position;
        aJugador.y = 0;
        float velDeseada = 0f;
        if (aJugador.magnitude < 4f)
        {
            objetivo = transform.position + aJugador.normalized * 3f;
            velDeseada = 2.2f;
            espera = 0f;
        }
        else if (espera > 0f)
        {
            espera = espera - dt;
        }
        else
        {
            Vector3 d = objetivo - transform.position;
            d.y = 0;
            if (d.magnitude < 0.2f)
            {
                NuevoObjetivo();
            }
            else
            {
                velDeseada = 0.6f;
            }
        }
        rapidez = Mathf.Lerp(rapidez, velDeseada, dt * 6f);
        Vector3 dir = objetivo - transform.position;
        dir.y = 0;
        if (dir.sqrMagnitude > 0.001f && rapidez > 0.05f)
        {
            dir.Normalize();
            Vector3 nuevo = transform.position + dir * rapidez * dt;
            float h = Isla.instancia.AlturaReal(nuevo.x, nuevo.z);
            if (h > 3f)
            {
                NuevoObjetivo();
            }
            else
            {
                nuevo.y = Mathf.Max(h, Mar.instancia.nivel - 0.3f);
                transform.position = nuevo;
                Quaternion mira = Quaternion.LookRotation(Vector3.Cross(Vector3.up, dir));
                transform.rotation = Quaternion.Slerp(transform.rotation, mira, dt * 8f);
            }
        }
        fase = fase + dt * (2f + rapidez * 18f);
        for (int i = 0; i < 8; i++)
        {
            if (patas[i] == null)
            {
                continue;
            }
            float a = Mathf.Sin(fase + i * 1.3f) * 25f * Mathf.Clamp01(rapidez * 2f);
            patas[i].localRotation = basePatas[i] * Quaternion.Euler(a, 0, a * 0.5f);
        }
        float pinza = Mathf.Sin(Time.time * 3f + casa.x) * 10f;
        if (pinzaI != null) pinzaI.localRotation = basePI * Quaternion.Euler(pinza, 0, 0);
        if (pinzaD != null) pinzaD.localRotation = basePD * Quaternion.Euler(-pinza, 0, 0);
    }
}
