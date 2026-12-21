using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

public enum Estado
{
    Menu,
    Intro,
    Jugando,
    Final
}

public class Juego : MonoBehaviour
{
    public static Juego instancia;

    public Estado estado = Estado.Menu;
    public bool pausado = false;
    public bool ocupado = false;
    public Transform refugio;

    Camera camara;
    float anguloMenu = 0f;

    void Awake()
    {
        instancia = this;
        Application.targetFrameRate = 144;
        Application.runInBackground = true;
        Time.timeScale = 1f;
    }

    void Start()
    {
        gameObject.AddComponent<Sonidos>();

        Light sol = CrearLuz("Sol", new Color(1f, 0.96f, 0.88f));
        Light luna = CrearLuz("Luna", new Color(0.55f, 0.65f, 1f));
        RenderSettings.sun = sol;

        Isla isla = new GameObject("Isla").AddComponent<Isla>();
        isla.Generar();
        Mar mar = new GameObject("Mar").AddComponent<Mar>();
        mar.Crear();

        Reloj reloj = gameObject.AddComponent<Reloj>();
        reloj.sol = sol;
        reloj.luna = luna;
        gameObject.AddComponent<Inventario>();
        gameObject.AddComponent<Necesidades>();

        GameObject j = new GameObject("Jugador");
        j.transform.position = isla.posInicio + Vector3.up * 0.3f;
        Jugador jugador = j.AddComponent<Jugador>();
        jugador.MirarHacia(Vector3.zero);
        camara = jugador.camara;

        Grafica.PrepararCamara(camara);
        Grafica.CrearVolumen();
        reloj.estrellas = CrearEstrellas();

        GameObject gato = new GameObject("Bigotes");
        gato.transform.position = isla.posInicio + j.transform.right * 1.4f + j.transform.forward * 1.2f;
        gato.AddComponent<Bigotes>();

        gameObject.AddComponent<Interfaz>();
        gameObject.AddComponent<Historia>();
        gameObject.AddComponent<Cinematica>();

        for (int i = 0; i < 16; i++)
        {
            Vector2 c = Random.insideUnitCircle * 200f;
            GameObject ave = new GameObject("Ave");
            ave.AddComponent<Ave>().Iniciar(new Vector3(c.x, 0, c.y));
        }

        reloj.alNuevoDia += isla.NuevoDia;
        reloj.hora = 17.7f;
        reloj.Aplicar();
        IrAlMenu();
    }

    Light CrearLuz(string nombre, Color color)
    {
        GameObject g = new GameObject(nombre);
        Light l = g.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = color;
        l.shadows = LightShadows.Soft;
        Grafica.Direccional(l, 1f);
        return l;
    }

    Transform CrearEstrellas()
    {
        GameObject g = new GameObject("Estrellas");
        Random.State antes = Random.state;
        Random.InitState(99);
        for (int i = 0; i < 260; i++)
        {
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.9f + 0.1f;
            float tam = Random.Range(0.25f, 0.7f);
            GameObject e = Formas.PiezaBrillante(PrimitiveType.Quad, g.transform, dir.normalized * 150f, Vector3.one * tam, new Color(1f, 0.97f, 0.9f));
            e.transform.LookAt(g.transform.position);
            e.transform.Rotate(0, 180f, 0);
        }
        Random.state = antes;
        return g.transform;
    }

    void IrAlMenu()
    {
        estado = Estado.Menu;
        Interfaz.instancia.MostrarMenu(true);
        Interfaz.instancia.MostrarHUD(false);
        Sonidos.instancia.Musica(Sonidos.instancia.clipMenu);
        Reloj.instancia.corriendo = false;
    }

    public void NuevaPartida()
    {
        if (estado != Estado.Menu)
        {
            return;
        }
        StartCoroutine(SecuenciaInicio());
    }

    IEnumerator SecuenciaInicio()
    {
        estado = Estado.Intro;
        yield return Interfaz.instancia.Fundido(1f, 1f);
        Interfaz.instancia.MostrarMenu(false);
        Jugador.instancia.ReiniciarCamara();
        yield return Cinematica.instancia.Intro();
        Cinematica.instancia.saltarTodo = false;
        estado = Estado.Jugando;
        Reloj.instancia.hora = 7f;
        Reloj.instancia.corriendo = true;
        Necesidades.instancia.activo = true;
        Necesidades.instancia.hambre = 70f;
        Necesidades.instancia.sed = 55f;
        Bigotes.instancia.sigue = true;
        Interfaz.instancia.MostrarHUD(true);
        Historia.instancia.Empezar();
    }

    bool menuListo = false;
    Vector3 playaMenu;
    Vector3 afueraMenu;

    void Update()
    {
        if (estado == Estado.Menu && camara != null)
        {
            anguloMenu = anguloMenu + Time.deltaTime;
            if (!menuListo)
            {
                Vector3 alSol = -Reloj.instancia.sol.transform.forward;
                alSol.y = 0f;
                float baseAng = Mathf.Atan2(alSol.z, alSol.x) * Mathf.Rad2Deg;
                playaMenu = Isla.instancia.PuntoDePlaya(baseAng, 1.2f);
                afueraMenu = new Vector3(Mathf.Cos(baseAng * Mathf.Deg2Rad), 0, Mathf.Sin(baseAng * Mathf.Deg2Rad));
                menuListo = true;
            }
            float t = anguloMenu;
            Vector3 lado = Vector3.Cross(Vector3.up, afueraMenu);
            float deriva = (Mathf.PerlinNoise(t * 0.01f, 3.1f) - 0.5f) * 18f;
            float adelante = (Mathf.PerlinNoise(5.3f, t * 0.008f) - 0.5f) * 4f;
            Vector3 pos = playaMenu - afueraMenu * (6f + adelante) + lado * deriva;
            float suelo = Isla.instancia.AlturaReal(pos.x, pos.z);
            pos.y = Mathf.Max(playaMenu.y, suelo) + 1.7f + (Mathf.PerlinNoise(1.7f, t * 0.03f) - 0.5f) * 0.5f;
            camara.transform.position = pos;
            float yaw = (Mathf.PerlinNoise(t * 0.03f, 7f) - 0.5f) * 16f;
            float pitch = -1.5f + (Mathf.PerlinNoise(9f, t * 0.05f) - 0.5f) * 3f;
            float giro = (Mathf.PerlinNoise(t * 0.07f, 11f) - 0.5f) * 1.6f;
            camara.transform.rotation = Quaternion.LookRotation(afueraMenu) * Quaternion.Euler(pitch, yaw, giro);
        }

        Interfaz ui = Interfaz.instancia;
        Keyboard k = Keyboard.current;

        if (estado == Estado.Jugando && k != null && !ocupado)
        {
            if (k.escapeKey.wasPressedThisFrame)
            {
                if (ui.fabricando)
                {
                    ui.CerrarFabricar();
                }
                else if (!ui.leyendo && !ui.mirandoCofre)
                {
                    AlternarPausa();
                }
            }
            if (k.tabKey.wasPressedThisFrame && !pausado && !ui.leyendo && !ui.mirandoCofre && !Cinematica.instancia.enCurso)
            {
                ui.AlternarFabricar();
            }
        }

        if (estado == Estado.Jugando && Sonidos.instancia != null)
        {
            if (Historia.instancia.mareaEnCurso || Historia.instancia.mareaBajando)
            {
                Sonidos.instancia.Musica(Sonidos.instancia.clipMarea);
            }
            else if (Reloj.instancia.EsDeNoche())
            {
                Sonidos.instancia.Musica(Sonidos.instancia.clipNoche);
            }
            else
            {
                Sonidos.instancia.Musica(Sonidos.instancia.clipDia);
            }
        }

        bool libre = estado == Estado.Menu || estado == Estado.Final || pausado || ui.fabricando || ui.leyendo || ui.mirandoCofre;
        Cursor.lockState = libre ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = libre;

        bool mover = estado == Estado.Jugando && !pausado && !ocupado && !ui.fabricando && !ui.leyendo && !ui.mirandoCofre && !Cinematica.instancia.enCurso;
        Jugador.instancia.puedeMoverse = mover;
        Necesidades.instancia.activo = estado == Estado.Jugando && !Cinematica.instancia.enCurso && !ocupado;

        if (estado == Estado.Jugando && !ocupado && Necesidades.instancia.vida <= 0)
        {
            StartCoroutine(Morir());
        }
    }

    public void AlternarPausa()
    {
        pausado = !pausado;
        Time.timeScale = pausado ? 0f : 1f;
        Interfaz.instancia.MostrarPausa(pausado);
    }

    public void VolverAlMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Salir()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    Vector3 LugarSeguro()
    {
        if (refugio != null)
        {
            return refugio.position + Vector3.up * 5.8f;
        }
        if (Mar.instancia.nivel > 1f)
        {
            return Isla.instancia.posCampamento + new Vector3(3f, 0.5f, 3f);
        }
        return Isla.instancia.posInicio + Vector3.up * 0.3f;
    }

    IEnumerator Morir()
    {
        ocupado = true;
        Interfaz.instancia.CerrarFabricar();
        yield return Interfaz.instancia.Fundido(1f, 1.5f);
        yield return Interfaz.instancia.TextoCine("Todo se vuelve negro...", 44, 3f);
        Jugador.instancia.Teletransportar(LugarSeguro());
        Bigotes.instancia.transform.position = Jugador.instancia.transform.position + Vector3.right;
        Necesidades n = Necesidades.instancia;
        n.vida = 60f;
        n.hambre = Mathf.Max(n.hambre, 50f);
        n.sed = Mathf.Max(n.sed, 50f);
        n.calor = 80f;
        yield return Interfaz.instancia.Fundido(0f, 1.5f);
        Interfaz.instancia.Aviso("Despiertas con el cuerpo adolorido.");
        ocupado = false;
    }

    public void IntentarDormir()
    {
        if (!Historia.instancia.PuedeDormir())
        {
            Interfaz.instancia.Aviso("No puedes dormir. Algo va a pasar esta noche.");
            return;
        }
        if (!Reloj.instancia.EsDeNoche() && Reloj.instancia.hora < 17f)
        {
            Interfaz.instancia.Aviso("Todavía es de día. Solo puedes dormir al atardecer o de noche.");
            return;
        }
        StartCoroutine(Dormir());
    }

    IEnumerator Dormir()
    {
        ocupado = true;
        yield return Interfaz.instancia.Fundido(1f, 1.2f);
        yield return Interfaz.instancia.TextoCine("Duermes mientras el mar respira...", 40, 2.5f);
        Reloj r = Reloj.instancia;
        if (r.hora >= 12f)
        {
            r.dia++;
        }
        r.hora = 6.2f;
        Necesidades n = Necesidades.instancia;
        n.calor = 100f;
        n.Curar(30f);
        n.hambre = Mathf.Max(0f, n.hambre - 15f);
        n.sed = Mathf.Max(0f, n.sed - 20f);
        yield return Interfaz.instancia.Fundido(0f, 1.5f);
        Interfaz.instancia.Aviso("Amanece el día " + r.dia + ".");
        ocupado = false;
    }

    public void EmpezarFinal()
    {
        StartCoroutine(SecuenciaFinal());
    }

    IEnumerator SecuenciaFinal()
    {
        estado = Estado.Final;
        Necesidades.instancia.activo = false;
        Sonidos.instancia.Musica(Sonidos.instancia.clipFinal);
        StartCoroutine(Historia.instancia.DialogoFinal());
        yield return Cinematica.instancia.Final();
        yield return Interfaz.instancia.Fundido(1f, 1.5f);
        Interfaz.instancia.PonerNegro(0f);
        Interfaz.instancia.MostrarFinal(
            "<b><size=90>ÚLTIMA MAREA</size></b>\n\n" +
            "<size=44>Fin del Acto 1</size>\n\n" +
            "<size=28>Sobreviviste " + Reloj.instancia.dia + " días en la isla.\nLía, el Proyecto Alcyone y los Ahogados te esperan en el Acto 2.</size>\n\n" +
            "<size=24>Un juego de Joel Serrano · Bigotes Group</size>");
    }

    System.Collections.IEnumerator Foto(string nombre)
    {
        yield return null;
        Camera cam = Camera.main;
        foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (c.enabled && c.gameObject.activeInHierarchy && c.targetTexture == null && (cam == null || c.depth > cam.depth))
            {
                cam = c;
            }
        }
        if (cam == null)
        {
            yield break;
        }
        int w = 1920;
        int h = 1080;
        RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
        GameObject gc = GameObject.Find("Canvas");
        Canvas canvas = gc != null ? gc.GetComponent<Canvas>() : null;
        RenderMode modo = RenderMode.ScreenSpaceOverlay;
        if (canvas != null)
        {
            modo = canvas.renderMode;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = Mathf.Max(cam.nearClipPlane * 2f, 0.12f);
        }
        RenderTexture antes = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.Render();
        cam.targetTexture = antes;
        if (canvas != null)
        {
            canvas.renderMode = modo;
        }
        RenderTexture.active = rt;
        Texture2D t = new Texture2D(w, h, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        t.Apply();
        RenderTexture.active = null;
        System.IO.File.WriteAllBytes(Application.dataPath + "/../Logs/" + nombre + ".png", t.EncodeToPNG());
        Destroy(t);
        rt.Release();
        Destroy(rt);
        Debug.Log("FOTO " + nombre + " cam=" + cam.name);
    }

    public void ComandoDebug(string comando)
    {
        string[] p = comando.Split(' ');
        Debug.Log("ComandoDebug: " + comando);
        if (p[0] == "gris")
        {
            foreach (SkinnedMeshRenderer r in FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
            {
                Material[] m = r.sharedMaterials;
                for (int i = 0; i < m.Length; i++)
                {
                    Debug.Log("MALLA " + r.name + " mat=" + (m[i] != null ? m[i].name + " shader=" + m[i].shader.name + " ok=" + m[i].shader.isSupported : "null") + " huesos=" + r.bones.Length + " verts=" + (r.sharedMesh != null ? r.sharedMesh.vertexCount : 0));
                    m[i] = Materiales.Mate(Color.gray);
                }
                r.sharedMaterials = m;
            }
            return;
        }
        if (p[0] == "diag")
        {
            int malos = 0;
            foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    string problema = "";
                    if (m == null) problema = "material null";
                    else if (m.shader == null) problema = "shader null";
                    else if (!m.shader.isSupported) problema = "shader no soportado " + m.shader.name;
                    else if (m.shader.name.Contains("Error") || !m.shader.name.StartsWith("HDRP")) problema = "shader " + m.shader.name;
                    if (problema != "" && malos < 40)
                    {
                        string ruta = r.name;
                        if (r.transform.parent != null) ruta = r.transform.parent.name + "/" + ruta;
                        Debug.Log("DIAG " + ruta + " -> " + problema + (m != null ? " mat=" + m.name : ""));
                        malos++;
                    }
                }
            }
            Debug.Log("DIAG total=" + malos);
            return;
        }
        if (p[0] == "retrato")
        {
            GameObject prefab = Resources.Load<GameObject>("Personaje/Nico/NicoListo");
            Transform c = Camera.main.transform;
            Vector3 lugar = c.position + new Vector3(c.forward.x, 0, c.forward.z).normalized * 1.3f;
            lugar.y = Isla.instancia.Altura(lugar.x, lugar.z);
            GameObject g = Instantiate(prefab, lugar, Quaternion.LookRotation(-new Vector3(c.forward.x, 0, c.forward.z)));
            Bounds b = Modelos.Limites(g);
            g.transform.localScale = g.transform.localScale * (1.74f / b.size.y);
            Animator a = g.GetComponent<Animator>();
            if (a != null)
            {
                a.runtimeAnimatorController = Resources.Load<RuntimeAnimatorController>("Personaje/Jugador");
            }
            Jugador.instancia.enabled = false;
            c.SetParent(null, true);
            c.position = lugar + Vector3.up * 1.6f - g.transform.forward * -0.55f + g.transform.right * 0.15f;
            c.LookAt(lugar + Vector3.up * 1.6f);
            return;
        }
        if (p[0] == "jugar")
        {
            NuevaPartida();
        }
        else if (p[0] == "diagmano")
        {
            Brazos b = Jugador.instancia.brazos;
            CuerpoReal[] cuerpos = FindObjectsByType<CuerpoReal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Debug.Log("MANO cuerpos=" + cuerpos.Length + " estado=" + estado);
            if (cuerpos.Length == 0) return;
            Debug.Log("MANO activo=" + cuerpos[0].gameObject.activeInHierarchy + " padre=" + cuerpos[0].transform.parent.name);
            Animator a = cuerpos[0].GetComponent<Animator>();
            Transform mano = a.GetBoneTransform(HumanBodyBones.RightHand);
            Transform hombro = a.GetBoneTransform(HumanBodyBones.RightUpperArm);
            Transform cam = Camera.main.transform;
            Transform medio = a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
            Transform pulgar = a.GetBoneTransform(HumanBodyBones.RightThumbProximal);
            Debug.Log("MANO ejes up=" + cam.InverseTransformDirection(mano.up) + " right=" + cam.InverseTransformDirection(mano.right) + " fwd=" + cam.InverseTransformDirection(mano.forward));
            if (medio != null) Debug.Log("MANO dedos=" + cam.InverseTransformDirection((medio.position - mano.position).normalized) + " pulgar=" + (pulgar != null ? cam.InverseTransformDirection((pulgar.position - mano.position).normalized).ToString() : "-"));
            Debug.Log("MANO peso=" + b.pesoDer + " mano=" + cam.InverseTransformPoint(mano.position) + " objetivo=" + cam.InverseTransformPoint(b.manoDer.position) + " hombro=" + cam.InverseTransformPoint(hombro.position) + " escala=" + a.transform.lossyScale + " activo=" + a.isActiveAndEnabled);
        }
        else if (p[0] == "ajuste")
        {
            Brazos b = Jugador.instancia.brazos;
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
            if (p[1] == "dedos")
            {
                b.dedos = float.Parse(p[2], ci);
            }
            else if (p[1] == "inclina")
            {
                b.inclinaHacha = float.Parse(p[2], ci);
            }
            else if (p[1] == "agarrehacha")
            {
                b.agarreHacha = float.Parse(p[2], ci);
            }
            else if (p[1] == "giropalma")
            {
                b.giroPalma = float.Parse(p[2], ci);
            }
            else if (p[1] == "cierrepalo")
            {
                b.cierrePalo = float.Parse(p[2], ci);
            }
            else if (p[1] == "cierre")
            {
                b.cierre = float.Parse(p[2], ci);
            }
            else if (p[1] == "palma")
            {
                b.ladoPalma = float.Parse(p[2], ci);
            }
            else if (p[1] == "pa")
            {
                b.palmaAdelante = float.Parse(p[2], ci);
            }
            else if (p[1] == "pl")
            {
                b.palmaLado = float.Parse(p[2], ci);
            }
            else if (p[1] == "agarre")
            {
                b.agarreDer = float.Parse(p[2], ci);
            }
            else if (p[1] == "agarrei")
            {
                b.agarreIzq = float.Parse(p[2], ci);
            }
            else if (p[1] == "hacha")
            {
                b.giroHacha = float.Parse(p[2], ci);

            }
            else if (p[1] == "angulo")
            {
                b.anguloPalma = float.Parse(p[2], ci);
            }
            else if (p[1] == "grosor")
            {
                b.grosorMango = float.Parse(p[2], ci);
            }
            else if (p[1] == "punto")
            {
                b.puntoPalma = float.Parse(p[2], ci);
            }
            else
            {
                Vector3 v = new Vector3(float.Parse(p[2], ci), float.Parse(p[3], ci), float.Parse(p[4], ci));
                if (p[1] == "rd") b.giroDer = v;
                if (p[1] == "ri") b.giroIzq = v;
                if (p[1] == "pd") b.corrDer = v;
                if (p[1] == "pi") b.corrIzq = v;
            }
        }
        else if (p[0] == "pos")
        {
            System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
            float x = float.Parse(p[1], ci);
            float z = float.Parse(p[2], ci);
            Vector3 lugar = Isla.instancia.Suelo(x, z) + Vector3.up * (p.Length > 4 ? float.Parse(p[4], ci) : 0.5f);
            Jugador.instancia.Teletransportar(lugar);
            float yaw = p.Length > 3 ? float.Parse(p[3], ci) : 0f;
            Jugador.instancia.MirarHacia(lugar + Quaternion.Euler(0, yaw, 0) * Vector3.forward * 10f);
        }
        else if (p[0] == "ola")
        {
            GameObject pre = Resources.Load<GameObject>("Cabina/OlaGigante");
            Transform c = Camera.main.transform;
            Vector3 f = new Vector3(c.forward.x, 0, c.forward.z).normalized;
            GameObject o = Instantiate(pre, c.position + f * 70f + Vector3.down * 6f, Quaternion.LookRotation(-f));
            Destroy(o, 15f);
        }
        else if (p[0] == "tormenta")
        {
            float desde = p.Length > 1 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 0f;
            StartCoroutine(Cinematica.instancia.ProbarTormenta(desde));
        }
        else if (p[0] == "rapido")
        {
            Cinematica.instancia.saltarTodo = true;
            NuevaPartida();
        }
        else if (p[0] == "diagdedos")
        {
            CuerpoReal.diagDedos = true;
        }
        else if (p[0] == "foto")
        {
            StartCoroutine(Foto(p.Length > 1 ? p[1] : "foto"));
        }
        else if (p[0] == "diagcuerpo")
        {
            CuerpoReal cr = Jugador.instancia.cuerpo.Real();
            Transform cm = Jugador.instancia.camara.transform;
            Debug.Log("CUERPO local=" + (cr != null ? cr.transform.localPosition.ToString("F2") + " pose=" + cr.poseCine + " pos=" + cr.transform.position.ToString("F2") : "null") + " jugador=" + Jugador.instancia.transform.position.ToString("F2") + " cam=" + cm.position.ToString("F2") + " padreCam=" + (cm.parent != null ? cm.parent.name : "ninguno") + " cine=" + Cinematica.instancia.enCurso + " despertando=" + Jugador.instancia.despertando);
        }
        else if (p[0] == "matinfo")
        {
            GameObject obj = GameObject.Find(p[1]);
            if (obj == null)
            {
                Debug.Log("MATINFO no existe " + p[1]);
                return;
            }
            foreach (Renderer rr in obj.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material mm in rr.sharedMaterials)
                {
                    string tex = mm != null && mm.HasProperty("_BaseColorMap") && mm.GetTexture("_BaseColorMap") != null ? mm.GetTexture("_BaseColorMap").name : "sin textura";
                    Debug.Log("MATINFO " + rr.name + " activo=" + rr.enabled + " mat=" + (mm != null ? mm.name + " shader=" + mm.shader.name : "null") + " tex=" + tex + " escala=" + rr.transform.lossyScale);
                }
            }
        }
        else if (p[0] == "despertar")
        {
            StartCoroutine(Cinematica.instancia.ProbarDespertar());
        }
        else if (p[0] == "saltar")
        {
            Cinematica.instancia.saltar = true;
        }
        else if (p[0] == "hora")
        {
            Reloj.instancia.hora = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
        }
        else if (p[0] == "dia")
        {
            Reloj.instancia.dia = int.Parse(p[1]);
        }
        else if (p[0] == "tp")
        {
            float x = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
            float z = float.Parse(p[2], System.Globalization.CultureInfo.InvariantCulture);
            Jugador.instancia.Teletransportar(Isla.instancia.Suelo(x, z) + Vector3.up * 0.5f);
        }
        else if (p[0] == "ir")
        {
            Isla i = Isla.instancia;
            Vector3 destino = i.posInicio;
            if (p[1] == "barco") destino = i.posBarco;
            if (p[1] == "caja") destino = i.posCaja;
            if (p[1] == "campamento") destino = i.posCampamento;
            if (p[1] == "manantial") destino = i.posManantial;
            if (p[1] == "faro") destino = i.posFaro;
            if (p[1] == "selva") destino = Zonas.instancia.posSelva;
            if (p[1] == "ruinas") destino = Zonas.instancia.posRuinas;
            if (p[1] == "manglar") destino = Zonas.instancia.posManglar;
            if (p[1] == "cueva")
            {
                GameObject cv = GameObject.Find("Cueva");
                if (cv != null) destino = cv.transform.position;
            }
            if (p[1] == "rio")
            {
                float mejor = 99999f;
                for (float x = -300f; x <= 300f; x += 6f)
                {
                    for (float z = -300f; z <= 300f; z += 6f)
                    {
                        if (i.DistanciaRioMundo(x, z) < 2f && i.AlturaReal(x, z) > 2f)
                        {
                            float dc = x * x + z * z;
                            if (dc < mejor)
                            {
                                mejor = dc;
                                destino = new Vector3(x, 0, z);
                            }
                        }
                    }
                }
                destino = i.Suelo(destino.x, destino.z);
            }
            Vector3 fuera = new Vector3(destino.x, 0, destino.z).normalized;
            Vector3 lugar = destino - fuera * 9f;
            Jugador.instancia.Teletransportar(i.Suelo(lugar.x, lugar.z) + Vector3.up * 0.5f);
            Jugador.instancia.MirarHacia(destino);
            Jugador.instancia.PonerPitch(5f);
        }
        else if (p[0] == "girar")
        {
            float y = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
            Vector3 dir = Quaternion.Euler(0, y, 0) * Vector3.forward;
            Jugador.instancia.MirarHacia(Jugador.instancia.transform.position + dir * 10f);
        }
        else if (p[0] == "dar")
        {
            Inventario.instancia.Agregar(p[1], int.Parse(p[2]));
        }
        else if (p[0] == "fabricar")
        {
            foreach (Receta r in Inventario.instancia.recetas)
            {
                if (r.id == p[1])
                {
                    Inventario.instancia.Fabricar(r);
                }
            }
        }
        else if (p[0] == "abrir")
        {
            Interfaz.instancia.AbrirFabricar();
        }
        else if (p[0] == "cerrar")
        {
            Interfaz.instancia.CerrarFabricar();
            Interfaz.instancia.CerrarDiario();
        }
        else if (p[0] == "diario")
        {
            Historia.instancia.LeerDiario(int.Parse(p[1]));
        }
        else if (p[0] == "final")
        {
            EmpezarFinal();
        }
        else if (p[0] == "estado")
        {
            Debug.Log("Estado " + estado + " paso " + Historia.instancia.paso + " dia " + Reloj.instancia.dia + " hora " + Reloj.instancia.hora + " nivel " + Mar.instancia.nivel + " pos " + Jugador.instancia.transform.position + " vida " + Necesidades.instancia.vida + " gato " + Bigotes.instancia.transform.position);
        }
        else if (p[0] == "ojo")
        {
            GameObject viejo = GameObject.Find("CamaraDebug");
            if (viejo != null)
            {
                Destroy(viejo);
            }
            if (p.Length >= 4)
            {
                System.Globalization.CultureInfo ci = System.Globalization.CultureInfo.InvariantCulture;
                GameObject g = new GameObject("CamaraDebug");
                Camera c = g.AddComponent<Camera>();
                c.depth = 50;
                c.nearClipPlane = 0.02f;
                c.fieldOfView = 55f;
                CamaraDebug d = g.AddComponent<CamaraDebug>();
                d.desfase = new Vector3(float.Parse(p[1], ci), float.Parse(p[2], ci), float.Parse(p[3], ci));
                if (p.Length >= 7)
                {
                    d.mirar = new Vector3(float.Parse(p[4], ci), float.Parse(p[5], ci), float.Parse(p[6], ci));
                }
            }
        }
        else if (p[0] == "lento")
        {
            Time.timeScale = float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture);
        }
        else if (p[0] == "camara")
        {
            Jugador.instancia.PonerPitch(float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
        }
    }
}
