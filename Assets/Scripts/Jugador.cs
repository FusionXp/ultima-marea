using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class Jugador : MonoBehaviour
{
    public static Jugador instancia;

    public bool puedeMoverse = false;
    public Camera camara;
    public float sensibilidad = 0.1f;

    CharacterController cc;
    float yaw;
    float pitch;
    Vector3 velocidad;
    float distanciaPasos;
    float bob;
    public Brazos brazos;
    public Cuerpo cuerpo;
    float caida;
    float inclinacion;
    bool estabaEnSuelo = true;
    bool estabaEnAgua = false;
    public bool enBarco = false;
    public bool despertando = false;
    public bool escaneando = false;
    float proximoPitido = 0f;
    bool llegoSenal = false;
    GameObject modeloHacha;
    GameObject modeloAntorcha;
    Light luzAntorcha;
    bool antorchaEncendida;
    float golpe;
    float avisoCorriente;
    float ignorarMouse = 0.3f;

    void Awake()
    {
        instancia = this;
        cc = gameObject.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0, 0.9f, 0);
        cc.stepOffset = 0.45f;
        cc.slopeLimit = 50f;

        GameObject c = new GameObject("Camara");
        c.tag = "MainCamera";
        c.transform.SetParent(transform, false);
        c.transform.localPosition = new Vector3(0, 1.62f, 0);
        camara = c.AddComponent<Camera>();
        camara.fieldOfView = 70f;
        camara.nearClipPlane = 0.05f;
        camara.farClipPlane = 1200f;
        c.AddComponent<AudioListener>();

        brazos = c.AddComponent<Brazos>();
        cuerpo = gameObject.AddComponent<Cuerpo>();

        modeloHacha = null;
        GameObject prefabHacha = Resources.Load<GameObject>("Modelos/Hacha");
        if (prefabHacha != null)
        {
            modeloHacha = new GameObject("Hacha");
            modeloHacha.transform.SetParent(brazos.manoDer, false);
            GameObject h = Instantiate(prefabHacha, modeloHacha.transform);
            h.name = "HachaReal";
            h.transform.localPosition = Vector3.zero;
            h.transform.localRotation = Quaternion.Euler(0, brazos.giroHacha, 0);
            Bounds b = Modelos.Limites(h);
            if (b.size.y > 0.01f)
            {
                h.transform.localScale = h.transform.localScale * (0.4f / b.size.y);
            }
        }
        if (modeloHacha == null)
        {
            modeloHacha = Modelos.Crear("Supervivencia/tool-axe", brazos.manoDer, brazos.manoDer.position, 0.42f, 0f);
        }
        if (modeloHacha == null)
        {
            modeloHacha = new GameObject("Hacha");
            modeloHacha.transform.SetParent(brazos.manoDer, false);
            Formas.Pieza(PrimitiveType.Cylinder, modeloHacha.transform, new Vector3(0, 0.2f, 0), new Vector3(0.03f, 0.2f, 0.03f), new Color(0.45f, 0.3f, 0.18f));
            Formas.Pieza(PrimitiveType.Cube, modeloHacha.transform, new Vector3(0, 0.38f, 0.05f), new Vector3(0.04f, 0.1f, 0.15f), new Color(0.55f, 0.55f, 0.55f));
        }
        modeloHacha.transform.localPosition = new Vector3(0.005f, -0.08f, 0.04f);
        modeloHacha.transform.localRotation = Quaternion.Euler(18f, 90f, 0);
        Modelos.SinSombras(modeloHacha);
        modeloHacha.SetActive(false);

        modeloAntorcha = new GameObject("Antorcha");
        modeloAntorcha.transform.SetParent(brazos.manoIzq, false);
        modeloAntorcha.transform.localPosition = new Vector3(0, -0.06f, 0.04f);
        modeloAntorcha.transform.localRotation = Quaternion.Euler(15f, 0, 0);
        Formas.Pieza(PrimitiveType.Cylinder, modeloAntorcha.transform, new Vector3(0, 0.08f, 0), new Vector3(0.03f, 0.18f, 0.03f), new Color(0.4f, 0.28f, 0.16f));
        Formas.PiezaBrillante(PrimitiveType.Sphere, modeloAntorcha.transform, new Vector3(0, 0.27f, 0), new Vector3(0.05f, 0.08f, 0.05f), new Color(1.4f, 0.7f, 0.25f));
        GameObject l = new GameObject("Luz");
        l.transform.SetParent(modeloAntorcha.transform, false);
        l.transform.localPosition = new Vector3(0, 0.45f, 0.25f);
        luzAntorcha = l.AddComponent<Light>();
        luzAntorcha.type = LightType.Point;
        luzAntorcha.range = 16f;
        luzAntorcha.shadows = LightShadows.Soft;
        luzAntorcha.color = new Color(1f, 0.65f, 0.3f);
        Grafica.Puntual(luzAntorcha, 100f);
        Modelos.SinSombras(modeloAntorcha);
        modeloAntorcha.SetActive(false);
    }

    public float NivelAgua()
    {
        float n = Mar.instancia.nivel;
        if (Isla.instancia != null)
        {
            n = Mathf.Max(n, Isla.instancia.NivelAguaDulce(transform.position.x, transform.position.z));
        }
        return n;
    }

    public bool EnAgua()
    {
        return transform.position.y < NivelAgua() - 0.3f;
    }

    void LateUpdate()
    {
        if (camara == null || Interfaz.instancia == null || Isla.instancia == null)
        {
            return;
        }
        Vector3 c = camara.transform.position;
        float n = Mathf.Max(Mar.instancia.nivel, Isla.instancia.NivelAguaDulce(c.x, c.z));
        float debajo = Mathf.Clamp01((n - c.y + 0.05f) / 0.12f);
        if (Juego.instancia == null || Juego.instancia.estado != Estado.Jugando)
        {
            debajo = 0f;
        }
        Interfaz.instancia.BajoAgua(debajo);
    }

    public bool AntorchaEncendida()
    {
        return antorchaEncendida;
    }

    public void Teletransportar(Vector3 pos)
    {
        cc.enabled = false;
        transform.position = pos;
        cc.enabled = true;
        velocidad = Vector3.zero;
    }

    public void ReiniciarCamara()
    {
        camara.transform.SetParent(transform, false);
        camara.transform.localPosition = new Vector3(0, 1.62f, 0);
        camara.transform.localRotation = Quaternion.identity;
        pitch = 0;
    }

    public void PonerPitch(float valor)
    {
        pitch = valor;
        camara.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
    }

    public void MirarHacia(Vector3 punto)
    {
        Vector3 dir = punto - transform.position;
        dir.y = 0;
        if (dir.sqrMagnitude > 0.01f)
        {
            yaw = Quaternion.LookRotation(dir).eulerAngles.y;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
    }

    void Update()
    {
        if (Keyboard.current == null || Mouse.current == null)
        {
            return;
        }
        float dt = Time.deltaTime;
        Keyboard k = Keyboard.current;
        float nivel = NivelAgua();

        if (enBarco || despertando)
        {
            brazos.visible = true;
            brazos.antorcha = false;
            brazos.caminar = 0f;
            brazos.conHacha = false;
            modeloHacha.SetActive(false);
            modeloAntorcha.SetActive(false);
            cuerpo.visible = true;
            cuerpo.cabezaVisible = false;
            cuerpo.velocidad = 0f;
            return;
        }

        if (!puedeMoverse)
        {
            ignorarMouse = 0.3f;
        }
        else if (ignorarMouse > 0)
        {
            ignorarMouse = ignorarMouse - dt;
        }
        if (puedeMoverse && ignorarMouse <= 0)
        {
            Vector2 delta = Vector2.ClampMagnitude(Mouse.current.delta.ReadValue(), 80f) * sensibilidad;
            brazos.Mirar(delta / sensibilidad);
            yaw = yaw + delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        Vector3 mover = Vector3.zero;
        if (puedeMoverse)
        {
            if (k.wKey.isPressed) mover = mover + transform.forward;
            if (k.sKey.isPressed) mover = mover - transform.forward;
            if (k.dKey.isPressed) mover = mover + transform.right;
            if (k.aKey.isPressed) mover = mover - transform.right;
        }
        mover = mover.normalized;
        bool corre = puedeMoverse && k.leftShiftKey.isPressed;
        float rapidez = corre ? 7f : 4.3f;
        bool enAgua = EnAgua();
        if (enAgua)
        {
            rapidez = rapidez * 0.55f;
        }
        Vector3 horizontal = mover * rapidez;

        float pies = transform.position.y;
        bool nadando = pies < nivel - 1.15f;
        if (nadando)
        {
            float objetivo = (nivel - 1.15f - pies) * 2.5f;
            if (puedeMoverse && k.spaceKey.isPressed)
            {
                objetivo = 2f;
            }
            velocidad.y = Mathf.Lerp(velocidad.y, objetivo, dt * 4f);
        }
        else
        {
            if (cc.isGrounded && velocidad.y < 0)
            {
                velocidad.y = -2f;
            }
            if (puedeMoverse && cc.isGrounded && k.spaceKey.wasPressedThisFrame)
            {
                velocidad.y = 5.5f;
            }
            velocidad.y = velocidad.y - 18f * dt;
        }

        if (Mar.instancia.mareaFuerte && pies < Mar.instancia.nivel - 0.4f && Juego.instancia.estado == Estado.Jugando)
        {
            Vector3 fuera = new Vector3(transform.position.x, 0, transform.position.z).normalized;
            horizontal = horizontal + fuera * 2.5f;
            Necesidades.instancia.Dañar(5f * dt);
            avisoCorriente = avisoCorriente - dt;
            if (avisoCorriente <= 0)
            {
                Interfaz.instancia.Aviso("¡La corriente te arrastra! Sube a un lugar alto.");
                avisoCorriente = 6f;
            }
        }

        if (cc.enabled)
        {
            cc.Move((horizontal + Vector3.up * velocidad.y) * dt);
        }

        if ((cc.isGrounded || nadando) && mover.magnitude > 0.1f)
        {
            distanciaPasos = distanciaPasos + rapidez * dt;
            if (distanciaPasos > (corre ? 2.8f : 2.2f))
            {
                distanciaPasos = 0;
                Sonidos.instancia.Paso(enAgua);
            }
        }

        bool enSuelo = cc.isGrounded;
        if (enSuelo && !estabaEnSuelo && velocidad.y < -1f)
        {
            caida = 0.09f;
        }
        estabaEnSuelo = enSuelo;
        if (enAgua && !estabaEnAgua)
        {
            Efectos.Particulas(transform.position + Vector3.up * 0.5f, new Color(0.85f, 0.95f, 1f, 0.8f), 25, 4f, 0.35f, 1f);
            Sonidos.instancia.Paso(true);
        }
        estabaEnAgua = enAgua;
        caida = Mathf.MoveTowards(caida, 0, dt * 0.4f);

        float moviendo = (mover.magnitude > 0.1f && (enSuelo || nadando)) ? 1f : 0f;
        brazos.caminar = Mathf.MoveTowards(brazos.caminar, moviendo, dt * 4f);
        brazos.corriendo = corre;
        brazos.antorcha = antorchaEncendida;
        brazos.visible = puedeMoverse || Juego.instancia.ocupado;
        cuerpo.velocidad = Mathf.Lerp(cuerpo.velocidad, moviendo * rapidez, dt * 8f);
        bool enCine = Cinematica.instancia != null && Cinematica.instancia.enCurso;
        cuerpo.visible = Juego.instancia.estado == Estado.Jugando;
        cuerpo.cabezaVisible = Juego.instancia.estado == Estado.Jugando && enCine;

        if (puedeMoverse)
        {
            if (moviendo > 0)
            {
                bob = bob + dt * (corre ? 12f : 8.5f);
            }
            float amp = Mathf.Lerp(0f, corre ? 0.06f : 0.04f, brazos.caminar);
            float altoCam = 1.62f + Mathf.Sin(bob) * amp - caida;
            if (nadando)
            {
                altoCam = 1.45f + Mathf.Sin(Time.time * 2f) * 0.08f;
            }
            Vector3 lp = camara.transform.localPosition;
            camara.transform.localPosition = new Vector3(Mathf.Cos(bob * 0.5f) * amp * 0.5f, Mathf.Lerp(lp.y, altoCam, dt * 15f), 0);
            float lado = 0;
            if (k.aKey.isPressed) lado = lado + 1f;
            if (k.dKey.isPressed) lado = lado - 1f;
            inclinacion = Mathf.Lerp(inclinacion, lado * 1.8f, dt * 6f);
            camara.transform.localRotation = Quaternion.Euler(pitch, 0, inclinacion);
            float fov = corre && moviendo > 0 ? 77f : 70f;
            camara.fieldOfView = Mathf.Lerp(camara.fieldOfView, fov, dt * 6f);
        }

        if (puedeMoverse)
        {
            Interaccion();
            if (k.fKey.wasPressedThisFrame)
            {
                AlternarAntorcha();
            }
            if (k.qKey.wasPressedThisFrame)
            {
                Bigotes.instancia.Guiar();
            }
            if (k.rKey.wasPressedThisFrame)
            {
                if (Inventario.instancia.radioReparada)
                {
                    escaneando = !escaneando;
                    Interfaz.instancia.Aviso(escaneando ? "Radio: buscando la señal del canal 7...  (R para apagar)" : "Radio apagada.");
                }
                else
                {
                    Interfaz.instancia.Aviso("Necesitas reparar la radio primero.");
                }
            }
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                Golpear();
            }
        }
        else
        {
            Interfaz.instancia.Prompt("");
        }

        Senal();

        if (Juego.instancia.refugio != null)
        {
            Vector3 piso = Juego.instancia.refugio.position + Vector3.up * 5.5f;
            Necesidades.instancia.enRefugio = Vector3.Distance(transform.position, piso) < 4f;
        }

        if (luzAntorcha != null)
        {
            luzAntorcha.intensity = 90f + Mathf.PerlinNoise(Time.time * 7f, 3f) * 40f;
        }
        modeloHacha.SetActive(Inventario.instancia.tieneHacha && !antorchaEncendida);
        brazos.conHacha = modeloHacha.activeSelf;
        brazos.objetoDer = modeloHacha.transform;
        brazos.objetoIzq = modeloAntorcha.transform;
        cuerpo.mirarAbajo = pitch;
        modeloAntorcha.SetActive(antorchaEncendida);
    }

    void Interaccion()
    {
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        Interactuable it = null;
        RaycastHit[] golpes = Physics.RaycastAll(rayo, 3.3f, ~0, QueryTriggerInteraction.Collide);
        float mejor = 999f;
        foreach (RaycastHit h in golpes)
        {
            if (h.collider.GetComponent<CharacterController>() != null)
            {
                continue;
            }
            Interactuable candidato = h.collider.GetComponentInParent<Interactuable>();
            if (candidato != null && h.distance < mejor)
            {
                mejor = h.distance;
                it = candidato;
            }
            else if (candidato == null && !h.collider.isTrigger && h.distance < mejor)
            {
                mejor = h.distance;
                it = null;
            }
        }

        if (it == null)
        {
            Interfaz.instancia.Prompt("");
            return;
        }

        if (it.tipo == "palma")
        {
            if (Inventario.instancia.tieneHacha)
            {
                Interfaz.instancia.Prompt("[Clic izquierdo]  Talar palmera");
            }
            else
            {
                Interfaz.instancia.Prompt("Palmera  (necesitas un hacha para talarla)");
            }
            return;
        }

        Interfaz.instancia.Prompt("[E]  " + it.texto);
        if (Keyboard.current.eKey.wasPressedThisFrame)
        {
            Usar(it);
        }
    }

    void Usar(Interactuable it)
    {
        Necesidades n = Necesidades.instancia;
        if (it.tipo == "coco")
        {
            n.Comer(25);
            n.Beber(15);
            Sonidos.instancia.Comer();
            brazos.Accion("comer");
            Interfaz.instancia.Aviso("Comiste un coco.");
            Historia.instancia.comio = true;
            Efectos.Volar(it.gameObject);
        }
        else if (it.tipo == "arbusto")
        {
            if (it.numero == 1)
            {
                Interfaz.instancia.Aviso("Ya no queda nada. Vuelve mañana.");
                return;
            }
            it.numero = 1;
            it.transform.localScale = Vector3.one * 0.6f;
            brazos.Accion("recoger");
            Efectos.Particulas(it.transform.position + Vector3.up * 0.7f, new Color(0.3f, 0.6f, 0.2f), 18, 2.5f, 0.12f, 0.6f);
            n.Comer(8);
            Inventario.instancia.Agregar("fibra", 2);
            Sonidos.instancia.Recoger();
            Historia.instancia.comio = true;
        }
        else if (it.tipo == "rama" || it.tipo == "piedra")
        {
            Inventario.instancia.Agregar(it.tipo, 1);
            Sonidos.instancia.Recoger();
            brazos.Accion("recoger");
            Efectos.Volar(it.gameObject);
        }
        else if (it.tipo == "agua")
        {
            n.Beber(45);
            Sonidos.instancia.Beber();
            brazos.Accion("beber");
            Interfaz.instancia.Aviso("El agua está fría y dulce.");
            Historia.instancia.comio = true;
        }
        else if (it.tipo == "caja")
        {
            brazos.Accion("recoger");
            Interfaz.instancia.AbrirCofre(it);
        }
        else if (it.tipo == "diario")
        {
            Historia.instancia.LeerDiario(it.numero);
        }
        else if (it.tipo == "fogata")
        {
            n.calor = 100;
            Interfaz.instancia.Aviso("El calor del fuego te reconforta.");
        }
        else if (it.tipo == "refugio")
        {
            Juego.instancia.IntentarDormir();
        }
        else if (it.tipo == "gato")
        {
            Bigotes.instancia.Acariciar();
            brazos.Accion("acariciar");
        }
    }

    void Senal()
    {
        if (!escaneando || Zonas.instancia == null)
        {
            Interfaz.instancia.Senal(-1f);
            return;
        }
        Vector3 a = Zonas.instancia.posRuinas - transform.position;
        a.y = 0f;
        float d = a.magnitude;
        float fuerza = 1f - Mathf.Clamp01(d / 380f);
        Vector3 frente = camara.transform.forward;
        frente.y = 0f;
        float alineado = Vector3.Dot(frente.normalized, a.normalized) * 0.5f + 0.5f;
        float total = Mathf.Clamp01(fuerza * (0.55f + 0.45f * alineado));
        Interfaz.instancia.Senal(total);
        proximoPitido = proximoPitido - Time.deltaTime;
        if (proximoPitido <= 0f)
        {
            proximoPitido = Mathf.Lerp(1.8f, 0.12f, total);
            Sonidos.instancia.Pitido(0.8f + total * 0.6f);
        }
        if (!llegoSenal && d < 12f)
        {
            llegoSenal = true;
            StartCoroutine(Historia.instancia.Dialogo(new string[] { "Nico|Es aquí. La señal sale de este lugar.", "Nico|Alguien mantuvo esto funcionando todos estos años..." }, false));
        }
    }

    void AlternarAntorcha()
    {
        if (!Inventario.instancia.tieneAntorcha)
        {
            Interfaz.instancia.Aviso("No tienes antorcha. Fabrícala con [Tab].");
            return;
        }
        antorchaEncendida = !antorchaEncendida;
        Sonidos.instancia.Clic();
    }

    void Golpear()
    {
        if (!Inventario.instancia.tieneHacha || antorchaEncendida || brazos.Ocupado())
        {
            return;
        }
        brazos.Accion("golpe");
        StartCoroutine(GolpeRetrasado());
    }

    IEnumerator GolpeRetrasado()
    {
        yield return new WaitForSeconds(0.2f);
        Ray rayo = new Ray(camara.transform.position, camara.transform.forward);
        RaycastHit hit;
        if (Physics.Raycast(rayo, out hit, 3.3f, ~0, QueryTriggerInteraction.Ignore))
        {
            Interactuable it = hit.collider.GetComponentInParent<Interactuable>();
            if (it != null && it.tipo == "palma")
            {
                Sonidos.instancia.Golpe();
                Efectos.Particulas(hit.point, new Color(0.75f, 0.58f, 0.38f), 14, 3.5f, 0.1f, 1.2f);
                StartCoroutine(Sacudir(it.transform));
                it.numero++;
                if (it.numero >= 3)
                {
                    it.tipo = "cayendo";
                    StartCoroutine(Talar(it.transform));
                }
            }
        }
    }

    IEnumerator Sacudir(Transform t)
    {
        Quaternion inicio = t.rotation;
        float k = 0;
        while (k < 1f && t != null)
        {
            k = k + Time.deltaTime / 0.35f;
            t.rotation = inicio * Quaternion.Euler(Mathf.Sin(k * 30f) * 2f * (1f - k), 0, 0);
            yield return null;
        }
        if (t != null)
        {
            t.rotation = inicio;
        }
    }

    IEnumerator Talar(Transform palma)
    {
        Sonidos.instancia.Arbol();
        Inventario.instancia.Agregar("madera", 3);
        Collider c = palma.GetComponent<Collider>();
        if (c != null)
        {
            Destroy(c);
        }
        Vector3 eje = Vector3.Cross(Vector3.up, palma.position - transform.position).normalized;
        Quaternion inicio = palma.rotation;
        float t = 0;
        while (t < 1f)
        {
            t = t + Time.deltaTime / 1.6f;
            float angulo = -90f * t * t;
            palma.rotation = Quaternion.AngleAxis(angulo, eje) * inicio;
            yield return null;
        }
        Efectos.Particulas(palma.position + palma.up * 5f, new Color(0.3f, 0.55f, 0.2f), 40, 4f, 0.25f, 0.4f);
        Efectos.Particulas(palma.position + palma.up * 2f, new Color(0.8f, 0.72f, 0.55f), 30, 3f, 0.4f, 0.2f);
        float rebote = 0;
        while (rebote < 1f)
        {
            rebote = rebote + Time.deltaTime / 0.4f;
            palma.rotation = Quaternion.AngleAxis(-90f + Mathf.Sin(rebote * Mathf.PI) * 6f, eje) * inicio;
            yield return null;
        }
        yield return new WaitForSeconds(1.5f);
        float s = 1f;
        Vector3 escala = palma.localScale;
        while (s > 0)
        {
            s = s - Time.deltaTime;
            palma.localScale = escala * Mathf.Max(0, s);
            yield return null;
        }
        Destroy(palma.gameObject);
    }
}
