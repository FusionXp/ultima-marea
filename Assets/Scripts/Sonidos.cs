using UnityEngine;

public class Sonidos : MonoBehaviour
{
    public static Sonidos instancia;

    const int fs = 22050;
    System.Random azar = new System.Random(7);

    AudioSource musicaA;
    AudioSource musicaB;
    AudioSource oleaje;
    AudioSource viento;
    AudioSource grillos;
    AudioSource efectos;
    AudioSource radio;
    AudioSource lluvia;
    AudioSource vientoFuerte;
    AudioSource marFuerte;
    AudioSource madera;
    AudioSource selva;
    AudioSource gaviotas;
    AudioSource lluviaVidrio;
    AudioSource lluviaTecho;
    AudioSource marBravo;
    AudioSource olasCerca;
    AudioSource rio;
    AudioSource ranas;
    AudioSource rugido;
    AudioClip[] maullidos;
    AudioClip[] caidas;
    AudioClip[] pasosPasto;
    AudioClip clipMiedo;
    AudioClip clipSalpica;
    AudioClip clipImpacto;
    AudioClip clipImpactoMetal;
    AudioClip clipWhoosh;
    AudioClip clipPapeles;
    AudioClip clipCofreAbrir;
    AudioClip clipCofreCerrar;
    AudioClip clipRonroneo;
    AudioClip clipAve;
    float proximaSalpicadura = 3f;
    float proximaAve = 10f;
    public float cercaRio = 0f;
    public float olaCerca = 0f;
    AudioClip[] truenos;
    AudioClip clipGaviota;
    AudioClip clipMadera;
    AudioClip clipChapuzon;
    float proximaGaviota = 8f;
    public bool tormentaBarco = false;
    public float fuerzaTormenta = 1f;
    bool usandoA = true;
    AudioClip musicaActual;
    public float volumenMusica = 0.5f;
    public bool radioEncendida = false;

    public AudioClip clipMenu;
    public AudioClip clipDia;
    public AudioClip clipNoche;
    public AudioClip clipMarea;
    public AudioClip clipFinal;
    public AudioClip clipFuego;
    AudioClip clipOleaje;
    AudioClip clipViento;
    AudioClip clipGrillos;
    AudioClip clipEstatica;
    AudioClip clipPaso;
    AudioClip clipPasoAgua;
    AudioClip clipRecoger;
    AudioClip clipGolpe;
    AudioClip clipArbol;
    AudioClip clipFabricar;
    AudioClip clipComer;
    AudioClip clipBeber;
    AudioClip clipMaullido;
    AudioClip clipTrueno;
    AudioClip clipSusto;
    AudioClip clipPagina;
    AudioClip clipClic;

    void Awake()
    {
        instancia = this;
        musicaA = NuevaFuente(true, 0f);
        musicaB = NuevaFuente(true, 0f);
        oleaje = NuevaFuente(true, 0.4f);
        viento = NuevaFuente(true, 0.15f);
        grillos = NuevaFuente(true, 0f);
        efectos = NuevaFuente(false, 1f);
        radio = NuevaFuente(true, 0f);

        clipOleaje = Oleaje();
        clipViento = Viento();
        clipGrillos = Grillos();
        clipFuego = Fuego();
        clipEstatica = Estatica();
        clipPaso = GenPaso(false);
        clipPasoAgua = GenPaso(true);
        clipRecoger = Barrido(520f, 1040f, 0.12f, "recoger");
        clipClic = Barrido(900f, 900f, 0.04f, "clic");
        clipGolpe = GolpeSeco();
        clipArbol = ArbolCae();
        clipFabricar = Fabricado();
        clipComer = Crujido();
        clipBeber = Tragos();
        clipMaullido = Maullido();
        clipTrueno = GenTrueno();
        clipSusto = GenSusto();
        clipPagina = GenPagina();

        clipMenu = CancionMenu();
        clipDia = CancionDia();
        clipNoche = CancionNoche();
        clipMarea = CancionMarea();
        clipFinal = CancionFinal();

        AudioClip real = Cargar("olas");
        if (real != null) clipOleaje = real;
        real = Cargar("viento");
        if (real != null) clipViento = real;
        real = Cargar("selva_noche");
        if (real != null) clipGrillos = real;
        lluvia = Bucle("tormenta_lluvia");
        vientoFuerte = Bucle("viento_tormenta");
        marFuerte = Bucle("mar_tormenta");
        madera = Bucle("madera_barco");
        selva = Bucle("selva_aves");
        gaviotas = Bucle("olas_gaviotas");
        clipGaviota = Cargar("gaviotas");
        clipMadera = Cargar("madera_cruje");
        clipChapuzon = Cargar("chapuzon");
        lluviaVidrio = Bucle("lluvia_vidrio");
        lluviaTecho = Bucle("lluvia_techo");
        marBravo = Bucle("mar_bravo");
        olasCerca = Bucle("olas_cerca");
        rio = Bucle("rio");
        ranas = Bucle("selva_ranas");
        rugido = Bucle("tormenta_rumor");
        if (rugido != null)
        {
            rugido.clip = Cargar("trueno_profundo");
            rugido.Play();
        }
        maullidos = Varios("gato_dulce", "gato_atencion", "gato_hambre");
        caidas = Varios("lata_cae", "metal_cae", "tablas_caen");
        pasosPasto = Varios("paso_pasto", "paso_pasto2");
        clipMiedo = Cargar("gato_miedo");
        clipSalpica = Cargar("salpicadura");
        clipImpacto = Cargar("ola_impacto");
        clipImpactoMetal = Cargar("ola_golpe_metal");
        clipWhoosh = Cargar("tormenta_whoosh");
        clipPapeles = Cargar("papeles_viento");
        clipCofreAbrir = Cargar("cofre_abrir");
        clipCofreCerrar = Cargar("cofre_cerrar");
        clipRonroneo = Cargar("gato_ronroneo");
        clipAve = Cargar("ave_tropical");
        AudioClip playa = Cargar("playa_olas");
        if (playa != null) clipOleaje = playa;
        AudioClip estatica = Cargar("radio_estatica");
        if (estatica != null) clipEstatica = estatica;
        AudioClip pagina = Cargar("pagina");
        if (pagina != null) clipPagina = pagina;
        System.Collections.Generic.List<AudioClip> lista = new System.Collections.Generic.List<AudioClip>();
        foreach (string n in new string[] { "trueno_cerca", "trueno_lejos", "trueno_rumor" })
        {
            AudioClip c = Cargar(n);
            if (c != null) lista.Add(c);
        }
        truenos = lista.ToArray();

        oleaje.clip = clipOleaje;
        oleaje.Play();
        viento.clip = clipViento;
        viento.Play();
        grillos.clip = clipGrillos;
        grillos.Play();
        radio.clip = clipEstatica;
        radio.Play();
    }

    AudioClip Cargar(string nombre)
    {
        return Resources.Load<AudioClip>("Sonidos/" + nombre);
    }

    AudioClip[] Varios(params string[] nombres)
    {
        System.Collections.Generic.List<AudioClip> lista = new System.Collections.Generic.List<AudioClip>();
        foreach (string n in nombres)
        {
            AudioClip c = Cargar(n);
            if (c != null)
            {
                lista.Add(c);
            }
        }
        return lista.ToArray();
    }

    AudioSource Bucle(string nombre)
    {
        AudioClip c = Cargar(nombre);
        if (c == null)
        {
            return null;
        }
        AudioSource a = NuevaFuente(true, 0f);
        a.clip = c;
        a.Play();
        return a;
    }

    void Volumen(AudioSource a, float v, float dt)
    {
        if (a != null)
        {
            a.volume = Mathf.Lerp(a.volume, v, dt);
        }
    }

    AudioSource NuevaFuente(bool loop, float volumen)
    {
        AudioSource a = gameObject.AddComponent<AudioSource>();
        a.loop = loop;
        a.volume = volumen;
        a.playOnAwake = false;
        a.spatialBlend = 0f;
        return a;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        AudioSource activa = usandoA ? musicaA : musicaB;
        AudioSource otra = usandoA ? musicaB : musicaA;
        activa.volume = Mathf.MoveTowards(activa.volume, musicaActual == null ? 0 : volumenMusica, dt * 0.25f);
        otra.volume = Mathf.MoveTowards(otra.volume, 0, dt * 0.25f);
        if (otra.volume <= 0 && otra.isPlaying)
        {
            otra.Stop();
        }

        float orilla = 0.6f;
        float altura = 0f;
        float noche = 0f;
        if (Jugador.instancia != null && Isla.instancia != null)
        {
            Vector3 p = Camera.main != null ? Camera.main.transform.position : Jugador.instancia.transform.position;
            float r = new Vector2(p.x, p.z).magnitude / Isla.instancia.radio;
            orilla = Mathf.Clamp01((r - 0.45f) / 0.45f);
            altura = Mathf.Clamp01(p.y / 35f);
        }
        if (Reloj.instancia != null)
        {
            noche = 1f - Reloj.instancia.Luz01();
        }
        float marea = (Mar.instancia != null && Mar.instancia.mareaFuerte) ? 1f : 0f;
        float tierra = 1f - Mathf.Clamp01((orilla - 0.15f) / 0.45f);
        if (Jugador.instancia != null && Jugador.instancia.EnAgua())
        {
            tierra = 0f;
        }
        float dia = 1f - noche;
        float tb = tormentaBarco ? 1f : 0f;
        float tierraReal = tierra * (1f - tb);
        float f = fuerzaTormenta;
        oleaje.volume = Mathf.Lerp(oleaje.volume, (0.15f + 0.55f * orilla + marea * 0.2f) * (1f - tb), dt);
        viento.volume = Mathf.Lerp(viento.volume, (0.08f + altura * 0.3f + marea * 0.25f) * (1f - tb), dt);
        grillos.volume = Mathf.Lerp(grillos.volume, noche * 0.35f * tierraReal, dt);
        Volumen(selva, dia * 0.35f * tierraReal, dt);
        Volumen(gaviotas, dia * 0.4f * orilla * (1f - tb), dt);
        Volumen(lluvia, tb * 0.85f * f + marea * 0.35f, dt);
        Volumen(vientoFuerte, tb * 0.7f * f + marea * 0.3f, dt);
        Volumen(marFuerte, tb * 0.75f * f + marea * 0.35f * orilla, dt);
        Volumen(madera, tb * 0.55f, dt);
        Volumen(lluviaVidrio, tb * 0.7f * f, dt);
        Volumen(lluviaTecho, tb * 0.45f * f, dt);
        Volumen(marBravo, tb * 0.6f * f + marea * 0.3f * orilla, dt);
        Volumen(olasCerca, Mathf.Clamp01((orilla - 0.55f) / 0.35f) * 0.45f * (1f - tb), dt);
        Volumen(rio, cercaRio * 0.55f * (1f - tb), dt);
        Volumen(ranas, noche * 0.3f * tierraReal, dt);
        Volumen(rugido, olaCerca * 1f, dt * 3f);
        if (rugido != null)
        {
            rugido.pitch = 0.75f + olaCerca * 0.35f;
        }
        if (tb > 0.5f)
        {
            proximaSalpicadura = proximaSalpicadura - dt;
            if (proximaSalpicadura <= 0f && clipSalpica != null)
            {
                proximaSalpicadura = Random.Range(1.5f, 4.5f);
                efectos.pitch = Random.Range(0.7f, 1.0f);
                efectos.PlayOneShot(clipSalpica, Random.Range(0.5f, 0.9f));
            }
        }
        proximaAve = proximaAve - dt;
        if (proximaAve <= 0f && clipAve != null)
        {
            proximaAve = Random.Range(8f, 25f);
            if (dia > 0.5f && tierraReal > 0.4f)
            {
                efectos.pitch = Random.Range(0.85f, 1.2f);
                efectos.PlayOneShot(clipAve, 0.2f * tierraReal);
            }
        }
        radio.volume = Mathf.Lerp(radio.volume, radioEncendida ? 0.22f : 0f, dt * 3f);

        proximaGaviota = proximaGaviota - dt;
        if (proximaGaviota <= 0 && clipGaviota != null)
        {
            proximaGaviota = Random.Range(12f, 30f);
            if (dia > 0.5f && orilla > 0.3f && tb < 0.5f)
            {
                efectos.pitch = Random.Range(0.9f, 1.1f);
                efectos.PlayOneShot(clipGaviota, 0.25f * orilla);
            }
        }
    }

    public void Musica(AudioClip clip)
    {
        if (clip == musicaActual)
        {
            return;
        }
        musicaActual = clip;
        usandoA = !usandoA;
        AudioSource nueva = usandoA ? musicaA : musicaB;
        nueva.clip = clip;
        nueva.volume = 0;
        if (clip != null)
        {
            nueva.Play();
        }
    }

    public void Paso(bool agua)
    {
        efectos.pitch = Random.Range(0.85f, 1.15f);
        if (!agua && pasosPasto != null && pasosPasto.Length > 0)
        {
            efectos.PlayOneShot(pasosPasto[Random.Range(0, pasosPasto.Length)], 0.3f);
            return;
        }
        efectos.PlayOneShot(agua ? clipPasoAgua : clipPaso, agua ? 0.5f : 0.35f);
    }

    public void Caida()
    {
        if (caidas != null && caidas.Length > 0)
        {
            efectos.pitch = Random.Range(0.85f, 1.1f);
            efectos.PlayOneShot(caidas[Random.Range(0, caidas.Length)], 0.7f);
        }
    }

    public void Papeles()
    {
        if (clipPapeles != null)
        {
            Uno(clipPapeles, 0.6f);
        }
    }

    public void OlaViene()
    {
        if (clipWhoosh != null)
        {
            Uno(clipWhoosh, 1f);
        }
    }

    public void CofreAbrir()
    {
        if (clipCofreAbrir != null)
        {
            Uno(clipCofreAbrir, 0.7f);
        }
    }

    public void CofreCerrar()
    {
        if (clipCofreCerrar != null)
        {
            Uno(clipCofreCerrar, 0.6f);
        }
    }

    public void Ronronear(Vector3 pos)
    {
        if (clipRonroneo != null)
        {
            AudioSource.PlayClipAtPoint(clipRonroneo, pos, 0.5f);
        }
    }

    public void Recoger() { Uno(clipRecoger, 0.5f); }
    public void Clic() { Uno(clipClic, 0.3f); }
    public void Golpe() { Uno(clipGolpe, 0.8f); }
    public void Arbol() { Uno(clipArbol, 0.9f); }
    public void Fabricar() { Uno(clipFabricar, 0.6f); }
    public void Comer() { Uno(clipComer, 0.6f); }
    public void Beber() { Uno(clipBeber, 0.6f); }
    public void Trueno()
    {
        if (truenos != null && truenos.Length > 0)
        {
            Uno(truenos[Random.Range(0, truenos.Length)], 1f);
            return;
        }
        Uno(clipTrueno, 1f);
    }

    public void TruenoCerca()
    {
        if (truenos != null && truenos.Length > 0)
        {
            Uno(truenos[0], 1f);
            return;
        }
        Uno(clipTrueno, 1f);
    }

    public void CrujeMadera()
    {
        if (clipMadera != null)
        {
            efectos.pitch = Random.Range(0.8f, 1.1f);
            efectos.PlayOneShot(clipMadera, 0.8f);
        }
    }

    public void Ola()
    {
        if (clipImpacto != null)
        {
            Uno(clipImpacto, 1f);
        }
        if (clipImpactoMetal != null)
        {
            Uno(clipImpactoMetal, 0.8f);
        }
        if (clipChapuzon != null)
        {
            Uno(clipChapuzon, 1f);
        }
    }
    public void Susto() { Uno(clipSusto, 0.8f); }
    AudioClip clipPitido;

    public void Pitido(float tono)
    {
        if (clipPitido == null)
        {
            int n = (int)(fs * 0.09f);
            float[] d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)fs;
                float env = Mathf.Min(1f, i / 200f) * Mathf.Clamp01((n - i) / 600f);
                d[i] = Mathf.Sin(t * 2f * Mathf.PI * 1200f) * env + Mathf.Sin(t * 2f * Mathf.PI * 2400f) * env * 0.2f;
            }
            clipPitido = Hacer("pitido", d, 0.5f);
        }
        efectos.pitch = tono;
        efectos.PlayOneShot(clipPitido, 0.45f);
    }

    public void Voz(string nombre)
    {
        AudioClip c = Cargar(nombre);
        if (c != null)
        {
            Uno(c, 0.75f);
        }
    }

    public void Tos()
    {
        AudioClip c = Cargar("tos");
        if (c != null)
        {
            Uno(c, 0.8f);
        }
    }
    public void Pagina() { Uno(clipPagina, 0.6f); }

    void Uno(AudioClip c, float volumen)
    {
        efectos.pitch = 1f;
        efectos.PlayOneShot(c, volumen);
    }

    public void Maullar(Vector3 pos)
    {
        Maullar(pos, false);
    }

    public void Maullar(Vector3 pos, bool miedo)
    {
        GameObject g = new GameObject("Maullido");
        g.transform.position = pos;
        AudioSource a = g.AddComponent<AudioSource>();
        a.clip = clipMaullido;
        if (miedo && clipMiedo != null)
        {
            a.clip = clipMiedo;
        }
        else if (maullidos != null && maullidos.Length > 0)
        {
            a.clip = maullidos[Random.Range(0, maullidos.Length)];
        }
        a.spatialBlend = 0.85f;
        a.pitch = Random.Range(0.9f, 1.15f);
        a.volume = 0.8f;
        a.minDistance = 3f;
        a.maxDistance = 40f;
        a.Play();
        Destroy(g, 2f);
    }

    float R()
    {
        return (float)(azar.NextDouble() * 2.0 - 1.0);
    }

    static float Frec(int midi)
    {
        return 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }

    AudioClip Hacer(string nombre, float[] datos, float pico)
    {
        float m = 0.0001f;
        for (int i = 0; i < datos.Length; i++)
        {
            m = Mathf.Max(m, Mathf.Abs(datos[i]));
        }
        float k = pico / m;
        for (int i = 0; i < datos.Length; i++)
        {
            datos[i] = datos[i] * k;
        }
        AudioClip c = AudioClip.Create(nombre, datos.Length, 1, fs, false);
        c.SetData(datos, 0);
        return c;
    }

    float[] Lazo(float[] d, float segundos)
    {
        int fundido = (int)(segundos * fs);
        int n = d.Length - fundido;
        float[] salida = new float[n];
        for (int i = 0; i < n; i++)
        {
            salida[i] = d[i];
        }
        for (int i = 0; i < fundido; i++)
        {
            float t = i / (float)fundido;
            salida[i] = d[i] * t + d[n + i] * (1f - t);
        }
        return salida;
    }

    void PasaBajos(float[] d, float a)
    {
        float y = 0;
        for (int i = 0; i < d.Length; i++)
        {
            y = y + a * (d[i] - y);
            d[i] = y;
        }
    }

    void Eco(float[] d, float segundos, float retro)
    {
        int r = (int)(segundos * fs);
        for (int i = r; i < d.Length; i++)
        {
            d[i] = d[i] + d[i - r] * retro;
        }
    }

    void Pad(float[] d, float inicio, float duracion, int midi, float volumen)
    {
        float f = Frec(midi);
        int a = (int)(inicio * fs);
        int largo = (int)(duracion * fs);
        float ataque = Mathf.Min(0.8f, duracion * 0.3f) * fs;
        for (int i = 0; i < largo; i++)
        {
            int idx = a + i;
            if (idx >= d.Length) break;
            float t = i / (float)fs;
            float env = Mathf.Min(1f, i / ataque) * Mathf.Min(1f, (largo - i) / ataque);
            float s = Mathf.Sin(2f * Mathf.PI * f * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * f * 1.004f * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * f * 2f * t);
            d[idx] = d[idx] + s * env * volumen;
        }
    }

    void Pluck(float[] d, float inicio, int midi, float volumen, float duracion, float decaimiento)
    {
        float f = Frec(midi);
        int n = Mathf.Max(2, (int)(fs / f));
        float[] buf = new float[n];
        for (int i = 0; i < n; i++)
        {
            buf[i] = R();
        }
        int a = (int)(inicio * fs);
        int total = (int)(duracion * fs);
        int p = 0;
        for (int i = 0; i < total; i++)
        {
            int idx = a + i;
            if (idx >= d.Length) break;
            float s = buf[p];
            int q = (p + 1) % n;
            buf[p] = (buf[p] + buf[q]) * 0.5f * decaimiento;
            p = q;
            d[idx] = d[idx] + s * volumen;
        }
    }

    void Bajo(float[] d, float inicio, int midi, float volumen, float duracion)
    {
        float f = Frec(midi);
        int a = (int)(inicio * fs);
        int largo = (int)(duracion * fs);
        for (int i = 0; i < largo; i++)
        {
            int idx = a + i;
            if (idx >= d.Length) break;
            float t = i / (float)fs;
            float env = Mathf.Exp(-t * 2.5f) * Mathf.Min(1f, i / 200f);
            d[idx] = d[idx] + (Mathf.Sin(2f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(4f * Mathf.PI * f * t)) * env * volumen;
        }
    }

    void Latido(float[] d, float inicio, float volumen)
    {
        int a = (int)(inicio * fs);
        int largo = (int)(0.35f * fs);
        float fase = 0;
        for (int i = 0; i < largo; i++)
        {
            int idx = a + i;
            if (idx >= d.Length) break;
            float t = i / (float)fs;
            float f = 40f + 70f * Mathf.Exp(-t * 25f);
            fase = fase + 2f * Mathf.PI * f / fs;
            d[idx] = d[idx] + Mathf.Sin(fase) * Mathf.Exp(-t * 9f) * volumen;
        }
    }

    void Sonaja(float[] d, float inicio, float volumen)
    {
        int a = (int)(inicio * fs);
        int largo = (int)(0.06f * fs);
        float previo = 0;
        for (int i = 0; i < largo; i++)
        {
            int idx = a + i;
            if (idx >= d.Length) break;
            float t = i / (float)fs;
            float x = R();
            float alto = x - previo;
            previo = x;
            d[idx] = d[idx] + alto * Mathf.Exp(-t * 60f) * volumen;
        }
    }

    AudioClip CancionDia()
    {
        float pulso = 60f / 96f;
        float total = 32 * pulso;
        float[] d = new float[(int)((total + 2.5f) * fs)];
        int[][] acordes = { new int[] { 57, 60, 64 }, new int[] { 53, 57, 60 }, new int[] { 48, 52, 55 }, new int[] { 55, 59, 62 } };
        for (int c = 0; c < 4; c++)
        {
            int[] ac = acordes[c];
            float inicio = c * 8 * pulso;
            foreach (int nota in ac)
            {
                Pad(d, inicio, 8 * pulso + 0.5f, nota, 0.05f);
            }
            for (int compas = 0; compas < 2; compas++)
            {
                float ini = inicio + compas * 4 * pulso;
                Bajo(d, ini, ac[0] - 12, 0.28f, pulso * 1.8f);
                Bajo(d, ini + 2 * pulso, ac[0] - 12, 0.22f, pulso * 1.8f);
                int[] patron = { ac[0], ac[1], ac[2], ac[0] + 12, ac[2], ac[1], ac[0] + 12, ac[2] + 12 };
                for (int e = 0; e < 8; e++)
                {
                    Pluck(d, ini + e * pulso / 2f, patron[e] + 12, 0.2f, 1.3f, 0.996f);
                    if (e % 2 == 1)
                    {
                        Sonaja(d, ini + e * pulso / 2f, 0.08f);
                    }
                }
            }
        }
        int[] melodia = { 76, 74, 72, 71, 72, 74, 76, 79 };
        for (int i = 0; i < melodia.Length; i++)
        {
            Pluck(d, 16 * pulso + i * 2 * pulso, melodia[i], 0.22f, 2f, 0.998f);
        }
        Eco(d, pulso * 0.75f, 0.28f);
        return Hacer("Dia", Lazo(d, 2.5f), 0.8f);
    }

    AudioClip CancionNoche()
    {
        float pulso = 60f / 66f;
        float total = 32 * pulso;
        float[] d = new float[(int)((total + 3f) * fs)];
        int[][] acordes = { new int[] { 57, 60, 64 }, new int[] { 52, 55, 59 }, new int[] { 53, 57, 60 }, new int[] { 52, 56, 59 } };
        for (int c = 0; c < 4; c++)
        {
            int[] ac = acordes[c];
            float inicio = c * 8 * pulso;
            foreach (int nota in ac)
            {
                Pad(d, inicio, 8 * pulso + 1f, nota - 12, 0.05f);
            }
            for (int b = 0; b < 8; b = b + 2)
            {
                int nota = ac[(b / 2) % 3] + 12 + (b == 6 ? 12 : 0);
                Pluck(d, inicio + b * pulso, nota, 0.14f, 2.5f, 0.998f);
            }
        }
        Eco(d, 0.6f, 0.45f);
        PasaBajos(d, 0.35f);
        return Hacer("Noche", Lazo(d, 3f), 0.7f);
    }

    AudioClip CancionMarea()
    {
        float pulso = 0.5f;
        float total = 32 * pulso;
        float[] d = new float[(int)((total + 2f) * fs)];
        float faseA = 0;
        float faseB = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            faseA = faseA + 2f * Mathf.PI * Frec(33) / fs;
            faseB = faseB + 2f * Mathf.PI * Frec(40) / fs;
            float s = 0;
            for (int h = 1; h <= 6; h++)
            {
                s = s + Mathf.Sin(faseA * h) / h + 0.6f * Mathf.Sin(faseB * h) / h;
            }
            d[i] = s * 0.09f;
        }
        PasaBajos(d, 0.08f);
        for (int b = 0; b < 32; b++)
        {
            Latido(d, b * pulso, 0.55f);
            Latido(d, b * pulso + 0.18f, 0.35f);
        }
        for (int c = 0; c < 4; c++)
        {
            int[] ac = (c % 2 == 0) ? new int[] { 57, 60, 64 } : new int[] { 58, 62, 65 };
            int a = (int)(c * 8 * pulso * fs);
            int largo = (int)(8 * pulso * fs);
            foreach (int nota in ac)
            {
                float f = Frec(nota);
                for (int i = 0; i < largo; i++)
                {
                    int idx = a + i;
                    if (idx >= d.Length) break;
                    float t = i / (float)fs;
                    float trem = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                    float env = Mathf.Min(1f, t / 0.3f) * Mathf.Min(1f, (largo - i) / (0.3f * fs));
                    d[idx] = d[idx] + Mathf.Sin(2f * Mathf.PI * f * t) * trem * env * 0.05f;
                }
            }
        }
        Eco(d, 0.25f, 0.2f);
        return Hacer("Marea", Lazo(d, 2f), 0.85f);
    }

    AudioClip CancionMenu()
    {
        float total = 24f;
        float[] d = new float[(int)((total + 3f) * fs)];
        int[] acorde1 = { 45, 57, 60, 64, 67, 71 };
        int[] acorde2 = { 41, 53, 57, 60, 64 };
        int[] acorde3 = { 48, 55, 60, 64, 67 };
        foreach (int n in acorde1) Pad(d, 0f, 8.6f, n, 0.035f);
        foreach (int n in acorde2) Pad(d, 8f, 8.6f, n, 0.035f);
        foreach (int n in acorde3) Pad(d, 16f, 8.6f, n, 0.035f);
        int[] melodia = { 76, 74, 72, 71, 69, 71, 72, 74, 76, 79, 76, 74 };
        for (int i = 0; i < melodia.Length; i++)
        {
            Pluck(d, i * 2f + 0.5f, melodia[i], 0.16f, 3f, 0.998f);
        }
        Eco(d, 0.75f, 0.5f);
        PasaBajos(d, 0.4f);
        return Hacer("Menu", Lazo(d, 3f), 0.7f);
    }

    AudioClip CancionFinal()
    {
        float pulso = 60f / 80f;
        float total = 32 * pulso;
        float[] d = new float[(int)((total + 2.5f) * fs)];
        int[][] acordes = { new int[] { 48, 52, 55 }, new int[] { 55, 59, 62 }, new int[] { 57, 60, 64 }, new int[] { 53, 57, 60 } };
        for (int c = 0; c < 4; c++)
        {
            int[] ac = acordes[c];
            float inicio = c * 8 * pulso;
            foreach (int nota in ac)
            {
                Pad(d, inicio, 8 * pulso + 0.5f, nota, 0.05f);
            }
            Bajo(d, inicio, ac[0] - 12, 0.3f, 4 * pulso);
            Bajo(d, inicio + 4 * pulso, ac[0] - 12, 0.25f, 4 * pulso);
            for (int e = 0; e < 16; e++)
            {
                Pluck(d, inicio + e * pulso / 2f, ac[e % 3] + 12, 0.14f, 1.2f, 0.996f);
            }
        }
        int[] melodia = { 72, 74, 76, 79, 76, 74, 72, 74, 76, 77, 76, 74, 72, 71, 72, 72 };
        for (int i = 0; i < melodia.Length; i++)
        {
            Pluck(d, i * 2 * pulso, melodia[i], 0.24f, 2f, 0.998f);
        }
        Eco(d, pulso * 0.75f, 0.3f);
        return Hacer("Final", Lazo(d, 2.5f), 0.8f);
    }

    AudioClip Oleaje()
    {
        float total = 20f;
        float[] d = new float[(int)((total + 2f) * fs)];
        float marron = 0;
        float bajo = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            float blanco = R();
            marron = (marron + 0.02f * blanco) / 1.02f;
            bajo = bajo + 0.05f * (blanco - bajo);
            float ola1 = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 6.6667f - 1.57f), 3f);
            float ola2 = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 10f + 1f), 2f);
            float env = 0.2f + 0.8f * Mathf.Max(ola1, ola2 * 0.8f);
            d[i] = marron * 6f * env + bajo * 0.4f * env * env;
        }
        return Hacer("Oleaje", Lazo(d, 2f), 0.8f);
    }

    AudioClip Viento()
    {
        float total = 16f;
        float[] d = new float[(int)((total + 2f) * fs)];
        float y = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            float a = 0.01f + 0.025f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 8f));
            y = y + a * (R() - y);
            d[i] = y * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / 16f + 1f));
        }
        return Hacer("Viento", Lazo(d, 2f), 0.7f);
    }

    AudioClip Grillos()
    {
        float total = 8f;
        float[] d = new float[(int)(total * fs)];
        float[] tonos = { 4200f, 4500f, 3900f };
        for (int g = 0; g < 3; g++)
        {
            float t = (float)azar.NextDouble();
            while (t < total - 0.3f)
            {
                for (int p = 0; p < 3; p++)
                {
                    int a = (int)((t + p * 0.045f) * fs);
                    int largo = (int)(0.025f * fs);
                    for (int i = 0; i < largo; i++)
                    {
                        if (a + i >= d.Length) break;
                        float env = Mathf.Sin(Mathf.PI * i / largo);
                        d[a + i] = d[a + i] + Mathf.Sin(2f * Mathf.PI * tonos[g] * i / fs) * env * 0.3f;
                    }
                }
                t = t + 0.6f + (float)azar.NextDouble() * 0.8f;
            }
        }
        return Hacer("Grillos", d, 0.5f);
    }

    AudioClip Fuego()
    {
        float total = 6f;
        float[] d = new float[(int)((total + 1f) * fs)];
        float y = 0;
        for (int i = 0; i < d.Length; i++)
        {
            y = y + 0.06f * (R() - y);
            d[i] = y * 0.6f;
        }
        for (int c = 0; c < 40; c++)
        {
            int a = (int)(azar.NextDouble() * (d.Length - 400));
            for (int i = 0; i < 300; i++)
            {
                d[a + i] = d[a + i] + R() * Mathf.Exp(-i / 40f) * 0.8f;
            }
        }
        return Hacer("Fuego", Lazo(d, 1f), 0.6f);
    }

    AudioClip Estatica()
    {
        float total = 4f;
        float[] d = new float[(int)((total + 1f) * fs)];
        float bajo = 0;
        float aleteo = 1f;
        for (int i = 0; i < d.Length; i++)
        {
            float x = R();
            bajo = bajo + 0.3f * (x - bajo);
            if (i % 800 == 0)
            {
                aleteo = 0.4f + (float)azar.NextDouble() * 0.6f;
            }
            float t = i / (float)fs;
            float silbido = Mathf.Sin(2f * Mathf.PI * (900f + 300f * Mathf.Sin(t * 0.7f)) * t) * 0.05f;
            d[i] = (x - bajo) * aleteo + silbido;
        }
        return Hacer("Estatica", Lazo(d, 1f), 0.5f);
    }

    AudioClip GenPaso(bool agua)
    {
        float dur = agua ? 0.35f : 0.13f;
        float[] d = new float[(int)(dur * fs)];
        float y = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            y = y + (agua ? 0.4f : 0.15f) * (R() - y);
            float env = agua ? Mathf.Sin(Mathf.PI * t / dur) * Mathf.Exp(-t * 6f) : Mathf.Exp(-t * 35f);
            d[i] = y * env;
        }
        return Hacer(agua ? "PasoAgua" : "Paso", d, 0.8f);
    }

    AudioClip Barrido(float f1, float f2, float dur, string nombre)
    {
        float[] d = new float[(int)(dur * fs)];
        float fase = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)d.Length;
            float f = Mathf.Lerp(f1, f2, t);
            fase = fase + 2f * Mathf.PI * f / fs;
            d[i] = (Mathf.Sin(fase) + 0.3f * Mathf.Sin(fase * 2f)) * Mathf.Sin(Mathf.PI * t);
        }
        return Hacer(nombre, d, 0.7f);
    }

    AudioClip GolpeSeco()
    {
        float[] d = new float[(int)(0.3f * fs)];
        float fase = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            float f = 90f + 120f * Mathf.Exp(-t * 30f);
            fase = fase + 2f * Mathf.PI * f / fs;
            d[i] = Mathf.Sin(fase) * Mathf.Exp(-t * 14f) + R() * Mathf.Exp(-t * 60f) * 0.6f;
        }
        return Hacer("Golpe", d, 0.9f);
    }

    AudioClip ArbolCae()
    {
        float[] d = new float[(int)(1.6f * fs)];
        float y = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            y = y + 0.1f * (R() - y);
            float crujido = R() * Mathf.Exp(-t * 4f) * (Mathf.Sin(t * 90f) > 0.6f ? 1f : 0.2f) * 0.5f;
            float golpe = t > 1.1f ? Mathf.Sin(2f * Mathf.PI * 55f * t) * Mathf.Exp(-(t - 1.1f) * 8f) : 0f;
            d[i] = crujido + y * Mathf.Exp(-t * 2f) + golpe;
        }
        return Hacer("Arbol", d, 0.9f);
    }

    AudioClip Fabricado()
    {
        float[] d = new float[(int)(0.7f * fs)];
        Pluck(d, 0f, 72, 0.5f, 0.6f, 0.995f);
        Pluck(d, 0.1f, 76, 0.5f, 0.5f, 0.995f);
        Pluck(d, 0.2f, 79, 0.5f, 0.45f, 0.995f);
        return Hacer("Fabricar", d, 0.8f);
    }

    AudioClip Crujido()
    {
        float[] d = new float[(int)(0.5f * fs)];
        float[] inicios = { 0f, 0.15f, 0.3f };
        foreach (float ini in inicios)
        {
            int a = (int)(ini * fs);
            for (int i = 0; i < 0.08f * fs; i++)
            {
                if (a + i >= d.Length) break;
                float t = i / (float)fs;
                d[a + i] = d[a + i] + R() * Mathf.Exp(-t * 40f);
            }
        }
        return Hacer("Comer", d, 0.7f);
    }

    AudioClip Tragos()
    {
        float[] d = new float[(int)(0.7f * fs)];
        for (int g = 0; g < 3; g++)
        {
            int a = (int)(g * 0.22f * fs);
            float fase = 0;
            for (int i = 0; i < 0.12f * fs; i++)
            {
                if (a + i >= d.Length) break;
                float t = i / (float)fs;
                fase = fase + 2f * Mathf.PI * (250f + t * 1500f) / fs;
                d[a + i] = d[a + i] + Mathf.Sin(fase) * Mathf.Sin(Mathf.PI * t / 0.12f);
            }
        }
        return Hacer("Beber", d, 0.6f);
    }

    AudioClip Maullido()
    {
        float dur = 0.75f;
        float[] d = new float[(int)(dur * fs)];
        float fase = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            float u = t / dur;
            float f = 480f + 420f * Mathf.Sin(Mathf.PI * Mathf.Pow(u, 0.7f)) - 120f * u;
            f = f * (1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 6f * t));
            fase = fase + 2f * Mathf.PI * f / fs;
            float s = Mathf.Sin(fase) + 0.6f * Mathf.Sin(2f * fase) + 0.35f * Mathf.Sin(3f * fase) + 0.15f * Mathf.Sin(4f * fase);
            float env = Mathf.Min(1f, t / 0.05f) * Mathf.Min(1f, (dur - t) / 0.25f);
            d[i] = s * env;
        }
        return Hacer("Maullido", d, 0.6f);
    }

    AudioClip GenTrueno()
    {
        float[] d = new float[(int)(3.5f * fs)];
        float marron = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            marron = (marron + 0.04f * R()) / 1.02f;
            float parpadeo = 0.6f + 0.4f * Mathf.Sin(t * 13f) * Mathf.Sin(t * 5f);
            d[i] = marron * Mathf.Exp(-t * 1.1f) * parpadeo * Mathf.Min(1f, t / 0.05f);
        }
        return Hacer("Trueno", d, 0.95f);
    }

    AudioClip GenSusto()
    {
        float dur = 1.8f;
        float[] d = new float[(int)(dur * fs)];
        float[] f = { 220f, 233f, 311f, 440f };
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)fs;
            float s = 0;
            foreach (float x in f)
            {
                s = s + Mathf.Sin(2f * Mathf.PI * x * (1f + t * 0.15f) * t);
            }
            float env = Mathf.Min(1f, t / 0.15f) * Mathf.Exp(-t * 1.8f);
            d[i] = s * env * 0.4f + R() * env * 0.15f;
        }
        return Hacer("Susto", d, 0.8f);
    }

    AudioClip GenPagina()
    {
        float[] d = new float[(int)(0.35f * fs)];
        float previo = 0;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)d.Length;
            float x = R();
            d[i] = (x - previo) * Mathf.Sin(Mathf.PI * t);
            previo = x;
        }
        return Hacer("Pagina", d, 0.5f);
    }
}
