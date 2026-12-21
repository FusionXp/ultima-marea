using UnityEngine;

public class GatoAsustado : MonoBehaviour
{
    public Transform mirar;
    public float escalaBase = 1.15f;

    Animator anim;
    Transform cabeza;
    Transform cuello;
    string estado = "";
    Vector3 destino;
    bool moviendo = false;
    bool saltando = false;
    float rapidez = 0f;
    Vector3 inicioSalto;
    float tiempoSalto = 0f;
    float duracionSalto = 0.6f;
    float alturaSalto = 0.35f;
    float bloqueo = 0f;
    float temblor = 0f;
    Vector3 resbalon = Vector3.zero;
    float agachado = 0.06f;

    void Awake()
    {
        anim = GetComponentInChildren<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;
        }
        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            string n = t.name.ToLower();
            if (cabeza == null && n.Contains("head") && !n.Contains("end"))
            {
                cabeza = t;
            }
            if (cuello == null && n.Contains("neck"))
            {
                cuello = t;
            }
        }
        Animar("Idle", 0f);
    }

    void Animar(string nombre, float mezcla)
    {
        if (anim == null || estado == nombre)
        {
            return;
        }
        estado = nombre;
        anim.CrossFadeInFixedTime(nombre, mezcla);
    }

    public void Sobresalto()
    {
        if (saltando)
        {
            return;
        }
        estado = "";
        Animar("Get_Hit", 0.08f);
        bloqueo = 0.7f;
        temblor = 1f;
    }

    public void Bufar()
    {
        if (saltando)
        {
            return;
        }
        estado = "";
        Animar(Random.value < 0.5f ? "Attack_L" : "Attack_R", 0.1f);
        bloqueo = 1.1f;
        temblor = 1f;
    }

    public void Correr(Vector3 destinoLocal, float velocidad)
    {
        destino = destinoLocal;
        moviendo = true;
        rapidez = velocidad;
    }

    public void Saltar(Vector3 destinoLocal, float altura, float duracion)
    {
        inicioSalto = transform.localPosition;
        destino = destinoLocal;
        alturaSalto = altura;
        duracionSalto = duracion;
        tiempoSalto = 0f;
        saltando = true;
        moviendo = false;
        estado = "";
        Animar("Jump", 0.05f);
    }

    public void Resbalar(Vector3 empujeLocal)
    {
        resbalon = empujeLocal;
        Sobresalto();
    }

    public bool Llego()
    {
        return !moviendo && !saltando;
    }

    void Mirar(Vector3 dirLocal, float velocidadGiro)
    {
        dirLocal.y = 0f;
        if (dirLocal.sqrMagnitude < 0.0001f)
        {
            return;
        }
        Quaternion objetivo = Quaternion.LookRotation(dirLocal.normalized, Vector3.up);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, objetivo, Time.deltaTime * velocidadGiro);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bloqueo = bloqueo - dt;
        temblor = Mathf.MoveTowards(temblor, 0.35f, dt * 0.5f);

        if (saltando)
        {
            tiempoSalto = tiempoSalto + dt / duracionSalto;
            float k = Mathf.Clamp01(tiempoSalto);
            Vector3 p = Vector3.Lerp(inicioSalto, destino, k);
            p.y = p.y + Mathf.Sin(k * Mathf.PI) * alturaSalto;
            transform.localPosition = p;
            Mirar(destino - inicioSalto, 14f);
            if (k >= 1f)
            {
                saltando = false;
                estado = "";
                Animar("Idle", 0.15f);
            }
        }
        else if (moviendo)
        {
            Vector3 dif = destino - transform.localPosition;
            dif.y = 0f;
            if (dif.magnitude < 0.06f)
            {
                moviendo = false;
            }
            else
            {
                Vector3 paso = dif.normalized * Mathf.Min(rapidez * dt, dif.magnitude);
                transform.localPosition = transform.localPosition + paso;
                Mirar(dif, 10f);
                if (bloqueo <= 0f)
                {
                    Animar(rapidez > 1.2f ? "Run" : "Walk", 0.12f);
                }
            }
        }
        else if (bloqueo <= 0f)
        {
            Animar("Idle", 0.3f);
            if (mirar != null)
            {
                Mirar(transform.parent.InverseTransformPoint(mirar.position) - transform.localPosition, 3f);
            }
        }

        if (resbalon.sqrMagnitude > 0.0001f)
        {
            transform.localPosition = transform.localPosition + resbalon * dt;
            resbalon = Vector3.MoveTowards(resbalon, Vector3.zero, dt * 2.2f);
        }

        if (anim != null)
        {
            float velAnim = 1f;
            if (estado == "Idle")
            {
                velAnim = 1.9f;
            }
            if (estado == "Run")
            {
                velAnim = Mathf.Clamp(rapidez / 2.2f, 0.8f, 1.6f);
            }
            anim.speed = velAnim;
        }
    }

    void LateUpdate()
    {
        float agachar = (!saltando && !moviendo) ? agachado : 0f;
        Transform modelo = transform.childCount > 0 ? transform.GetChild(0) : null;
        if (modelo != null)
        {
            float t = Time.time;
            float tiembla = temblor * 0.004f;
            modelo.localPosition = new Vector3(Mathf.Sin(t * 71f) * tiembla, -agachar, Mathf.Cos(t * 63f) * tiembla);
            modelo.localScale = new Vector3(escalaBase * 1.02f, escalaBase * (1f - agachar * 1.6f), escalaBase * 1.02f);
        }
        if (cabeza != null && mirar != null && !saltando)
        {
            Vector3 aObjetivo = (mirar.position - cabeza.position).normalized;
            Vector3 frente = transform.forward;
            float angulo = Vector3.Angle(frente, aObjetivo);
            if (angulo < 100f)
            {
                Quaternion giro = Quaternion.FromToRotation(frente, aObjetivo);
                cabeza.rotation = Quaternion.Slerp(Quaternion.identity, giro, 0.45f) * cabeza.rotation;
            }
        }
    }
}
