using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.HighDefinition;

public class Cinematica : MonoBehaviour
{
    public static Cinematica instancia;

    public bool enCurso = false;
    public bool saltar = false;
    public bool saltarTodo = false;
    float tInicio = 0f;

    public IEnumerator ProbarTormenta(float desde)
    {
        Interfaz.instancia.MostrarMenu(false);
        Estado antes = Juego.instancia.estado;
        Juego.instancia.estado = Estado.Intro;
        Tomar();
        tInicio = desde;
        Interfaz.instancia.PonerNegro(1f);
        yield return Tormenta();
        tInicio = 0f;
        Interfaz.instancia.PonerNegro(0f);
        Soltar();
        Juego.instancia.estado = antes;
        Interfaz.instancia.MostrarMenu(true);
    }

    Transform cam;

    void Awake()
    {
        instancia = this;
    }

    void Update()
    {
        if (saltarTodo)
        {
            saltar = true;
        }
        if (enCurso && Keyboard.current != null)
        {
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.enterKey.wasPressedThisFrame)
            {
                saltar = true;
            }
        }
    }

    public IEnumerator ProbarDespertar()
    {
        Interfaz.instancia.MostrarMenu(false);
        Estado antes = Juego.instancia.estado;
        Juego.instancia.estado = Estado.Intro;
        Tomar();
        Jugador.instancia.Teletransportar(Isla.instancia.posInicio + Vector3.up * 0.3f);
        yield return Despertar();
        Interfaz.instancia.PonerNegro(0f);
        Juego.instancia.estado = antes;
        Soltar();
    }

    void Tomar()
    {
        cam = Jugador.instancia.camara.transform;
        cam.SetParent(null, true);
        enCurso = true;
        saltar = false;
        Interfaz.instancia.Letterbox(true);
        Interfaz.instancia.MostrarHUD(false);
    }

    void Soltar()
    {
        Jugador.instancia.ReiniciarCamara();
        enCurso = false;
        saltar = false;
        Interfaz.instancia.Letterbox(false);
        if (Juego.instancia.estado == Estado.Jugando)
        {
            Interfaz.instancia.MostrarHUD(true);
        }
    }

    IEnumerator Mover(Vector3 desde, Vector3 hasta, Vector3 mirarDesde, Vector3 mirarHasta, float duracion)
    {
        float t = 0;
        while (t < 1f)
        {
            t = t + Time.deltaTime / duracion;
            float s = Mathf.SmoothStep(0f, 1f, t);
            cam.position = Vector3.Lerp(desde, hasta, s);
            Vector3 mira = Vector3.Lerp(mirarDesde, mirarHasta, s);
            cam.rotation = Quaternion.LookRotation(mira - cam.position);
            if (saltar)
            {
                break;
            }
            yield return null;
        }
    }


    Transform Buscar(Transform raiz, string nombre)
    {
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == nombre)
            {
                return t;
            }
        }
        return null;
    }

    Light NuevaLuz(Transform padre, Vector3 pos, Color color, float candelas, float rango, bool sombras)
    {
        GameObject g = new GameObject("LuzIntro");
        g.transform.SetParent(padre, false);
        g.transform.position = pos;
        Light l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.range = rango;
        l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        Grafica.Puntual(l, candelas);
        return l;
    }

    IEnumerator Tormenta()
    {
        GameObject prefab = Resources.Load<GameObject>("Cabina/GaviotaCabina");
        if (prefab == null)
        {
            yield return TormentaVieja();
            yield break;
        }
        Interfaz ui = Interfaz.instancia;
        Mar mar = Mar.instancia;
        Sonidos son = Sonidos.instancia;
        Jugador j = Jugador.instancia;
        Vector3 centro = new Vector3(0, 0, -650f);

        Reloj.instancia.hora = 1.5f;
        mar.mareaFuerte = true;
        mar.VientoYa(40f);
        son.tormentaBarco = true;
        son.fuerzaTormenta = 0.8f;

        GameObject raiz = new GameObject("BarcoIntro");
        raiz.transform.position = centro;
        GameObject modelo = Instantiate(prefab, raiz.transform);
        modelo.transform.localPosition = Vector3.zero;
        modelo.transform.localRotation = Quaternion.identity;
        Transform m = modelo.transform;
        Transform pJug = Buscar(m, "PuntoJugador");
        Transform pMirar = Buscar(m, "PuntoMirar");
        Transform pGato = Buscar(m, "PuntoGato");
        Transform pLuz = Buscar(m, "PuntoLuz");
        Transform pRadio = Buscar(m, "PuntoRadio");
        Transform timon = Buscar(m, "Timon");
        Transform farol = Buscar(m, "Farol");
        foreach (MeshRenderer mr in m.GetComponentsInChildren<MeshRenderer>())
        {
            if (mr.name.StartsWith("Casco") || mr.name.StartsWith("Timon") || mr.name.StartsWith("Farol"))
            {
                continue;
            }
            mr.gameObject.AddComponent<BoxCollider>();
        }

        System.Collections.Generic.List<Transform> colgantes = new System.Collections.Generic.List<Transform>();
        System.Collections.Generic.List<Transform> limpias = new System.Collections.Generic.List<Transform>();
        foreach (Transform hijo in m.GetComponentsInChildren<Transform>())
        {
            if (hijo.name.StartsWith("Colgante_"))
            {
                colgantes.Add(hijo);
            }
            if (hijo.name.StartsWith("Limpia"))
            {
                limpias.Add(hijo);
            }
            if (hijo.name.StartsWith("LuzNav"))
            {
                Color cl = hijo.name.Contains("Roja") ? new Color(1f, 0.1f, 0.05f) : (hijo.name.Contains("Verde") ? new Color(0.1f, 1f, 0.25f) : new Color(1f, 0.95f, 0.85f));
                NuevaLuz(hijo, hijo.position, cl, 30f, 6f, false);
            }
            if (hijo.name.StartsWith("Pared_") || hijo.name.StartsWith("Techo_"))
            {
                int c2 = hijo.name.LastIndexOf('_');
                int c1 = hijo.name.IndexOf('_');
                string nom = hijo.name.Substring(c1 + 1, c2 - c1 - 1);
                float tam = float.Parse(hijo.name.Substring(c2 + 1), System.Globalization.CultureInfo.InvariantCulture);
                GameObject pp = Modelos.Crear("Vegetacion/" + nom, m, hijo.position, tam, 0f);
                if (pp != null)
                {
                    Bounds bb = Modelos.Limites(pp);
                    float mayor = Mathf.Max(bb.size.x, Mathf.Max(bb.size.y, bb.size.z));
                    pp.transform.localScale = pp.transform.localScale * (tam / Mathf.Max(0.01f, mayor));
                    if (hijo.name.StartsWith("Pared_"))
                    {
                        Vector3 pared = hijo.position - pJug.position;
                        pared = pared - Vector3.Dot(pared, m.up) * m.up;
                        bb = Modelos.Limites(pp);
                        Vector3 fino = bb.size.x < bb.size.z ? Vector3.right : Vector3.forward;
                        pp.transform.rotation = Quaternion.FromToRotation(fino, -pared.normalized) * pp.transform.rotation;
                        bb = Modelos.Limites(pp);
                        pp.transform.position = pp.transform.position + (hijo.position - bb.center);
                    }
                    else
                    {
                        GameObject pivote = new GameObject("Colgante_" + nom);
                        pivote.transform.SetParent(m, false);
                        pivote.transform.position = hijo.position;
                        bb = Modelos.Limites(pp);
                        pp.transform.position = pp.transform.position + (hijo.position - new Vector3(bb.center.x, bb.max.y, bb.center.z));
                        pp.transform.SetParent(pivote.transform, true);
                        colgantes.Add(pivote.transform);
                    }
                }
                continue;
            }
            if (!hijo.name.StartsWith("Prop_"))
            {
                continue;
            }
            int corte = hijo.name.LastIndexOf('_');
            string nombre = hijo.name.Substring(5, corte - 5);
            float alto = float.Parse(hijo.name.Substring(corte + 1), System.Globalization.CultureInfo.InvariantCulture);
            GameObject p = Modelos.Crear("Vegetacion/" + nombre, m, hijo.position, alto, Random.Range(0f, 360f));
            if (p != null && nombre == "lifebuoy")
            {
                Bounds b = Modelos.Limites(p);
                float ancho = Mathf.Max(b.size.x, b.size.z);
                p.transform.localScale = p.transform.localScale * (alto / Mathf.Max(0.01f, ancho));
                Vector3 pared = hijo.position - pJug.position;
                pared = pared - Vector3.Dot(pared, m.up) * m.up;
                p.transform.rotation = Quaternion.FromToRotation(Vector3.up, pared.normalized);
                b = Modelos.Limites(p);
                p.transform.position = p.transform.position + (hijo.position - b.center);
            }
        }

        Vector3 adelanteLocal = m.InverseTransformDirection(pMirar.position - pJug.position);
        adelanteLocal.y = 0;
        adelanteLocal.Normalize();
        Debug.Log("ADELANTE " + adelanteLocal);
        Quaternion baseRot = Quaternion.Inverse(Quaternion.LookRotation(adelanteLocal));
        raiz.transform.rotation = baseRot;

        Vector3 ojoLocal = m.InverseTransformPoint(pJug.position);
        Vector3 posJ = j.transform.position;
        Quaternion rotJ = j.transform.rotation;
        CharacterController cc = j.GetComponent<CharacterController>();
        cc.enabled = false;
        j.enBarco = true;
        j.transform.SetParent(m, false);
        j.transform.localPosition = ojoLocal - Vector3.up * 1.62f;
        j.transform.localRotation = Quaternion.LookRotation(adelanteLocal);

        cam.SetParent(m, false);
        cam.localPosition = ojoLocal;
        Quaternion camBase = Quaternion.LookRotation(adelanteLocal);
        cam.localRotation = camBase;
        Camera camara = cam.GetComponent<Camera>();
        camara.nearClipPlane = 0.03f;

        Vector3 adelante = m.TransformDirection(adelanteLocal);
        Vector3 derecha = Vector3.Cross(m.up, adelante).normalized;
        Vector3 ejeLocal = timon.InverseTransformDirection(-adelante);
        Quaternion timonBase = timon.localRotation;
        GameObject agarreDer = new GameObject("AgarreDer");
        GameObject agarreIzq = new GameObject("AgarreIzq");
        Vector3 radDer = (m.up * Mathf.Cos(50f * Mathf.Deg2Rad) + derecha * Mathf.Sin(50f * Mathf.Deg2Rad)).normalized;
        Vector3 radIzq = (m.up * Mathf.Cos(50f * Mathf.Deg2Rad) - derecha * Mathf.Sin(50f * Mathf.Deg2Rad)).normalized;
        agarreDer.transform.position = timon.position + radDer * 0.44f;
        agarreDer.transform.rotation = Quaternion.LookRotation(adelante, radDer);
        agarreIzq.transform.position = timon.position + radIzq * 0.44f;
        agarreIzq.transform.rotation = Quaternion.LookRotation(adelante, radIzq);
        agarreDer.transform.SetParent(timon, true);
        agarreIzq.transform.SetParent(timon, true);
        j.brazos.fijoDer = agarreDer.transform;
        j.brazos.fijoIzq = agarreIzq.transform;

        Light farolLuz = NuevaLuz(farol != null ? farol : m, pLuz.position, new Color(1f, 0.62f, 0.3f), 260f, 9f, true);
        if (farol != null)
        {
            foreach (Renderer r in farol.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        Light radioLuz = NuevaLuz(m, pRadio.position - adelante * 0.12f + m.up * 0.05f, new Color(0.3f, 1f, 0.6f), 0.8f, 1.2f, false);
        Light rayo = NuevaLuz(m, pJug.position + adelante * 40f + m.up * 25f, new Color(0.75f, 0.82f, 1f), 0f, 200f, false);
        GameObject foco = new GameObject("FocoProa");
        foco.transform.SetParent(m, false);
        foco.transform.position = pJug.position + adelante * 1.2f + m.up * 1.5f;
        foco.transform.rotation = Quaternion.LookRotation(adelante - m.up * 0.12f, m.up);
        Light lf = foco.AddComponent<Light>();
        lf.type = LightType.Spot;
        lf.spotAngle = 55f;
        lf.innerSpotAngle = 25f;
        lf.range = 160f;
        lf.color = new Color(1f, 0.93f, 0.8f);
        lf.shadows = LightShadows.Soft;
        Grafica.Puntual(lf, 120000f);
        HDAdditionalLightData hdFoco = lf.GetComponent<HDAdditionalLightData>();
        if (hdFoco != null)
        {
            hdFoco.volumetricDimmer = 0.25f;
        }

        GameObject gato = null;
        GatoAsustado miedo = null;
        GameObject gatoPrefab = Resources.Load<GameObject>("Personaje/Bigotes/BigotesGato");
        float pisoLocal = ojoLocal.y - 1.62f;
        Vector3 bancoLocal = m.InverseTransformPoint(pGato.position);
        Transform pRincon = Buscar(m, "PuntoRincon");
        Transform pBajoBanco = Buscar(m, "PuntoBajoBanco");
        Vector3 rinconLocal = pRincon != null ? m.InverseTransformPoint(pRincon.position) : ojoLocal + adelanteLocal * 0.3f + Vector3.right * 0.8f;
        Vector3 frenteBancoLocal = pBajoBanco != null ? m.InverseTransformPoint(pBajoBanco.position) : bancoLocal + Vector3.right * 0.5f;
        rinconLocal.y = pisoLocal;
        frenteBancoLocal.y = pisoLocal;
        Vector3 piesLocal = ojoLocal + adelanteLocal * 0.15f + Vector3.Cross(Vector3.up, adelanteLocal) * 0.28f;
        piesLocal.y = pisoLocal;
        if (gatoPrefab != null)
        {
            gato = new GameObject("GatoIntro");
            gato.transform.SetParent(m, false);
            gato.transform.localPosition = bancoLocal;
            gato.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, adelanteLocal), Vector3.up);
            GameObject modeloGato = Instantiate(gatoPrefab, gato.transform);
            modeloGato.transform.localPosition = Vector3.zero;
            modeloGato.transform.localRotation = Quaternion.identity;
            modeloGato.transform.localScale = Vector3.one * 1.15f;
            miedo = gato.AddComponent<GatoAsustado>();
            miedo.mirar = cam;
        }

        Material vidrio = null;
        foreach (MeshRenderer mr in m.GetComponentsInChildren<MeshRenderer>())
        {
            if (mr.sharedMaterial != null && mr.sharedMaterial.name.StartsWith("Mat_Vidrio"))
            {
                if (vidrio == null)
                {
                    vidrio = new Material(mr.sharedMaterial);
                }
                mr.sharedMaterial = vidrio;
            }
        }
        foreach (Renderer r in j.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        foreach (Renderer r in cam.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        GameObject lluvia = CrearLluvia();
        lluvia.transform.SetParent(raiz.transform, false);
        lluvia.transform.position = pJug.position + m.up * 9f + adelante * 3f;
        ParticleSystem pl = lluvia.GetComponent<ParticleSystem>();
        var col = pl.collision;
        col.enabled = true;
        col.type = ParticleSystemCollisionType.World;
        col.quality = ParticleSystemCollisionQuality.Low;
        col.lifetimeLoss = 1f;
        col.radiusScale = 0.5f;

        GameObject olaPrefab = Resources.Load<GameObject>("Cabina/OlaGigante");
        GameObject ola = null;
        Vector3 inicioOla = centro + Vector3.forward * 200f + Vector3.down * 20f;
        if (olaPrefab != null)
        {
            ola = Instantiate(olaPrefab, inicioOla, baseRot);
            ola.transform.localScale = Vector3.one;
        }

        ui.Letterbox(false);
        StartCoroutine(ui.Fundido(0f, 2.5f));

        float t = tInicio;
        float giro = 0f;
        float giroObjetivo = 0f;
        float proximoRayo = 2.5f;
        float proximoCrujido = 1.5f;
        float proximoMaullido = 4f;
        float miraYaw = 0f;
        float miraPitch = 0f;
        float temblor = 0.2f;
        float escora = 0f;
        float alturaSuave = 0f;
        float olaAvance = 0f;
        int paso = 0;
        int pasoGato = tInicio > 9f ? 2 : 0;
        if (miedo != null && tInicio > 9f)
        {
            gato.transform.localPosition = rinconLocal;
        }
        float duracion = 50f;
        while (t < duracion && !saltar)
        {
            float dt = Time.deltaTime;
            t = t + dt;
            float fuerza = Mathf.Clamp01(t / 30f);
            son.fuerzaTormenta = 0.75f + fuerza * 0.25f;

            float h = mar.AlturaOla(centro.x, centro.z);
            alturaSuave = Mathf.Lerp(alturaSuave, h, dt * 2f);
            float proa = mar.AlturaOla(centro.x + adelante.x * 5f, centro.z + adelante.z * 5f);
            float popa = mar.AlturaOla(centro.x - adelante.x * 5f, centro.z - adelante.z * 5f);
            float babor = mar.AlturaOla(centro.x - derecha.x * 2f, centro.z - derecha.z * 2f);
            float estribor = mar.AlturaOla(centro.x + derecha.x * 2f, centro.z + derecha.z * 2f);
            float cabeceo = Mathf.Clamp(Mathf.Atan2(popa - proa, 10f) * Mathf.Rad2Deg * 0.6f, -8f, 8f);
            float balanceo = Mathf.Clamp(Mathf.Atan2(babor - estribor, 4f) * Mathf.Rad2Deg * 0.5f, -10f, 10f);
            balanceo = balanceo + Mathf.Sin(t * 0.9f) * (6f + fuerza * 10f) + escora;
            cabeceo = cabeceo + Mathf.Sin(t * 0.6f + 1f) * (3f + fuerza * 5f);
            if (ola != null && paso >= 6)
            {
                cabeceo = cabeceo + Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(olaAvance * 1.4f)) * 16f;
            }
            raiz.transform.position = new Vector3(centro.x, alturaSuave + 0.2f, centro.z);
            raiz.transform.rotation = Quaternion.Euler(cabeceo, 0, -balanceo) * baseRot;

            giro = Mathf.Lerp(giro, giroObjetivo + Mathf.Sin(t * 3.1f) * 4f * fuerza, dt * 2.5f);
            if (Random.value < dt * 0.6f)
            {
                giroObjetivo = Random.Range(-35f, 35f) * (0.4f + fuerza);
            }
            timon.localRotation = timonBase * Quaternion.AngleAxis(giro, ejeLocal);

            if (farol != null)
            {
                farol.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.7f) * 18f * (0.5f + fuerza), 0, Mathf.Sin(t * 1.3f + 0.5f) * 14f * (0.5f + fuerza));
            }
            Grafica.Puntual(farolLuz, 220f + Mathf.PerlinNoise(t * 9f, 1f) * 80f);
            if (vidrio != null)
            {
                vidrio.SetTextureOffset("_BaseColorMap", new Vector2(Mathf.Sin(t * 0.2f) * 0.05f, t * 0.12f));
            }

            proximoRayo = proximoRayo - dt;
            if (proximoRayo <= 0f)
            {
                Reloj.instancia.relampago = 0.45f;
                Grafica.Puntual(rayo, 400000f);
                StartCoroutine(TruenoTarde(Random.Range(0.2f, 1.4f)));
                proximoRayo = Random.Range(3f, 7f) * (1.2f - fuerza * 0.5f);
                if (miedo != null && miedo.Llego() && Random.value < 0.7f)
                {
                    miedo.Sobresalto();
                }
            }
            Reloj.instancia.relampago = Mathf.Max(Reloj.instancia.relampago, 0.035f);
            float luzRayo = Reloj.instancia.relampago / 0.45f;
            Grafica.Puntual(rayo, luzRayo * luzRayo * 600000f);

            proximoCrujido = proximoCrujido - dt;
            if (proximoCrujido <= 0f)
            {
                if (Random.value < 0.25f)
                {
                    son.Caida();
                }
                son.CrujeMadera();
                proximoCrujido = Random.Range(2.5f, 6f);
            }
            proximoMaullido = proximoMaullido - dt;
            if (proximoMaullido <= 0f && gato != null)
            {
                son.Maullar(gato.transform.position, true);
                proximoMaullido = Random.Range(5f, 10f);
            }
            for (int c = 0; c < colgantes.Count; c++)
            {
                float fase = c * 1.7f;
                colgantes[c].localRotation = Quaternion.Euler(Mathf.Sin(t * 1.5f + fase) * 14f * (0.5f + fuerza) + cabeceo * 0.8f, 0, Mathf.Sin(t * 1.1f + fase) * 10f * (0.5f + fuerza) - balanceo * 0.9f);
            }
            for (int c = 0; c < limpias.Count; c++)
            {
                limpias[c].localRotation = Quaternion.AngleAxis(Mathf.Sin(t * 2.6f + c * 0.15f) * 55f, Vector3.forward);
            }

            if (paso == 0 && t > 2.5f)
            {
                paso = 1;
                ui.Subtitulo("Nico", "Vamos, Gaviota... aguanta. Aguanta un poco más.", 4f);
            }
            if (paso == 1 && t > 7f)
            {
                paso = 2;
                ui.Subtitulo("Nico", "Tranquilo, Bigotes. Quédate ahí abajo, no te muevas.", 4f);
            }
            if (miedo != null)
            {
                if (pasoGato == 0 && t > 8.6f)
                {
                    pasoGato = 1;
                    miedo.Saltar(frenteBancoLocal, 0.3f, 0.55f);
                    son.Maullar(gato.transform.position, true);
                }
                if (pasoGato == 1 && t > 9.6f && miedo.Llego())
                {
                    pasoGato = 2;
                    miedo.Correr(rinconLocal, 2.6f);
                }
                if (pasoGato == 2 && t > 21.2f)
                {
                    pasoGato = 3;
                    miedo.Resbalar(new Vector3(-1.6f, 0, 0.4f));
                    son.Maullar(gato.transform.position, true);
                }
                if (pasoGato == 3 && t > 23f)
                {
                    pasoGato = 4;
                    miedo.Correr(rinconLocal, 2.4f);
                }
                if (pasoGato == 4 && t > 26.5f)
                {
                    pasoGato = 5;
                    miedo.Bufar();
                    son.Maullar(gato.transform.position, true);
                }
                if (pasoGato == 5 && t > 31f)
                {
                    pasoGato = 6;
                    miedo.Bufar();
                }
                if (pasoGato == 6 && t > 32.6f)
                {
                    pasoGato = 7;
                    miedo.Correr(piesLocal, 2.8f);
                }
            }
            if (paso == 2 && t > 12.5f)
            {
                paso = 3;
                son.radioEncendida = true;
                ui.Subtitulo("Radio", "...Gaviota... ¿me copian?... perdemos su seña...", 3.5f);
            }
            if (paso == 3 && t > 16.5f)
            {
                paso = 4;
                ui.Subtitulo("Nico", "¡Aquí el Gaviota! ¡Mayday, mayday! ¡Nos está entrando agua!", 4f);
            }
            if (paso == 4 && t > 21f)
            {
                paso = 5;
                son.radioEncendida = false;
                escora = 22f;
                giroObjetivo = -80f;
                temblor = 0.8f;
                son.CrujeMadera();
                son.Caida();
                son.Papeles();
                ui.Subtitulo("Nico", "¡No, no, no! ¡Vuelve! ¡VUELVE!", 3f);
            }
            if (paso == 5 && t > 25f)
            {
                paso = 6;
                escora = 0f;
                giroObjetivo = 10f;
                Reloj.instancia.relampago = 1f;
                son.TruenoCerca();
                ui.Subtitulo("Nico", "...Dios mío.", 3f);
                son.OlaViene();
            }
            if (paso == 6 && t > 33f)
            {
                paso = 7;
                ui.Subtitulo("Nico", "¡Bigotes! ¡Agárrate!", 2.5f);
                son.Maullar(gato != null ? gato.transform.position : cam.position);
            }

            escora = Mathf.MoveTowards(escora, 0f, dt * 1.5f);
            float yawGato = 100f;
            float pitchGato = 30f;
            if (gato != null)
            {
                Vector3 dg = m.InverseTransformPoint(gato.transform.position) - ojoLocal;
                Vector3 plano = new Vector3(dg.x, 0, dg.z);
                yawGato = Vector3.SignedAngle(adelanteLocal, plano, Vector3.up);
                pitchGato = Mathf.Atan2(-dg.y, plano.magnitude) * Mathf.Rad2Deg;
            }
            Vector3 dr = m.InverseTransformPoint(pRadio.position) - ojoLocal;
            float yawRadio = Vector3.SignedAngle(adelanteLocal, new Vector3(dr.x, 0, dr.z), Vector3.up);
            float miraYawObj = 0f;
            float miraPitchObj = 0f;
            if (paso == 2 && t < 10.5f)
            {
                miraYawObj = yawGato * 0.9f;
                miraPitchObj = pitchGato * 0.9f;
            }
            if (paso == 3 || paso == 4)
            {
                miraYawObj = yawRadio * 0.8f;
                miraPitchObj = 22f;
            }
            if (paso >= 6)
            {
                miraPitchObj = -6f - Mathf.Clamp01(olaAvance) * 6f;
                temblor = 0.5f + Mathf.Clamp01(olaAvance) * 1.2f;
            }
            if (paso == 7 && t < 35f)
            {
                miraYawObj = yawGato * 0.8f;
                miraPitchObj = pitchGato * 0.8f;
            }
            miraYaw = Mathf.Lerp(miraYaw, miraYawObj, dt * 2f);
            miraPitch = Mathf.Lerp(miraPitch, miraPitchObj, dt * 2f);
            float sx = (Mathf.PerlinNoise(t * 6f, 0f) - 0.5f) * temblor * 2f;
            float sy = (Mathf.PerlinNoise(0f, t * 6f) - 0.5f) * temblor * 2f;
            cam.localRotation = camBase * Quaternion.Euler(miraPitch + sy, miraYaw + sx, -balanceo * 0.25f);
            temblor = Mathf.MoveTowards(temblor, 0.25f, dt * 0.3f);

            if (ola != null && paso >= 6)
            {
                if (olaAvance == 0f && t > 26f)
                {
                    olaAvance = Mathf.Clamp01((t - 25f) / 14f);
                }
                olaAvance = olaAvance + dt / 14f;
                son.olaCerca = Mathf.Clamp01(olaAvance * 1.2f);
                if (Random.value < dt * 0.9f)
                {
                    Reloj.instancia.relampago = 0.45f;
                    Grafica.Puntual(rayo, 400000f);
                }
                float a = Mathf.Clamp01(olaAvance);
                Vector3 destino = centro + Vector3.forward * 13f + Vector3.down * 1f;
                ola.transform.position = Vector3.Lerp(inicioOla, destino, a * a * (3f - 2f * a));
                if (olaAvance >= 1f)
                {
                    break;
                }
            }
            yield return null;
        }

        son.olaCerca = 0f;
        son.Ola();
        son.TruenoCerca();
        son.Caida();
        Reloj.instancia.relampago = 1f;
        float golpe = 0f;
        while (golpe < 0.6f && !saltar)
        {
            golpe = golpe + Time.deltaTime;
            cam.localRotation = camBase * Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-8f, 8f), Random.Range(-15f, 15f) + golpe * 60f);
            ui.PonerNegro(golpe / 0.6f);
            yield return null;
        }
        ui.PonerNegro(1f);

        j.brazos.fijoDer = null;
        j.brazos.fijoIzq = null;
        foreach (Renderer r in j.GetComponentsInChildren<Renderer>(true))
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        cam.SetParent(null, true);
        camara.nearClipPlane = 0.05f;
        j.transform.SetParent(null, true);
        j.transform.position = posJ;
        j.transform.rotation = rotJ;
        j.enBarco = false;
        cc.enabled = true;
        son.tormentaBarco = false;
        son.radioEncendida = false;
        Destroy(lluvia);
        Destroy(raiz);
        if (ola != null)
        {
            Destroy(ola);
        }
        mar.mareaFuerte = false;
        mar.VientoYa(18f);
        Reloj.instancia.relampago = 0f;
        yield return Esperar(1.5f);
    }

    IEnumerator TruenoTarde(float espera)
    {
        yield return new WaitForSeconds(espera);
        Sonidos.instancia.Trueno();
    }

    IEnumerator TormentaVieja()
    {
        Interfaz ui = Interfaz.instancia;
        Mar mar = Mar.instancia;
        Vector3 centro = new Vector3(0, 0, -650f);
        GameObject barco = Modelos.Crear("Vegetacion/gaviota", null, centro, 8.4f, 90f);
        if (barco == null || saltar)
        {
            yield break;
        }
        Reloj.instancia.hora = 1.5f;
        mar.mareaFuerte = true;
        mar.VientoYa(48f);
        Barco b = barco.AddComponent<Barco>();

        GameObject faro = new GameObject("FaroBarco");
        faro.transform.SetParent(barco.transform, false);
        faro.transform.position = centro + Vector3.up * 7f;
        Light lf = faro.AddComponent<Light>();
        lf.type = LightType.Point;
        lf.range = 30f;
        lf.color = new Color(1f, 0.8f, 0.5f);
        Grafica.Puntual(lf, 900f);

        Vector3 dir = new Vector3(0.6f, 0, 1f).normalized;
        GameObject brillo = new GameObject("Brillo");
        brillo.transform.position = centro + dir * 28f + Vector3.down * 3f;
        Light lb = brillo.AddComponent<Light>();
        lb.type = LightType.Point;
        lb.range = 40f;
        lb.color = new Color(0.3f, 0.9f, 1f);
        Grafica.Puntual(lb, 0f);

        GameObject gato = null;
        GameObject prefab = Resources.Load<GameObject>("Vegetacion/gato");
        if (prefab != null)
        {
            gato = Instantiate(prefab, centro + Vector3.up * 2.15f - dir * 2.5f, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 180f, 0));
            gato.transform.SetParent(barco.transform, true);
        }

        GameObject lluvia = CrearLluvia();
        StartCoroutine(ui.Fundido(0f, 2f));

        float t = 0f;
        float proximo = 1f;
        bool dicho = false;
        while (t < 8f && !saltar)
        {
            t = t + Time.deltaTime;
            float ang = (200f + t * 18f) * Mathf.Deg2Rad;
            Vector3 p = barco.transform.position;
            cam.position = p + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * 24f + Vector3.up * 6f;
            cam.rotation = Quaternion.LookRotation(p + Vector3.up * 2f - cam.position);
            if (t > proximo)
            {
                Reloj.instancia.relampago = 1f;
                if (Random.value < 0.6f)
                {
                    Sonidos.instancia.Trueno();
                }
                proximo = t + Random.Range(1.5f, 3f);
            }
            if (t > 2f && !dicho)
            {
                dicho = true;
                ui.Subtitulo("Nico", "Bigotes, ven aquí. No te acerques a la borda.", 3.5f);
            }
            yield return null;
        }

        t = 0f;
        dicho = false;
        Vector3 mira = gato != null ? gato.transform.position : barco.transform.position + Vector3.up * 1.2f;
        while (t < 7f && !saltar)
        {
            t = t + Time.deltaTime;
            if (gato != null)
            {
                mira = gato.transform.position;
            }
            cam.position = mira - dir * 2.2f + Vector3.up * 1.3f;
            cam.rotation = Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(brillo.transform.position - cam.position), Time.deltaTime * 2f);
            Grafica.Puntual(lb, Mathf.Clamp01(t / 5f) * (3000f + Mathf.Sin(t * 9f) * 1500f));
            if (t > 1.5f && !dicho)
            {
                dicho = true;
                Sonidos.instancia.Susto();
                ui.Subtitulo("Nico", "¿Escuchaste eso...? Viene de abajo.", 3.5f);
            }
            yield return null;
        }

        t = 0f;
        Sonidos.instancia.Trueno();
        while (t < 4f && !saltar)
        {
            t = t + Time.deltaTime;
            Vector3 p = barco.transform.position;
            cam.position = p - dir * 30f + Vector3.up * 2.5f + Random.insideUnitSphere * 0.25f * t;
            cam.rotation = Quaternion.LookRotation(p + Vector3.up * 3f - cam.position);
            b.golpe = t * 14f;
            b.hundir = t * 0.8f;
            if (Random.value < 0.04f)
            {
                Reloj.instancia.relampago = 1f;
            }
            yield return null;
        }

        ui.PonerNegro(1f);
        Sonidos.instancia.Trueno();
        Destroy(lluvia);
        Destroy(brillo);
        Destroy(barco);
        mar.mareaFuerte = false;
        mar.VientoYa(18f);
        Reloj.instancia.relampago = 0f;
        yield return Esperar(1f);
    }

    GameObject CrearLluvia()
    {
        GameObject g = new GameObject("Lluvia");
        g.transform.SetParent(cam, false);
        g.transform.localPosition = new Vector3(0, 8f, 6f);
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.8f;
        main.startSpeed = 0f;
        main.startSize = 0.035f;
        main.maxParticles = 4000;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startColor = new Color(0.75f, 0.8f, 0.85f, 0.45f);
        var em = ps.emission;
        em.rateOverTime = 2500f;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(30f, 1f, 30f);
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-3f);
        vel.y = new ParticleSystem.MinMaxCurve(-26f);
        vel.z = new ParticleSystem.MinMaxCurve(0f);
        ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.lengthScale = 5f;
        r.sharedMaterial = Materiales.ParticulaAlfa();
        return g;
    }

    IEnumerator Esperar(float segundos)
    {
        float t = 0;
        while (t < segundos && !saltar)
        {
            t = t + Time.deltaTime;
            yield return null;
        }
    }

    public IEnumerator Intro()
    {
        Tomar();
        Interfaz ui = Interfaz.instancia;
        Isla isla = Isla.instancia;
        ui.PonerNegro(1f);
        Sonidos.instancia.Musica(null);
        Reloj.instancia.hora = 6.35f;
        yield return Esperar(1f);

        Sonidos.instancia.Trueno();
        yield return ui.TextoCine("Océano Pacífico Sur\n2 de marzo, 1:47 a.m.", 46, 4f);
        yield return ui.TextoCine("El Gaviota llevaba seis días buscando\nun sonido que no debía existir.", 42, 4.5f);
        yield return Tormenta();
        ui.PonerNegro(1f);
        Sonidos.instancia.Trueno();
        yield return ui.TextoCine("Esa noche, por fin, lo escuchamos.", 42, 4f);

        Sonidos.instancia.Musica(Sonidos.instancia.clipMenu);
        Vector3 inicio = new Vector3(-60f, 35f, -420f);
        Vector3 cerca = isla.posInicio + new Vector3(-25f, 14f, -40f);
        Vector3 centro = new Vector3(0, 10f, 0);
        StartCoroutine(ui.Fundido(0f, 3f));
        StartCoroutine(ui.TextoCine("<b>ÚLTIMA MAREA</b>", 110, 6f));
        yield return Mover(inicio, cerca, centro, isla.posInicio, 13f);

        yield return ui.Fundido(1f, 1.2f);
        Reloj.instancia.hora = 6.8f;

        yield return Despertar();
        ui.PonerNegro(0f);
        Soltar();
    }

    float Suave(float a, float b, float k)
    {
        return Mathf.Lerp(a, b, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k)));
    }

    IEnumerator Despertar()
    {
        Interfaz ui = Interfaz.instancia;
        Jugador j = Jugador.instancia;
        CuerpoReal cuerpo = j.cuerpo.Real();
        Vector3 pies = j.transform.position;
        Vector3 adelante = j.transform.forward;
        adelante.y = 0f;
        adelante.Normalize();
        Vector3 derecha = Vector3.Cross(Vector3.up, adelante).normalized;
        Isla isla = Isla.instancia;

        GameObject manoD = new GameObject("ApoyoDer");
        GameObject manoI = new GameObject("ApoyoIzq");
        j.despertando = true;
        j.brazos.tipoFijo = "suelo";
        if (cuerpo != null)
        {
            cuerpo.poseCine = true;
            cuerpo.adelanteCine = adelante;
        }
        Bigotes gato = Bigotes.instancia;
        Vector3 gatoInicio = pies - adelante * 1.6f + derecha * 1.8f;
        gatoInicio = isla.Suelo(gatoInicio.x, gatoInicio.z);
        Vector3 gatoCara = pies - adelante * 1.15f + derecha * 0.45f;
        gatoCara = isla.Suelo(gatoCara.x, gatoCara.z);
        gato.transform.position = gatoInicio;
        gato.transform.rotation = Quaternion.LookRotation(gatoCara - gatoInicio);

        float[] tiempos = { 0f, 6f, 7.5f, 10.5f, 13f, 15.5f, 18f };
        float[] incl = { 88f, 88f, 82f, 40f, 12f, 4f, 0f };
        float[] cad = { 4f, 4f, 8f, 42f, 75f, 20f, 0f };
        float[] rod = { 12f, 12f, 25f, 30f, 35f, 105f, 0f };
        float[] alto = { 0.13f, 0.13f, 0.14f, 0.16f, 0.18f, 0.52f, 0.98f };
        float[] adelanteCadera = { -0.15f, -0.15f, -0.15f, -0.1f, -0.05f, 0f, 0f };
        float[] pesoManos = { 0f, 0f, 0f, 1f, 1f, 0.6f, 0f };
        float duracion = tiempos[tiempos.Length - 1];
        float t = 0f;
        float mirarYaw = 0f;
        float mirarPitch = 0f;
        bool maullo1 = false;
        bool maullo2 = false;
        bool tos = false;
        bool frase = false;
        bool esfuerzo = false;
        ui.PonerNegro(1f);
        while (t < duracion && !saltar)
        {
            float dt = Time.deltaTime;
            t = t + dt;
            int k = 0;
            while (k < tiempos.Length - 2 && t > tiempos[k + 1])
            {
                k++;
            }
            float f = (t - tiempos[k]) / Mathf.Max(0.01f, tiempos[k + 1] - tiempos[k]);
            float inclinacion = Suave(incl[k], incl[k + 1], f);
            float caderaGrados = Suave(cad[k], cad[k + 1], f);
            float rodillaGrados = Suave(rod[k], rod[k + 1], f);
            float altura = Suave(alto[k], alto[k + 1], f);
            float avance = Suave(adelanteCadera[k], adelanteCadera[k + 1], f);
            float manos = Suave(pesoManos[k], pesoManos[k + 1], f);

            float mareo = Mathf.Clamp01((t - 9f) / 4f) * Mathf.Clamp01((duracion - t) / 3f);
            Vector3 balanceo = derecha * Mathf.Sin(t * 1.3f) * 0.05f * mareo;
            Vector3 cadera = pies + Vector3.up * altura + adelante * avance + balanceo;
            float sueloAqui = isla.Suelo(cadera.x, cadera.z).y;
            cadera.y = sueloAqui + altura;
            if (cuerpo != null)
            {
                cuerpo.inclinacion = inclinacion;
                cuerpo.cadera = caderaGrados;
                cuerpo.rodilla = rodillaGrados;
                cuerpo.caderaPunto = cadera;
            }

            Vector3 apoyoD = cadera + derecha * 0.32f + adelante * Suave(-0.15f, 0.32f, Mathf.Clamp01((t - 9f) / 4f));
            Vector3 apoyoI = cadera - derecha * 0.32f + adelante * Suave(-0.15f, 0.32f, Mathf.Clamp01((t - 9f) / 4f));
            apoyoD = isla.Suelo(apoyoD.x, apoyoD.z) + Vector3.up * 0.01f;
            apoyoI = isla.Suelo(apoyoI.x, apoyoI.z) + Vector3.up * 0.01f;
            manoD.transform.position = apoyoD;
            manoD.transform.rotation = Quaternion.LookRotation(adelante + derecha * 0.35f, Vector3.up);
            manoI.transform.position = apoyoI;
            manoI.transform.rotation = Quaternion.LookRotation(adelante - derecha * 0.35f, Vector3.up);
            j.brazos.fijoDer = manos > 0.02f ? manoD.transform : null;
            j.brazos.fijoIzq = manos > 0.02f ? manoI.transform : null;

            if (t < 6f)
            {
                float k2 = Mathf.Clamp01((t - 2.5f) / 3f);
                gato.transform.position = Vector3.Lerp(gatoInicio, gatoCara, k2);
                gato.SendMessage("AnimarExterno", k2 < 1f && k2 > 0f ? "Walk" : "Idle", SendMessageOptions.DontRequireReceiver);
            }
            if (!maullo1 && t > 3.2f)
            {
                maullo1 = true;
                Sonidos.instancia.Maullar(gato.transform.position);
            }
            if (!maullo2 && t > 5.6f)
            {
                maullo2 = true;
                Sonidos.instancia.Maullar(gato.transform.position);
            }
            if (!frase && t > 6.6f)
            {
                frase = true;
                Sonidos.instancia.Voz("despertar");
                ui.Subtitulo("Nico", "...¿Bigotes? ...Estás vivo...", 3.5f);
            }
            if (!tos && t > 9.5f)
            {
                tos = true;
                Sonidos.instancia.Tos();
            }
            if (!esfuerzo && t > 15.2f)
            {
                esfuerzo = true;
                Sonidos.instancia.Voz("esfuerzo");
            }

            float yawObj = 0f;
            float pitchObj = 0f;
            if (t > 4.5f && t < 9.5f)
            {
                Vector3 alGato = gato.transform.position + Vector3.up * 0.25f - cam.position;
                Vector3 frente = cuerpo != null ? cuerpo.transform.forward : Vector3.up;
                Vector3 arriba = cuerpo != null ? cuerpo.transform.up : -adelante;
                Vector3 der = Vector3.Cross(arriba, frente);
                yawObj = Mathf.Atan2(Vector3.Dot(alGato, der), Vector3.Dot(alGato, frente)) * Mathf.Rad2Deg * 0.85f;
                pitchObj = -Mathf.Atan2(Vector3.Dot(alGato, arriba), Vector3.Dot(alGato, frente)) * Mathf.Rad2Deg * 0.6f;
            }
            if (t > 9.5f && t < 15.5f)
            {
                pitchObj = Suave(30f, 18f, (t - 9.5f) / 6f);
            }
            mirarYaw = Mathf.Lerp(mirarYaw, Mathf.Clamp(yawObj, -70f, 70f), dt * 2f);
            mirarPitch = Mathf.Lerp(mirarPitch, Mathf.Clamp(pitchObj, -40f, 60f), dt * 2f);

            if (cuerpo != null)
            {
                Transform c = cuerpo.transform;
                Vector3 ojo = cuerpo.PosCabeza() + c.up * 0.075f + c.forward * 0.085f;
                Quaternion baseRot = Quaternion.LookRotation(c.forward, c.up);
                Quaternion cabezaRot = Quaternion.Euler(mirarPitch + Mathf.Sin(t * 0.7f) * 1.5f * (1f + mareo * 3f), mirarYaw, Mathf.Sin(t * 0.9f) * 2f * mareo);
                cam.position = ojo;
                cam.rotation = baseRot * cabezaRot;
            }

            if (t < 1.2f)
            {
                ui.PonerNegro(1f - t / 1.2f * 0.75f);
            }
            else if (t < 2.4f)
            {
                ui.PonerNegro(Mathf.PingPong((t - 1.2f) * 1.6f, 0.9f) + 0.1f);
            }
            else if (t < 3.6f)
            {
                ui.PonerNegro(Mathf.Clamp01(0.35f - (t - 2.4f) * 0.3f));
            }
            else if (t > 7.2f && t < 7.6f)
            {
                ui.PonerNegro(0.85f);
            }
            else
            {
                ui.PonerNegro(0f);
            }
            yield return null;
        }

        j.brazos.fijoDer = null;
        j.brazos.fijoIzq = null;
        j.brazos.tipoFijo = "timon";
        j.despertando = false;
        if (cuerpo != null)
        {
            cuerpo.poseCine = false;
        }
        Destroy(manoD);
        Destroy(manoI);
        gato.transform.position = isla.Suelo(pies.x + derecha.x * 1.2f, pies.z + derecha.z * 1.2f);
    }

    public IEnumerator Marea()
    {
        yield return new WaitForSeconds(0.5f);
        Tomar();
        Vector3 p = Jugador.instancia.transform.position;
        Vector3 fuera = new Vector3(p.x, 0, p.z).normalized;
        if (fuera.sqrMagnitude < 0.1f)
        {
            fuera = Vector3.forward;
        }
        Vector3 desde = p + Vector3.up * 10f - fuera * 8f;
        Vector3 hasta = p + Vector3.up * 14f - fuera * 14f;
        Vector3 mira = p + fuera * 70f + Vector3.up * 2f;
        yield return Mover(desde, hasta, mira, mira, 8f);
        Soltar();
    }

    public IEnumerator Final()
    {
        Tomar();
        Vector3 faro = Isla.instancia.posFaro;
        float t = 0;
        float duracion = 12f;
        bool encendido = false;
        while (t < duracion && !saltar)
        {
            t = t + Time.deltaTime;
            float a = t * 0.25f + 2f;
            float subir = t / duracion;
            cam.position = faro + new Vector3(Mathf.Cos(a) * (26f + subir * 20f), 10f + subir * 25f, Mathf.Sin(a) * (26f + subir * 20f));
            cam.rotation = Quaternion.LookRotation(faro + Vector3.up * 9f - cam.position);
            if (!encendido && t > 3f)
            {
                encendido = true;
                Isla.instancia.EncenderFaro();
                Sonidos.instancia.Trueno();
            }
            yield return null;
        }
        if (!encendido)
        {
            Isla.instancia.EncenderFaro();
        }
        saltar = false;
        yield return Mover(cam.position, new Vector3(0, 150f, -300f), faro, new Vector3(0, 0, 0), 9f);
    }
}
