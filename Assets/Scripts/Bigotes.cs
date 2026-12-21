using UnityEngine;

public class Bigotes : MonoBehaviour
{
    public static Bigotes instancia;

    public bool nervioso = false;
    public bool sigue = false;

    Transform cuerpo;
    Transform cabeza;
    Transform cola;
    Transform[] patas = new Transform[4];
    float pasoAnim;
    float proximoMaullido = 25f;
    float rapidezActual;
    Animator anim;
    Transform modelo;
    string estadoAnim = "";
    bool fluido = false;
    float velGiro = 0f;
    float giroAnterior = 0f;
    float inclinacionLateral = 0f;
    Vector3 normalSuelo = Vector3.up;
    float quieto = 0f;

    void Awake()
    {
        instancia = this;
        Construir();
    }

    void Construir()
    {
        Color naranja = new Color(0.92f, 0.55f, 0.2f);
        Color blanco = new Color(0.95f, 0.92f, 0.86f);

        cuerpo = new GameObject("Cuerpo").transform;
        cuerpo.SetParent(transform, false);
        cuerpo.localPosition = new Vector3(0, 0.32f, 0);
        Formas.Pieza(PrimitiveType.Sphere, cuerpo, Vector3.zero, new Vector3(0.34f, 0.3f, 0.62f), naranja);
        Formas.Pieza(PrimitiveType.Sphere, cuerpo, new Vector3(0, -0.05f, 0.08f), new Vector3(0.26f, 0.2f, 0.4f), blanco);
        for (int i = 0; i < 3; i++)
        {
            Formas.Pieza(PrimitiveType.Cube, cuerpo, new Vector3(0, 0.14f, -0.15f + i * 0.13f), new Vector3(0.22f, 0.04f, 0.05f), new Color(0.75f, 0.4f, 0.12f));
        }

        cabeza = new GameObject("Cabeza").transform;
        cabeza.SetParent(cuerpo, false);
        cabeza.localPosition = new Vector3(0, 0.17f, 0.33f);
        Formas.Pieza(PrimitiveType.Sphere, cabeza, Vector3.zero, new Vector3(0.3f, 0.27f, 0.28f), naranja);
        Formas.Pieza(PrimitiveType.Sphere, cabeza, new Vector3(0, -0.05f, 0.1f), new Vector3(0.16f, 0.12f, 0.12f), blanco);
        GameObject oreja1 = Formas.Pieza(PrimitiveType.Cube, cabeza, new Vector3(-0.08f, 0.15f, 0), new Vector3(0.08f, 0.08f, 0.04f), naranja);
        oreja1.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        GameObject oreja2 = Formas.Pieza(PrimitiveType.Cube, cabeza, new Vector3(0.08f, 0.15f, 0), new Vector3(0.08f, 0.08f, 0.04f), naranja);
        oreja2.transform.localRotation = Quaternion.Euler(0, 0, 45f);
        Formas.PiezaBrillante(PrimitiveType.Sphere, cabeza, new Vector3(-0.07f, 0.03f, 0.12f), new Vector3(0.05f, 0.06f, 0.03f), new Color(0.6f, 0.9f, 0.3f));
        Formas.PiezaBrillante(PrimitiveType.Sphere, cabeza, new Vector3(0.07f, 0.03f, 0.12f), new Vector3(0.05f, 0.06f, 0.03f), new Color(0.6f, 0.9f, 0.3f));
        Formas.Pieza(PrimitiveType.Sphere, cabeza, new Vector3(0, -0.02f, 0.155f), new Vector3(0.035f, 0.025f, 0.02f), new Color(0.9f, 0.5f, 0.55f));

        float[] px = { -0.1f, 0.1f, -0.1f, 0.1f };
        float[] pz = { 0.2f, 0.2f, -0.2f, -0.2f };
        for (int i = 0; i < 4; i++)
        {
            GameObject pivote = new GameObject("Pata");
            pivote.transform.SetParent(transform, false);
            pivote.transform.localPosition = new Vector3(px[i], 0.26f, pz[i]);
            Formas.Pieza(PrimitiveType.Cylinder, pivote.transform, new Vector3(0, -0.13f, 0), new Vector3(0.07f, 0.13f, 0.07f), i < 2 ? blanco : naranja);
            patas[i] = pivote.transform;
        }

        cola = new GameObject("Cola").transform;
        cola.SetParent(cuerpo, false);
        cola.localPosition = new Vector3(0, 0.05f, -0.3f);
        Formas.Pieza(PrimitiveType.Cylinder, cola, new Vector3(0, 0.22f, 0), new Vector3(0.05f, 0.22f, 0.05f), naranja);

        UsarGatoReal();
        if (anim == null)
        {
            UsarModelo();
        }

        BoxCollider c = gameObject.AddComponent<BoxCollider>();
        c.center = new Vector3(0, 0.35f, 0);
        c.size = new Vector3(0.6f, 0.7f, 1f);
        c.isTrigger = true;
        Interactuable it = gameObject.AddComponent<Interactuable>();
        it.tipo = "gato";
        it.texto = "Acariciar a Bigotes";
    }

    void UsarGatoReal()
    {
        GameObject prefab = Resources.Load<GameObject>("Personaje/Bigotes/BigotesGato");
        if (prefab == null)
        {
            return;
        }
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            r.enabled = false;
        }
        GameObject g = Instantiate(prefab, transform);
        g.name = "GatoReal";
        g.transform.localPosition = Vector3.zero;
        g.transform.localRotation = Quaternion.identity;
        g.transform.localScale = Vector3.one * 1.15f;
        modelo = g.transform;
        anim = g.GetComponentInChildren<Animator>();
        RuntimeAnimatorController ctrl = Resources.Load<RuntimeAnimatorController>("Personaje/Bigotes/GatoFluido");
        if (anim != null && ctrl != null)
        {
            anim.runtimeAnimatorController = ctrl;
            fluido = true;
        }
        if (anim != null)
        {
            anim.applyRootMotion = false;
            Animar("Idle", 0f);
        }
    }

    void Animar(string estado, float mezcla)
    {
        if (anim == null || estadoAnim == estado)
        {
            return;
        }
        estadoAnim = estado;
        anim.CrossFadeInFixedTime(estado, mezcla);
    }

    void UsarModelo()
    {
        GameObject prefab = Resources.Load<GameObject>("Vegetacion/gato");
        if (prefab == null)
        {
            return;
        }
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            Destroy(r.gameObject);
        }
        GameObject g = Instantiate(prefab, transform.position, transform.rotation * Quaternion.Euler(0, 180f, 0));
        Mover(g, "Cuerpo", cuerpo);
        Mover(g, "Cabeza", cabeza);
        Mover(g, "Cola", cola);
        for (int i = 0; i < 4; i++)
        {
            Mover(g, "Pata" + i, patas[i]);
        }
        Destroy(g);
    }

    void Mover(GameObject g, string nombre, Transform destino)
    {
        foreach (Transform t in g.GetComponentsInChildren<Transform>())
        {
            if (t.name == nombre)
            {
                t.SetParent(destino, true);
                return;
            }
        }
    }

    string accion = "pasear";
    Vector3 objetivoGuia;
    float esperaGuia = 0f;
    float proximaGuia = 0f;
    float tiempoAccion = 0f;
    Vector3 meta;
    float rapidezDeseada = 0f;
    float giroCabeza = 0f;
    Transform huesoCabeza;
    Vector3 ultimaPosJugador;
    float bloqueoAnim = 0f;

    void Start()
    {
        meta = transform.position;
        if (modelo != null)
        {
            foreach (Transform t in modelo.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLower();
                if (n.Contains("head") && !n.Contains("end"))
                {
                    huesoCabeza = t;
                    break;
                }
            }
        }
    }

    Vector3 PuntoCerca(Vector3 centro, float minimo, float maximo)
    {
        for (int i = 0; i < 12; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float d = Random.Range(minimo, maximo);
            Vector3 p = centro + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
            if (Isla.instancia.Altura(p.x, p.z) > Mar.instancia.nivel + 0.2f)
            {
                return p;
            }
        }
        return centro;
    }

    void Elegir(Transform j, float distJugador, Vector3 velJugador)
    {
        float azar = Random.value;
        if (distJugador > 9f || velJugador.magnitude > 3.5f)
        {
            accion = "seguir";
            Vector3 detras = velJugador.sqrMagnitude > 0.5f ? -velJugador.normalized : (transform.position - j.position).normalized;
            Vector3 lado = Vector3.Cross(Vector3.up, detras) * Random.Range(-1.5f, 1.5f);
            meta = j.position + detras * Random.Range(1.8f, 3.5f) + lado;
            if (velJugador.magnitude > 3.5f && Random.value < 0.3f)
            {
                meta = j.position + velJugador.normalized * 4f + lado;
            }
            tiempoAccion = Random.Range(1.5f, 3f);
            return;
        }
        Cangrejo presa = null;
        float mejor = 8f;
        foreach (Cangrejo c in FindObjectsByType<Cangrejo>(FindObjectsSortMode.None))
        {
            float d = Vector3.Distance(c.transform.position, transform.position);
            if (d < mejor)
            {
                mejor = d;
                presa = c;
            }
        }
        if (presa != null && azar < 0.35f && !nervioso)
        {
            accion = "cazar";
            meta = presa.transform.position;
            tiempoAccion = 5f;
            return;
        }
        if (azar < 0.35f)
        {
            accion = "pasear";
            meta = PuntoCerca(j.position, 2.5f, 7f);
            tiempoAccion = Random.Range(4f, 8f);
        }
        else if (azar < 0.55f)
        {
            accion = "oler";
            meta = PuntoCerca(transform.position, 0.8f, 2.5f);
            tiempoAccion = Random.Range(3f, 6f);
        }
        else if (azar < 0.8f || nervioso)
        {
            accion = "quieto";
            meta = transform.position;
            tiempoAccion = Random.Range(3f, 7f);
        }
        else
        {
            accion = "sentado";
            meta = transform.position;
            tiempoAccion = Random.Range(8f, 16f);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float rapidez = 0f;

        if (sigue && Jugador.instancia != null)
        {
            Transform j = Jugador.instancia.transform;
            Vector3 velJugador = (j.position - ultimaPosJugador) / Mathf.Max(dt, 0.0001f);
            velJugador.y = 0f;
            ultimaPosJugador = j.position;
            Vector3 aJugador = j.position - transform.position;
            aJugador.y = 0;
            float distJugador = aJugador.magnitude;

            if (distJugador > 45f)
            {
                transform.position = PuntoCerca(j.position, 2f, 4f);
                meta = transform.position;
            }

            tiempoAccion = tiempoAccion - dt;
            if (accion == "guiar")
            {
                meta = objetivoGuia;
                Vector3 alObjetivo = objetivoGuia - transform.position;
                alObjetivo.y = 0f;
                if (alObjetivo.magnitude < 2.2f)
                {
                    accion = "sentado";
                    tiempoAccion = 10f;
                    Sonidos.instancia.Maullar(transform.position);
                    Interfaz.instancia.Aviso("Bigotes se sienta y maúlla. Encontró algo.");
                }
                else if (distJugador > 9f)
                {
                    meta = transform.position;
                    esperaGuia = esperaGuia - dt;
                    if (esperaGuia <= 0f)
                    {
                        esperaGuia = 4f;
                        Sonidos.instancia.Maullar(transform.position);
                    }
                    transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(aJugador.normalized), 180f * dt);
                }
            }
            else if (tiempoAccion <= 0f || (distJugador > 12f && accion != "seguir"))
            {
                Elegir(j, distJugador, velJugador);
            }
            if (accion == "seguir" && tiempoAccion < 1f && distJugador > 5f)
            {
                Elegir(j, distJugador, velJugador);
            }
            if (accion == "cazar")
            {
                Cangrejo presa = null;
                float mejor = 10f;
                foreach (Cangrejo c in FindObjectsByType<Cangrejo>(FindObjectsSortMode.None))
                {
                    float d = Vector3.Distance(c.transform.position, transform.position);
                    if (d < mejor)
                    {
                        mejor = d;
                        presa = c;
                    }
                }
                if (presa != null)
                {
                    meta = presa.transform.position;
                    if (mejor < 0.6f && bloqueoAnim <= 0f)
                    {
                        estadoAnim = "";
                        Animar(Random.value < 0.5f ? "Attack_L" : "Attack_R", 0.1f);
                        bloqueoAnim = 1f;
                        tiempoAccion = Mathf.Min(tiempoAccion, 1.2f);
                    }
                }
            }

            Vector3 dif = meta - transform.position;
            dif.y = 0;
            float d2 = dif.magnitude;
            float velMax = 1.2f;
            if (accion == "seguir")
            {
                velMax = distJugador > 12f ? 7.5f : (distJugador > 6f ? 4.5f : 2.2f);
            }
            if (accion == "cazar")
            {
                velMax = 3.8f;
            }
            if (accion == "guiar")
            {
                velMax = 3.3f;
            }
            if (accion == "oler")
            {
                velMax = 0.6f;
            }
            if (nervioso)
            {
                velMax = velMax * 1.2f;
            }
            rapidezDeseada = d2 > 0.35f ? Mathf.Min(velMax, d2 * 1.8f + 0.4f) : 0f;
            if (bloqueoAnim > 0f)
            {
                rapidezDeseada = 0f;
            }
            rapidez = Mathf.MoveTowards(rapidezActual, rapidezDeseada, dt * (rapidezDeseada > rapidezActual ? 5f : 7f));

            if (d2 > 0.2f)
            {
                float yawMeta = Quaternion.LookRotation(dif.normalized).eulerAngles.y;
                float tiempoGiro = rapidez > 2.5f ? 0.22f : 0.38f;
                float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, yawMeta, ref velGiro, tiempoGiro, 320f, dt);
                transform.rotation = Quaternion.Euler(0, yaw, 0);
            }
            else if (accion == "quieto" && distJugador < 6f && Random.value < dt * 0.3f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(aJugador.normalized), 25f);
            }
            Vector3 avance = transform.forward * rapidez * dt;
            RaycastHit choque;
            if (rapidez > 0.1f && Physics.Raycast(transform.position + Vector3.up * 0.25f, transform.forward, out choque, 0.6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (choque.collider.GetComponent<CharacterController>() == null)
                {
                    transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y + 90f * dt * 3f, 0);
                    avance = avance * 0.2f;
                }
            }
            transform.position = transform.position + avance;

            Vector3 p = transform.position;
            float suelo = Isla.instancia.Altura(p.x, p.z);
            RaycastHit hit;
            if (Physics.Raycast(new Vector3(p.x, p.y + 2f, p.z), Vector3.down, out hit, 6f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponent<CharacterController>() == null)
                {
                    suelo = hit.point.y;
                }
            }
            Vector3 n = Vector3.up;
            RaycastHit hitN;
            if (Physics.Raycast(new Vector3(p.x, p.y + 1f, p.z) + transform.forward * 0.25f, Vector3.down, out hitN, 3f, ~0, QueryTriggerInteraction.Ignore) && hitN.collider.GetComponent<CharacterController>() == null)
            {
                n = hitN.normal;
            }
            normalSuelo = Vector3.Slerp(normalSuelo, n, dt * 6f);
            float agua = Mar.instancia.nivel - 0.25f;
            float y = Mathf.Max(suelo, agua);
            transform.position = new Vector3(p.x, Mathf.Lerp(p.y, y, 12f * dt), p.z);
        }

        rapidezActual = rapidez;
        bloqueoAnim = bloqueoAnim - dt;

        if (anim != null)
        {
            if (bloqueoAnim > 0f)
            {
                anim.speed = 1f;
            }
            else if (fluido)
            {
                anim.SetFloat("Vel", rapidezActual, 0.18f, dt);
                if (rapidezActual > 0.12f)
                {
                    quieto = 0f;
                    anim.speed = rapidezActual > 4.2f ? Mathf.Min(rapidezActual / 4.2f, 1.6f) : 1f;
                    Animar("Locomocion", 0.4f);
                }
                else
                {
                    quieto = quieto + dt;
                    anim.speed = nervioso ? 1.4f : 1f;
                    if (accion == "sentado" && quieto > 0.8f && !nervioso)
                    {
                        Animar("Sitting_Idle", 0.8f);
                    }
                    else if (estadoAnim != "Sitting_Idle" || quieto < 0.1f || accion != "sentado")
                    {
                        Animar("Locomocion", 0.6f);
                    }
                }
            }
            else if (rapidezActual > 2.8f)
            {
                Animar("Run", 0.25f);
                anim.speed = Mathf.Clamp(rapidezActual / 5f, 0.75f, 1.5f);
                quieto = 0f;
            }
            else if (rapidezActual > 0.15f)
            {
                Animar("Walk", 0.25f);
                anim.speed = Mathf.Clamp(rapidezActual / 1.2f, 0.5f, 1.7f);
                quieto = 0f;
            }
            else
            {
                quieto = quieto + dt;
                anim.speed = nervioso ? 1.6f : 1f;
                if (accion == "sentado" && quieto > 0.8f && !nervioso)
                {
                    Animar("Sitting_Idle", 0.6f);
                }
                else
                {
                    Animar("Idle", 0.3f);
                }
            }
            float yawAhora = transform.eulerAngles.y;
            float velYaw = Mathf.DeltaAngle(giroAnterior, yawAhora) / Mathf.Max(dt, 0.0001f);
            giroAnterior = yawAhora;
            inclinacionLateral = Mathf.Lerp(inclinacionLateral, Mathf.Clamp(-velYaw * rapidezActual * 0.012f, -14f, 14f), dt * 5f);
            Vector3 nLocal = transform.InverseTransformDirection(normalSuelo);
            Quaternion alinear = Quaternion.FromToRotation(Vector3.up, nLocal);
            modelo.localRotation = Quaternion.Slerp(modelo.localRotation, alinear * Quaternion.Euler(0, 0, inclinacionLateral), dt * 8f);
            if (nervioso)
            {
                modelo.localPosition = new Vector3(Random.Range(-0.006f, 0.006f), -0.03f, 0);
                modelo.localScale = new Vector3(1.15f, 1.0f, 1.15f);
            }
            else
            {
                modelo.localPosition = Vector3.zero;
                modelo.localScale = Vector3.one * 1.15f;
            }
            if (sigue)
            {
                proximoMaullido = proximoMaullido - dt;
                if (proximoMaullido <= 0)
                {
                    Sonidos.instancia.Maullar(transform.position);
                    proximoMaullido = nervioso ? Random.Range(4f, 9f) : Random.Range(35f, 80f);
                }
            }
        }
    }

    void LateUpdate()
    {
        if (huesoCabeza == null || Jugador.instancia == null || !sigue)
        {
            return;
        }
        Vector3 ojo = Jugador.instancia.camara.transform.position;
        Vector3 aJugador = (ojo - huesoCabeza.position).normalized;
        float angulo = Vector3.Angle(transform.forward, aJugador);
        bool mira = Vector3.Distance(ojo, transform.position) < 6f && angulo < 95f && (accion == "quieto" || accion == "sentado");
        giroCabeza = Mathf.MoveTowards(giroCabeza, mira ? 0.6f : 0f, Time.deltaTime * 1.5f);
        if (giroCabeza > 0.01f)
        {
            Quaternion giro = Quaternion.FromToRotation(transform.forward, aJugador);
            huesoCabeza.rotation = Quaternion.Slerp(Quaternion.identity, giro, giroCabeza) * huesoCabeza.rotation;
        }
    }

    public void Guiar()
    {
        if (Time.time < proximaGuia)
        {
            Interfaz.instancia.Aviso("Bigotes te mira y se lame una pata. Ya te mostró algo hace poco.");
            return;
        }
        proximaGuia = Time.time + 12f;
        Vector3 yo = Jugador.instancia.transform.position;
        float mejor = 170f;
        bool hay = false;
        Vector3 elegido = Vector3.zero;
        foreach (Interactuable it in FindObjectsByType<Interactuable>(FindObjectsSortMode.None))
        {
            bool vale = false;
            if (it.tipo == "diario" && it.numero >= 0 && it.numero < Historia.instancia.diariosLeidos.Length && !Historia.instancia.diariosLeidos[it.numero])
            {
                vale = true;
            }
            if (it.tipo == "caja" && it.numero > 0)
            {
                vale = true;
            }
            float d = Vector3.Distance(yo, it.transform.position);
            if (vale && d < mejor && d > 3f)
            {
                mejor = d;
                elegido = it.transform.position;
                hay = true;
            }
        }
        if (Zonas.instancia != null)
        {
            foreach (Transform s in Zonas.instancia.secretos)
            {
                float d = Vector3.Distance(yo, s.position);
                if (!Zonas.instancia.Visitado(s) && d < mejor && d > 3f)
                {
                    mejor = d;
                    elegido = s.position;
                    hay = true;
                }
            }
        }
        if (!hay)
        {
            Interfaz.instancia.Aviso("Bigotes olfatea el aire... y se sienta. No hay nada cerca.");
            accion = "sentado";
            tiempoAccion = 6f;
            return;
        }
        objetivoGuia = elegido;
        accion = "guiar";
        tiempoAccion = 90f;
        Sonidos.instancia.Maullar(transform.position);
        Interfaz.instancia.Aviso("Bigotes levanta las orejas y echa a andar. Síguelo.");
    }

    public void AnimarExterno(string estado)
    {
        if (anim != null)
        {
            Animar(estado, 0.25f);
            anim.speed = 1f;
        }
    }

    public void Acariciar()
    {
        Sonidos.instancia.Maullar(transform.position);
        Sonidos.instancia.Ronronear(transform.position);
        Interfaz.instancia.Aviso("Bigotes ronronea. Te sientes un poco mejor.");
        Necesidades.instancia.Curar(5f);
    }
}
