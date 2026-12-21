using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class Interfaz : MonoBehaviour
{
    public static Interfaz instancia;

    public bool fabricando = false;
    public bool leyendo = false;
    public bool mirandoCofre = false;
    int cuadroAbierto = -1;
    Sprite redondo;
    GameObject panelCofre;
    RectTransform listaCofre;
    Text tituloCofre;
    Interactuable cofreActual;
    RectTransform listaMochila;
    Text textoPie;
    Text textoSenal;

    Font fuente;
    Canvas canvas;
    GameObject hud;
    GameObject menu;
    GameObject panelControles;
    GameObject pausa;
    GameObject panelFabricar;
    GameObject panelDiario;
    GameObject panelFinal;
    GameObject cajaSubtitulo;
    Image rellenoVida;
    Image rellenoHambre;
    Image rellenoSed;
    Image rellenoCalor;
    Text textoReloj;
    Font fuenteHUD;
    Image tarjetaReloj;
    Image tarjetaObjetivo;
    Sprite circulo;

    class BarraHUD
    {
        public Image relleno;
        public Image fantasma;
        public Image fondoIcono;
        public Image icono;
        public Text valor;
        public Color color;
        public float mostrado = 100f;
        public float rastro = 100f;
    }

    BarraHUD[] barras = new BarraHUD[4];
    Text textoObjetivo;
    Text textoPrompt;
    Text textoSubtitulo;
    Text textoCine;
    Text textoDiarioTitulo;
    Text textoDiarioCuerpo;
    Text textoInventario;
    Text textoFinal;
    Image negro;
    RectTransform barraArriba;
    RectTransform barraAbajo;
    RectTransform listaRecetas;
    List<Text> avisos = new List<Text>();
    List<float> tiemposAvisos = new List<float>();
    float tiempoSubtitulo = 0;
    float alturaBarras = 0;
    float alturaBarrasObjetivo = 0;

    void Awake()
    {
        instancia = this;
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Construir();
    }

    RectTransform Rect(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 pos, Vector2 tam)
    {
        GameObject g = new GameObject(nombre, typeof(RectTransform));
        g.transform.SetParent(padre, false);
        RectTransform r = g.GetComponent<RectTransform>();
        r.anchorMin = anclaMin;
        r.anchorMax = anclaMax;
        if (anclaMin == anclaMax)
        {
            r.pivot = anclaMin;
        }
        else
        {
            r.pivot = new Vector2(0.5f, 0.5f);
        }
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
        return r;
    }

    Sprite Redondo()
    {
        if (redondo != null)
        {
            return redondo;
        }
        int tam = 64;
        int radio = 18;
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float dx = Mathf.Max(0, Mathf.Max(radio - x, x - (tam - 1 - radio)));
                float dy = Mathf.Max(0, Mathf.Max(radio - y, y - (tam - 1 - radio)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(radio - d + 0.5f);
                t.SetPixel(x, y, new Color(1, 1, 1, a));
            }
        }
        t.Apply();
        redondo = Sprite.Create(t, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radio + 2, radio + 2, radio + 2, radio + 2));
        return redondo;
    }

    Image PanelRedondo(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 pos, Vector2 tam, Color color)
    {
        Image i = Panel(nombre, padre, anclaMin, anclaMax, pos, tam, color);
        i.sprite = Redondo();
        i.type = Image.Type.Sliced;
        return i;
    }

    Image Icono(Transform padre, string id, Vector2 pos, float tam)
    {
        Texture2D t = Resources.Load<Texture2D>("Iconos/" + id);
        RectTransform r = Rect("Icono", padre, new Vector2(0, 1), new Vector2(0, 1), pos, new Vector2(tam, tam));
        r.pivot = new Vector2(0.5f, 0.5f);
        Image i = r.gameObject.AddComponent<Image>();
        i.raycastTarget = false;
        if (t != null)
        {
            i.sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f));
            i.preserveAspect = true;
        }
        else
        {
            i.color = new Color(1, 1, 1, 0.1f);
        }
        return i;
    }

    Image Panel(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 pos, Vector2 tam, Color color)
    {
        RectTransform r = Rect(nombre, padre, anclaMin, anclaMax, pos, tam);
        Image i = r.gameObject.AddComponent<Image>();
        i.color = color;
        return i;
    }

    Text Texto(string nombre, Transform padre, Vector2 anclaMin, Vector2 anclaMax, Vector2 pos, Vector2 tam, string texto, int tamaño, TextAnchor alineado, Color color)
    {
        RectTransform r = Rect(nombre, padre, anclaMin, anclaMax, pos, tam);
        Text t = r.gameObject.AddComponent<Text>();
        t.font = fuente;
        t.fontSize = tamaño;
        t.alignment = alineado;
        t.color = color;
        t.text = texto;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = true;
        Shadow s = r.gameObject.AddComponent<Shadow>();
        s.effectColor = new Color(0, 0, 0, 0.75f);
        s.effectDistance = new Vector2(2, -2);
        return t;
    }

    Button Boton(string nombre, Transform padre, Vector2 ancla, Vector2 pos, Vector2 tam, string texto, int tamaño, UnityEngine.Events.UnityAction accion)
    {
        Image img = Panel(nombre, padre, ancla, ancla, pos, tam, new Color(0.06f, 0.16f, 0.2f, 0.85f));
        img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        img.rectTransform.anchoredPosition = pos;
        Button b = img.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.8f, 0.5f);
        cb.pressedColor = new Color(0.7f, 0.7f, 0.7f);
        cb.selectedColor = Color.white;
        b.colors = cb;
        b.targetGraphic = img;
        b.onClick.AddListener(accion);
        b.onClick.AddListener(SonarClic);
        Texto("Texto", img.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-20, 0), texto, tamaño, TextAnchor.MiddleCenter, Color.white);
        return b;
    }

    void SonarClic()
    {
        Sonidos.instancia.Clic();
    }

    void Construir()
    {
        GameObject cg = new GameObject("Canvas");
        canvas = cg.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler cs = cg.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920, 1080);
        cs.matchWidthOrHeight = 0.5f;
        cg.AddComponent<GraphicRaycaster>();

        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        Transform raiz = cg.transform;
        Vector2 centro = new Vector2(0.5f, 0.5f);

        hud = Rect("HUD", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
        fuenteHUD = Resources.Load<Font>("Fuentes/BarlowSemiCondensed-SemiBold");
        if (fuenteHUD == null)
        {
            fuenteHUD = fuente;
        }
        ConstruirEstado();
        Panel("Mira", hud.transform, centro, centro, Vector2.zero, new Vector2(6, 6), new Color(1, 1, 1, 0.7f)).rectTransform.pivot = centro;
        tarjetaReloj = PanelRedondo("TarjetaReloj", hud.transform, Vector2.one, Vector2.one, new Vector2(-28, -28), new Vector2(250, 62), new Color(0.03f, 0.06f, 0.07f, 0.62f));
        textoReloj = Texto("Reloj", tarjetaReloj.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-36, -14), "", 30, TextAnchor.MiddleCenter, Color.white);
        textoReloj.font = fuenteHUD;
        tarjetaObjetivo = PanelRedondo("TarjetaObjetivo", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(28, -28), new Vector2(640, 108), new Color(0.03f, 0.06f, 0.07f, 0.62f));
        Image acento = Panel("Acento", tarjetaObjetivo.transform, new Vector2(0, 0), new Vector2(0, 1), new Vector2(14, 0), new Vector2(4, -36), new Color(1f, 0.78f, 0.38f, 0.95f));
        acento.rectTransform.pivot = new Vector2(0, 0.5f);
        acento.rectTransform.anchoredPosition = new Vector2(16, 0);
        Image iconoObj = Icono(tarjetaObjetivo.transform, "hud_objetivo", new Vector2(46, -30), 22);
        iconoObj.color = new Color(1f, 0.8f, 0.45f);
        Text cabecera = Texto("Cabecera", tarjetaObjetivo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(66, -16), new Vector2(400, 28), "OBJETIVO", 18, TextAnchor.UpperLeft, new Color(1f, 0.8f, 0.45f));
        cabecera.font = fuenteHUD;
        textoObjetivo = Texto("Objetivo", tarjetaObjetivo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -48), new Vector2(586, 120), "", 22, TextAnchor.UpperLeft, new Color(0.95f, 0.95f, 0.92f));
        textoObjetivo.font = fuenteHUD;
        textoSenal = Texto("Senal", hud.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -30), new Vector2(700, 40), "", 26, TextAnchor.UpperCenter, new Color(0.5f, 1f, 0.75f));
        textoPrompt = Texto("Prompt", hud.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 200), new Vector2(1000, 50), "", 28, TextAnchor.MiddleCenter, new Color(1f, 0.95f, 0.8f));

        barraArriba = Panel("BarraArriba", raiz, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, new Vector2(0, 0), Color.black).rectTransform;
        barraArriba.pivot = new Vector2(0.5f, 1f);
        barraAbajo = Panel("BarraAbajo", raiz, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 0), Color.black).rectTransform;
        barraAbajo.pivot = new Vector2(0.5f, 0f);

        cajaSubtitulo = Panel("Subtitulo", raiz, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 300), new Vector2(1300, 100), new Color(0, 0, 0, 0.6f)).gameObject;
        textoSubtitulo = Texto("Texto", cajaSubtitulo.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-40, -10), "", 28, TextAnchor.MiddleCenter, Color.white);
        cajaSubtitulo.SetActive(false);

        ConstruirFabricar(raiz);
        ConstruirCofre(raiz);
        ConstruirDiario(raiz);
        ConstruirMenu(raiz);
        ConstruirPausa(raiz);
        ConstruirControles(raiz);
        ConstruirFinal(raiz);

        negro = Panel("Negro", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
        negro.raycastTarget = false;
        textoCine = Texto("TextoCine", raiz, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-200, 0), "", 46, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0));

        hud.SetActive(false);
    }

    Sprite Circulo()
    {
        if (circulo != null)
        {
            return circulo;
        }
        int tam = 64;
        Texture2D t = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(tam / 2f, tam / 2f));
                t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(tam / 2f - d)));
            }
        }
        t.Apply();
        circulo = Sprite.Create(t, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
        return circulo;
    }

    void ConstruirEstado()
    {
        Image tarjeta = PanelRedondo("Estado", hud.transform, Vector2.zero, Vector2.zero, new Vector2(28, 28), new Vector2(420, 214), new Color(0.03f, 0.06f, 0.07f, 0.62f));
        string[] nombres = { "Vida", "Hambre", "Sed", "Calor" };
        string[] iconos = { "hud_vida", "hud_hambre", "hud_sed", "hud_calor" };
        Color[] colores = { new Color(0.93f, 0.3f, 0.3f), new Color(0.98f, 0.62f, 0.25f), new Color(0.32f, 0.68f, 1f), new Color(1f, 0.84f, 0.35f) };
        for (int i = 0; i < 4; i++)
        {
            BarraHUD b = new BarraHUD();
            b.color = colores[i];
            float y = -18f - i * 47f;
            RectTransform fila = Rect(nombres[i], tarjeta.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, y), new Vector2(388, 40));
            b.fondoIcono = Panel("FondoIcono", fila, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(40, 40), new Color(colores[i].r, colores[i].g, colores[i].b, 0.18f));
            b.fondoIcono.sprite = Circulo();
            b.icono = Icono(b.fondoIcono.transform, iconos[i], new Vector2(20, -20), 22);
            b.icono.color = colores[i];
            Text etiqueta = Texto("Etiqueta", fila, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, 0), new Vector2(200, 22), nombres[i].ToUpper(), 16, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.75f));
            etiqueta.font = fuenteHUD;
            b.valor = Texto("Valor", fila, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(80, 22), "100", 17, TextAnchor.UpperRight, Color.white);
            b.valor.font = fuenteHUD;
            Image pista = PanelRedondo("Pista", fila, new Vector2(0, 0), new Vector2(0, 0), new Vector2(54, 4), new Vector2(334, 11), new Color(0f, 0f, 0f, 0.45f));
            pista.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            b.fantasma = Panel("Rastro", pista.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.35f));
            b.relleno = Panel("Relleno", pista.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, colores[i]);
            Image brillo = Panel("Brillo", b.relleno.transform, new Vector2(0, 0.5f), new Vector2(1, 1), Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.22f));
            brillo.raycastTarget = false;
            barras[i] = b;
        }
    }

    void ActualizarBarra(BarraHUD b, float valor, float dt)
    {
        valor = Mathf.Clamp(valor, 0f, 100f);
        b.mostrado = Mathf.Lerp(b.mostrado, valor, dt * 8f);
        if (valor > b.rastro)
        {
            b.rastro = valor;
        }
        else
        {
            b.rastro = Mathf.MoveTowards(b.rastro, valor, dt * 12f);
        }
        b.relleno.rectTransform.anchorMax = new Vector2(b.mostrado / 100f, 1f);
        b.relleno.rectTransform.sizeDelta = Vector2.zero;
        b.fantasma.rectTransform.anchorMax = new Vector2(b.rastro / 100f, 1f);
        b.fantasma.rectTransform.sizeDelta = Vector2.zero;
        b.valor.text = Mathf.RoundToInt(valor).ToString();
        float alerta = valor < 25f ? (Mathf.Sin(Time.unscaledTime * 6f) * 0.5f + 0.5f) : 0f;
        b.fondoIcono.color = new Color(b.color.r, b.color.g, b.color.b, 0.18f + 0.4f * alerta);
        b.relleno.color = Color.Lerp(b.color, Color.white, alerta * 0.35f);
        b.valor.color = valor < 25f ? Color.Lerp(Color.white, b.color, 0.6f) : Color.white;
    }

    Image Barra(string nombre, int fila, Color color)
    {
        Vector2 a = Vector2.zero;
        Image fondo = Panel(nombre, hud.transform, a, a, new Vector2(40, 40 + fila * 42), new Vector2(280, 24), new Color(0, 0, 0, 0.5f));
        Texto(nombre + "T", hud.transform, a, a, new Vector2(330, 36 + fila * 42), new Vector2(200, 32), nombre, 22, TextAnchor.MiddleLeft, Color.white);
        Image relleno = Panel("Relleno", fondo.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-4, -4), color);
        return relleno;
    }

    void PonerBarra(Image relleno, float valor)
    {
        RectTransform r = relleno.rectTransform;
        r.anchorMax = new Vector2(Mathf.Clamp01(valor / 100f), 1f);
        r.anchoredPosition = Vector2.zero;
    }

    void ConstruirFabricar(Transform raiz)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        panelFabricar = Panel("Fabricar", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0.02f, 0.03f, 0.62f)).gameObject;
        Image fondo = PanelRedondo("Fondo", panelFabricar.transform, c, c, Vector2.zero, new Vector2(1560, 860), new Color(0.05f, 0.1f, 0.12f, 0.96f));
        fondo.rectTransform.pivot = c;
        Image borde = PanelRedondo("Borde", fondo.transform, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-6, -6), new Color(0.3f, 0.55f, 0.55f, 0.12f));
        borde.raycastTarget = false;
        Texto("Sobre", fondo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -30), new Vector2(600, 30), "CAMPAMENTO", 20, TextAnchor.UpperLeft, new Color(0.45f, 0.8f, 0.8f));
        Texto("Titulo", fondo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -58), new Vector2(900, 60), "<b>Fabricar</b>", 46, TextAnchor.UpperLeft, new Color(1f, 0.93f, 0.8f));
        Texto("Cerrar", fondo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -45), new Vector2(400, 30), "Tab  ·  Cerrar", 20, TextAnchor.UpperRight, new Color(1f, 1f, 1f, 0.5f));
        Image linea = Panel("Linea", fondo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -125), new Vector2(1460, 2), new Color(1f, 1f, 1f, 0.08f));
        linea.raycastTarget = false;
        listaRecetas = Rect("Recetas", fondo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(50, -150), new Vector2(1060, 680));
        Image lado = PanelRedondo("Mochila", fondo.transform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-50, -150), new Vector2(380, 670), new Color(0f, 0f, 0f, 0.25f));
        lado.rectTransform.pivot = new Vector2(1, 1);
        Texto("MochilaTitulo", lado.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(25, -20), new Vector2(330, 40), "<b>Mochila</b>", 28, TextAnchor.UpperLeft, new Color(1f, 0.93f, 0.8f));
        listaMochila = Rect("Lista", lado.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(20, -75), new Vector2(340, 580));
        textoInventario = Texto("Inventario", lado.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(25, 20), new Vector2(330, 120), "", 20, TextAnchor.LowerLeft, new Color(1f, 1f, 1f, 0.7f));
        panelFabricar.SetActive(false);
    }

    void ConstruirCofre(Transform raiz)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        panelCofre = Panel("Cofre", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0.02f, 0.03f, 0.35f)).gameObject;
        Image fondo = PanelRedondo("Fondo", panelCofre.transform, c, c, new Vector2(0, -40), new Vector2(820, 470), new Color(0.09f, 0.07f, 0.05f, 0.96f));
        fondo.rectTransform.pivot = c;
        Texto("Sobre", fondo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -28), new Vector2(600, 30), "CONTENIDO", 20, TextAnchor.UpperLeft, new Color(0.95f, 0.75f, 0.45f));
        tituloCofre = Texto("Titulo", fondo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -56), new Vector2(740, 60), "", 36, TextAnchor.UpperLeft, new Color(1f, 0.93f, 0.8f));
        listaCofre = Rect("Lista", fondo.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -130), new Vector2(740, 200));
        Boton("Tomar", fondo.transform, new Vector2(0.5f, 0), new Vector2(-160, 60), new Vector2(300, 64), "Tomar todo   [E]", 26, () => TomarCofre());
        Boton("CerrarCofre", fondo.transform, new Vector2(0.5f, 0), new Vector2(170, 60), new Vector2(260, 64), "Cerrar   [Esc]", 26, () => CerrarCofre());
        panelCofre.SetActive(false);
    }

    void ConstruirDiario(Transform raiz)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        panelDiario = Panel("Diario", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f)).gameObject;
        RectTransform hoja = Rect("Hoja", panelDiario.transform, c, c, Vector2.zero, new Vector2(1150, 822));
        hoja.pivot = c;
        RawImage papel = hoja.gameObject.AddComponent<RawImage>();
        Texture2D t = Resources.Load<Texture2D>("Interfaz/papel_diario");
        if (t != null)
        {
            papel.texture = t;
        }
        else
        {
            papel.color = new Color(0.93f, 0.88f, 0.74f, 0.98f);
        }
        hoja.localRotation = Quaternion.Euler(0, 0, -1.2f);
        Color tinta = new Color(0.12f, 0.14f, 0.3f);
        Font letra = Resources.Load<Font>("Fuentes/Kalam-Regular");
        textoDiarioTitulo = Texto("Titulo", hoja, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(30, -55), new Vector2(950, 70), "", 44, TextAnchor.UpperLeft, tinta);
        textoDiarioCuerpo = Texto("Cuerpo", hoja, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(30, -128), new Vector2(950, 620), "", 31, TextAnchor.UpperLeft, tinta);
        if (letra != null)
        {
            textoDiarioTitulo.font = letra;
            textoDiarioCuerpo.font = letra;
            textoDiarioCuerpo.lineSpacing = 0.95f;
        }
        Texto("Pie", panelDiario.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(880, 40), "[E] o [Esc] para cerrar", 22, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
        foreach (Shadow s in hoja.GetComponentsInChildren<Shadow>())
        {
            s.enabled = false;
        }
        panelDiario.SetActive(false);
    }

    void ConstruirMenu(Transform raiz)
    {
        menu = Rect("Menu", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;

        Texture2D degradado = new Texture2D(256, 1);
        for (int x = 0; x < 256; x++)
        {
            float a = Mathf.Pow(1f - x / 255f, 1.6f) * 0.88f;
            degradado.SetPixel(x, 0, new Color(0.01f, 0.03f, 0.05f, a));
        }
        degradado.Apply();
        degradado.wrapMode = TextureWrapMode.Clamp;
        RectTransform fondo = Rect("Degradado", menu.transform, Vector2.zero, new Vector2(0.62f, 1f), Vector2.zero, Vector2.zero);
        RawImage ri = fondo.gameObject.AddComponent<RawImage>();
        ri.texture = degradado;
        ri.raycastTarget = false;

        Vector2 izq = new Vector2(0f, 0.5f);
        Texto("Ultima", menu.transform, izq, izq, new Vector2(470, 250), new Vector2(800, 70), "Ú L T I M A", 46, TextAnchor.MiddleLeft, new Color(0.75f, 0.88f, 0.9f));
        Texto("Marea", menu.transform, izq, izq, new Vector2(470, 160), new Vector2(900, 150), "<b>MAREA</b>", 150, TextAnchor.MiddleLeft, new Color(1f, 0.96f, 0.88f));
        Image linea = Panel("Linea", menu.transform, izq, izq, new Vector2(640, 70), new Vector2(340, 3), new Color(0.3f, 0.8f, 0.85f, 0.9f));
        linea.raycastTarget = false;
        Texto("Sub", menu.transform, izq, izq, new Vector2(470, 30), new Vector2(800, 50), "<i>\u201cLo que toca el agua, se olvida.\u201d</i>", 28, TextAnchor.MiddleLeft, new Color(0.85f, 0.9f, 0.92f, 0.85f));

        BotonMenu("Jugar", new Vector2(470, -80), "Nueva partida", () => Juego.instancia.NuevaPartida());
        BotonMenu("Controles", new Vector2(470, -150), "Controles", () => panelControles.SetActive(true));
        BotonMenu("Salir", new Vector2(470, -220), "Salir", () => Juego.instancia.Salir());

        Texto("Creditos", menu.transform, Vector2.zero, Vector2.zero, new Vector2(470, 50), new Vector2(800, 40), "Un juego de Joel Serrano  ·  Bigotes Group  ·  2026", 20, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.55f));
        Texto("Version", menu.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-180, 50), new Vector2(320, 40), "v0.2  ·  Acto I", 20, TextAnchor.MiddleRight, new Color(1, 1, 1, 0.45f));
    }

    void BotonMenu(string nombre, Vector2 pos, string texto, UnityEngine.Events.UnityAction accion)
    {
        Vector2 izq = new Vector2(0f, 0.5f);
        Text t = Texto(nombre, menu.transform, izq, izq, pos, new Vector2(800, 60), texto, 36, TextAnchor.MiddleLeft, Color.white);
        t.raycastTarget = true;
        Button b = t.gameObject.AddComponent<Button>();
        ColorBlock cb = b.colors;
        cb.normalColor = new Color(0.85f, 0.88f, 0.88f);
        cb.highlightedColor = new Color(1f, 0.78f, 0.45f);
        cb.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        cb.selectedColor = new Color(0.85f, 0.88f, 0.88f);
        cb.fadeDuration = 0.15f;
        b.colors = cb;
        b.targetGraphic = t;
        b.onClick.AddListener(accion);
        b.onClick.AddListener(SonarClic);
    }

    void ConstruirPausa(Transform raiz)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        pausa = Panel("Pausa", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.6f)).gameObject;
        Texto("Titulo", pausa.transform, c, c, new Vector2(0, 220), new Vector2(800, 100), "<b>PAUSA</b>", 80, TextAnchor.MiddleCenter, Color.white);
        Boton("Seguir", pausa.transform, c, new Vector2(0, 60), new Vector2(420, 70), "Continuar", 32, () => Juego.instancia.AlternarPausa());
        Boton("Controles", pausa.transform, c, new Vector2(0, -30), new Vector2(420, 70), "Controles", 32, () => panelControles.SetActive(true));
        Boton("Menu", pausa.transform, c, new Vector2(0, -120), new Vector2(420, 70), "Menú principal", 32, () => Juego.instancia.VolverAlMenu());
        Boton("Salir", pausa.transform, c, new Vector2(0, -210), new Vector2(420, 70), "Salir del juego", 32, () => Juego.instancia.Salir());
        pausa.SetActive(false);
    }

    void ConstruirControles(Transform raiz)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        panelControles = Panel("Controles", raiz, c, c, Vector2.zero, new Vector2(900, 640), new Color(0.04f, 0.09f, 0.11f, 0.97f)).gameObject;
        panelControles.GetComponent<RectTransform>().pivot = c;
        string texto =
            "<b>CONTROLES</b>\n\n" +
            "WASD  —  Caminar\n" +
            "Mouse  —  Mirar\n" +
            "Shift  —  Correr\n" +
            "Espacio  —  Saltar / Nadar hacia arriba\n" +
            "E  —  Recoger, comer, leer, usar\n" +
            "Clic izquierdo  —  Talar con el hacha\n" +
            "Tab  —  Fabricar\n" +
            "F  —  Encender / apagar antorcha\n" +
            "Q  —  Pedirle a Bigotes que te guíe\n" +
            "R  —  Radio: rastrear la señal del canal 7\n" +
            "Esc  —  Pausa";
        Texto("Texto", panelControles.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 480), texto, 30, TextAnchor.UpperCenter, Color.white);
        Boton("Volver", panelControles.transform, new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(300, 64), "Volver", 30, () => panelControles.SetActive(false));
        panelControles.SetActive(false);
    }

    void ConstruirFinal(Transform raiz)
    {
        Vector2 c = new Vector2(0.5f, 0.5f);
        panelFinal = Panel("Final", raiz, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0.01f, 0.03f, 0.05f, 0.92f)).gameObject;
        textoFinal = Texto("Texto", panelFinal.transform, c, c, new Vector2(0, 120), new Vector2(1500, 500), "", 40, TextAnchor.MiddleCenter, Color.white);
        Boton("Menu", panelFinal.transform, c, new Vector2(0, -260), new Vector2(420, 70), "Volver al menú", 32, () => Juego.instancia.VolverAlMenu());
        panelFinal.SetActive(false);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (hud.activeSelf && Necesidades.instancia != null)
        {
            Necesidades n = Necesidades.instancia;
            ActualizarBarra(barras[0], n.vida, dt);
            ActualizarBarra(barras[1], n.hambre, dt);
            ActualizarBarra(barras[2], n.sed, dt);
            ActualizarBarra(barras[3], n.calor, dt);
            textoReloj.text = Reloj.instancia.Texto();
            tarjetaReloj.rectTransform.sizeDelta = new Vector2(250, 62);
            if (Mar.instancia.mareaFuerte)
            {
                textoReloj.text = textoReloj.text + "\n<size=20><color=#7fd4ff>GRAN MAREA</color></size>";
                tarjetaReloj.rectTransform.sizeDelta = new Vector2(250, 92);
            }
        }

        for (int i = avisos.Count - 1; i >= 0; i--)
        {
            tiemposAvisos[i] = tiemposAvisos[i] + dt;
            float t = tiemposAvisos[i];
            Color c = avisos[i].color;
            c.a = Mathf.Clamp01(5f - t);
            avisos[i].color = c;
            if (t > 5f)
            {
                Destroy(avisos[i].gameObject);
                avisos.RemoveAt(i);
                tiemposAvisos.RemoveAt(i);
            }
        }
        for (int i = 0; i < avisos.Count; i++)
        {
            float x = Mathf.Lerp(-80f, 40f, Mathf.Clamp01(tiemposAvisos[i] * 6f));
            Vector2 actual = avisos[i].rectTransform.anchoredPosition;
            float y = Mathf.Lerp(actual.y, 250 + (avisos.Count - 1 - i) * 36, Time.unscaledDeltaTime * 12f);
            avisos[i].rectTransform.anchoredPosition = new Vector2(x, y);
        }

        if (tiempoSubtitulo > 0)
        {
            tiempoSubtitulo = tiempoSubtitulo - dt;
            if (tiempoSubtitulo <= 0)
            {
                cajaSubtitulo.SetActive(false);
            }
        }

        alturaBarras = Mathf.MoveTowards(alturaBarras, alturaBarrasObjetivo, dt * 200f);
        barraArriba.sizeDelta = new Vector2(0, alturaBarras);
        barraAbajo.sizeDelta = new Vector2(0, alturaBarras);

        if (mirandoCofre && Keyboard.current != null && Time.frameCount > cuadroAbierto)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame)
            {
                TomarCofre();
            }
            else if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                CerrarCofre();
            }
        }
        if (leyendo && Time.frameCount > cuadroAbierto && Keyboard.current != null && (Keyboard.current.eKey.wasPressedThisFrame || Keyboard.current.escapeKey.wasPressedThisFrame))
        {
            StartCoroutine(CerrarDiarioLuego());
        }
    }

    IEnumerator CerrarDiarioLuego()
    {
        yield return null;
        CerrarDiario();
    }

    public void MostrarHUD(bool si)
    {
        hud.SetActive(si);
    }

    public void MostrarMenu(bool si)
    {
        menu.SetActive(si);
        if (!si)
        {
            panelControles.SetActive(false);
        }
    }

    public void MostrarPausa(bool si)
    {
        pausa.SetActive(si);
        if (!si)
        {
            panelControles.SetActive(false);
        }
    }

    public void Senal(float fuerza)
    {
        if (textoSenal == null)
        {
            return;
        }
        if (fuerza < 0f)
        {
            textoSenal.text = "";
            return;
        }
        int barras = Mathf.RoundToInt(fuerza * 10f);
        string b = new string('|', barras) + "<color=#2a4a3a>" + new string('|', 10 - barras) + "</color>";
        textoSenal.text = "CANAL 7   <b>" + b + "</b>   " + Mathf.RoundToInt(fuerza * 100f) + "%";
    }

    public void Objetivo(string texto)
    {
        textoObjetivo.text = texto;
        tarjetaObjetivo.gameObject.SetActive(!string.IsNullOrEmpty(texto));
        int lineas = 0;
        if (!string.IsNullOrEmpty(texto))
        {
            foreach (string l in texto.Split('\n'))
            {
                lineas = lineas + Mathf.Max(1, Mathf.CeilToInt(l.Length / 52f));
            }
        }
        tarjetaObjetivo.rectTransform.sizeDelta = new Vector2(640, 62 + lineas * 27);
    }

    public void Prompt(string texto)
    {
        textoPrompt.text = texto;
    }

    public void Aviso(string texto)
    {
        Text t = Texto("Aviso", canvas.transform, Vector2.zero, Vector2.zero, new Vector2(40, 250), new Vector2(900, 34), texto, 24, TextAnchor.MiddleLeft, Color.white);
        avisos.Add(t);
        tiemposAvisos.Add(0f);
        if (avisos.Count > 6)
        {
            Destroy(avisos[0].gameObject);
            avisos.RemoveAt(0);
            tiemposAvisos.RemoveAt(0);
        }
    }

    public void Subtitulo(string quien, string texto, float duracion)
    {
        cajaSubtitulo.SetActive(true);
        string color = quien == "Lía" ? "#9fe0ff" : "#ffd27f";
        textoSubtitulo.text = "<b><color=" + color + ">" + quien + ":</color></b>  " + texto;
        tiempoSubtitulo = duracion;
    }

    public void Letterbox(bool si)
    {
        alturaBarrasObjetivo = si ? 120f : 0f;
    }

    public void AlternarFabricar()
    {
        if (fabricando)
        {
            CerrarFabricar();
        }
        else
        {
            AbrirFabricar();
        }
    }

    public void AbrirFabricar()
    {
        fabricando = true;
        panelFabricar.SetActive(true);
        StartCoroutine(Efectos.Aparecer(panelFabricar.transform, 0.18f));
        RefrescarFabricar();
    }

    public void CerrarFabricar()
    {
        fabricando = false;
        panelFabricar.SetActive(false);
    }

    string Descripcion(string id)
    {
        if (id == "hacha") return "Hoja oxidada del Gaviota con mango nuevo. Corta palmeras.";
        if (id == "antorcha") return "Luz para la noche. Enciéndela con F.";
        if (id == "fogata") return "Calor y luz. Te seca y te protege del frío.";
        if (id == "refugio") return "Duerme a salvo, lejos de la marea.";
        if (id == "radio") return "Arréglala y pide ayuda por el canal 7.";
        return "";
    }

    void RefrescarFabricar()
    {
        for (int i = listaRecetas.childCount - 1; i >= 0; i--)
        {
            Destroy(listaRecetas.GetChild(i).gameObject);
        }
        for (int i = listaMochila.childCount - 1; i >= 0; i--)
        {
            Destroy(listaMochila.GetChild(i).gameObject);
        }
        Inventario inv = Inventario.instancia;
        int n = 0;
        foreach (Receta r in inv.recetas)
        {
            int col = n % 3;
            int fila = n / 3;
            bool tiene = inv.YaLoTiene(r);
            bool puede = inv.PuedeFabricar(r) && !tiene;
            Color colorCarta = puede ? new Color(0.1f, 0.2f, 0.18f, 0.95f) : new Color(0.08f, 0.11f, 0.12f, 0.95f);
            if (tiene)
            {
                colorCarta = new Color(0.12f, 0.16f, 0.1f, 0.95f);
            }
            Image carta = PanelRedondo("Carta", listaRecetas, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 352f, -fila * 340f), new Vector2(336, 324), colorCarta);
            carta.rectTransform.pivot = new Vector2(0, 1);
            Image brillo = PanelRedondo("Brillo", carta.transform, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), new Vector2(-8, 150), puede ? new Color(0.4f, 0.9f, 0.7f, 0.08f) : new Color(1f, 1f, 1f, 0.03f));
            brillo.rectTransform.pivot = new Vector2(0.5f, 1f);
            brillo.raycastTarget = false;
            Icono(carta.transform, r.id, new Vector2(80, -82), 120);
            Texto("Nombre", carta.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -30), new Vector2(175, 70), "<b>" + r.nombre + "</b>", 24, TextAnchor.UpperLeft, Color.white);
            Texto("Desc", carta.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(150, -95), new Vector2(175, 60), Descripcion(r.id), 16, TextAnchor.UpperLeft, new Color(1f, 1f, 1f, 0.6f));
            for (int i = 0; i < r.ingredientes.Length; i++)
            {
                int tengo = inv.Cantidad(r.ingredientes[i]);
                bool basta = tengo >= r.cantidades[i];
                Image chip = PanelRedondo("Chip", carta.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16 + i * 104, -164), new Vector2(96, 64), basta ? new Color(0.2f, 0.45f, 0.3f, 0.55f) : new Color(0.45f, 0.15f, 0.12f, 0.5f));
                chip.rectTransform.pivot = new Vector2(0, 1);
                Icono(chip.transform, r.ingredientes[i], new Vector2(30, -32), 46);
                Texto("Cant", chip.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(54, -18), new Vector2(50, 30), tengo + "/" + r.cantidades[i], 18, TextAnchor.UpperLeft, basta ? new Color(0.7f, 1f, 0.8f) : new Color(1f, 0.7f, 0.65f));
            }
            Receta receta = r;
            string textoBoton = tiene ? "Ya lo tienes" : (puede ? "Fabricar" : "Faltan materiales");
            Button b = Boton("Hacer", carta.transform, new Vector2(0.5f, 0), new Vector2(0, 42), new Vector2(300, 56), textoBoton, 22, () => { Inventario.instancia.Fabricar(receta); RefrescarFabricar(); });
            Image bi = b.GetComponent<Image>();
            bi.sprite = Redondo();
            bi.type = Image.Type.Sliced;
            bi.color = puede ? new Color(0.9f, 0.6f, 0.25f, 1f) : new Color(1f, 1f, 1f, 0.08f);
            b.interactable = puede;
            n++;
        }

        int k = 0;
        foreach (KeyValuePair<string, int> par in inv.cosas)
        {
            if (par.Value <= 0)
            {
                continue;
            }
            Ranura(listaMochila, par.Key, par.Value, k);
            k++;
        }
        if (inv.tieneHacha) { Ranura(listaMochila, "hacha", 1, k); k++; }
        if (inv.tieneAntorcha) { Ranura(listaMochila, "antorcha", 1, k); k++; }
        if (inv.radioReparada) { Ranura(listaMochila, "radio", 1, k); k++; }
        textoInventario.text = k == 0 ? "Todavía no tienes nada.\nRecoge ramas, piedras y fibra de los arbustos." : "";
    }

    void Ranura(RectTransform padre, string id, int cantidad, int indice)
    {
        int col = indice % 3;
        int fila = indice / 3;
        Image r = PanelRedondo("Ranura", padre, new Vector2(0, 1), new Vector2(0, 1), new Vector2(col * 112f, -fila * 130f), new Vector2(104, 122), new Color(1f, 1f, 1f, 0.06f));
        r.rectTransform.pivot = new Vector2(0, 1);
        Icono(r.transform, id, new Vector2(52, -46), 72);
        Texto("Cant", r.transform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 4), new Vector2(90, 28), (cantidad > 1 ? "x" + cantidad + "  " : "") + Inventario.Nombre(id), 13, TextAnchor.LowerCenter, new Color(1f, 1f, 1f, 0.85f));
    }

    public void AbrirCofre(Interactuable it)
    {
        cofreActual = it;
        mirandoCofre = true;
        cuadroAbierto = Time.frameCount;
        tituloCofre.text = it.texto.Replace("Abrir ", "").Replace("abrir ", "");
        tituloCofre.text = char.ToUpper(tituloCofre.text[0]) + tituloCofre.text.Substring(1);
        for (int i = listaCofre.childCount - 1; i >= 0; i--)
        {
            Destroy(listaCofre.GetChild(i).gameObject);
        }
        if (it.numero > 0 && it.dato != "")
        {
            Ranura(listaCofre, it.dato, it.numero, 0);
        }
        else
        {
            Texto("Vacio", listaCofre, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -20), new Vector2(700, 60), "Está vacío.", 26, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.6f));
        }
        panelCofre.SetActive(true);
        StartCoroutine(Efectos.Aparecer(panelCofre.transform, 0.18f));
        Cofre c = it.GetComponent<Cofre>();
        if (c != null)
        {
            c.Abrir();
        }
    }

    public void TomarCofre()
    {
        if (cofreActual != null && cofreActual.numero > 0 && cofreActual.dato != "")
        {
            Inventario.instancia.Agregar(cofreActual.dato, cofreActual.numero);
            Sonidos.instancia.Recoger();
            cofreActual.numero = 0;
            cofreActual.dato = "";
            cofreActual.texto = "Cofre vacío";
        }
        CerrarCofre();
    }

    public void CerrarCofre()
    {
        mirandoCofre = false;
        panelCofre.SetActive(false);
        if (cofreActual != null)
        {
            Cofre c = cofreActual.GetComponent<Cofre>();
            if (c != null)
            {
                c.Cerrar();
            }
        }
        cofreActual = null;
    }

    public void AbrirDiario(string titulo, string cuerpo)
    {
        leyendo = true;
        cuadroAbierto = Time.frameCount;
        textoDiarioTitulo.text = titulo;
        textoDiarioCuerpo.text = cuerpo;
        panelDiario.SetActive(true);
        StartCoroutine(Efectos.Aparecer(panelDiario.transform, 0.2f));
    }

    public void CerrarDiario()
    {
        leyendo = false;
        panelDiario.SetActive(false);
    }

    public void MostrarFinal(string texto)
    {
        textoFinal.text = texto;
        panelFinal.SetActive(true);
        MostrarHUD(false);
    }

    public void OcultarFinal()
    {
        panelFinal.SetActive(false);
    }

    Image bajoAgua;

    public void BajoAgua(float t)
    {
        if (bajoAgua == null)
        {
            bajoAgua = Panel("BajoAgua", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0));
            bajoAgua.raycastTarget = false;
            bajoAgua.transform.SetSiblingIndex(0);
        }
        bajoAgua.color = new Color(0.03f, 0.16f, 0.15f, 0.82f * t);
    }

    public void PonerNegro(float alfa)
    {
        negro.color = new Color(0, 0, 0, alfa);
    }

    public IEnumerator Fundido(float objetivo, float duracion)
    {
        float inicio = negro.color.a;
        float t = 0;
        while (t < 1f)
        {
            t = t + Time.unscaledDeltaTime / Mathf.Max(0.01f, duracion);
            negro.color = new Color(0, 0, 0, Mathf.Lerp(inicio, objetivo, t));
            yield return null;
        }
        negro.color = new Color(0, 0, 0, objetivo);
    }

    public IEnumerator TextoCine(string texto, int tamaño, float duracion)
    {
        textoCine.text = texto;
        textoCine.fontSize = tamaño;
        float t = 0;
        while (t < duracion)
        {
            t = t + Time.deltaTime;
            float a = Mathf.Min(Mathf.Clamp01(t / 1f), Mathf.Clamp01((duracion - t) / 1f));
            textoCine.color = new Color(1f, 0.97f, 0.9f, a);
            if (Cinematica.instancia != null && Cinematica.instancia.saltar)
            {
                break;
            }
            yield return null;
        }
        textoCine.color = new Color(1, 1, 1, 0);
    }
}
