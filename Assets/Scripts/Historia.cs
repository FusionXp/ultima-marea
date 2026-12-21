using System.Collections;
using UnityEngine;

public class Historia : MonoBehaviour
{
    public static Historia instancia;

    public int paso = 0;
    public bool comio = false;
    public bool vioBarco = false;
    public bool[] diariosLeidos = new bool[6];
    public bool[] diariosMojados = new bool[6];
    public bool retiradaAnunciada = false;
    public bool mareaEnCurso = false;
    public bool mareaBajando = false;
    public bool mareaTerminada = false;
    public bool habloDespuesDeMarea = false;
    public bool hablando = false;
    public bool finalHecho = false;

    float proximoFantasma = 40f;
    float revisarAgua = 0f;

    string[] titulos = {
        "Mensaje en una botella",
        "Diario del farero — página 14",
        "Diario del farero — página 22",
        "Diario del farero — última página",
        "Página arrancada — Selva",
        "PROYECTO ALCYONE — Expediente 7"
    };

    string[] textos = {
        "Si encontraste esto, ya llegaste. No pierdas tiempo llorando por el barco: el mar no devuelve nada.\n\n" +
        "Busca fibra en los arbustos, ramas en la arena y piedras junto a las rocas. Con eso se hace un hacha.\n\n" +
        "Y escucha bien: cada siete días el mar sube. Pero a veces se adelanta. Cuando la orilla se quede seca y los animales se pongan nerviosos, sube. Sube alto.\n\n— E. M., farero",

        "Llevo once años en esta isla. Encuentro piezas de radio en las cajas que trae la marea, casi siempre del mismo modelo, como si alguien las dejara a propósito.\n\n" +
        "Por la noche, en la orilla, veo gente parada mirando el mar. No contestan. Si los alumbras, desaparecen.\n\n" +
        "No los sigas al agua.",

        "El agua del manantial es dulce y fría. Es lo único bueno que tiene este lugar. Los de la estación la llamaban \"la fuente\".\n\n" +
        "Antes de irse grabaron una palabra en todas partes: ALCYONE. Está en el letrero del faro, arriba en la montaña.\n\n" +
        "Allí arriba la radio suena sola, siempre en el canal siete.",

        "Ya no recuerdo el nombre de mi esposa. Recuerdo el olor del café, pero no su cara. La marea se lleva eso: lo que toca, lo olvida.\n\n" +
        "Si escuchas a una mujer en la radio, no le digas todo. No hasta que sepas qué quiere.\n\n" +
        "El gato sabe más que nosotros. Síguelo.",

        "No hay pájaros en esta parte de la selva. Ni uno.\n\n" +
        "Los árboles crecen torcidos hacia el sur, todos hacia el mismo lado, como si algo los llamara.\n\n" +
        "Encontré un cable enterrado entre las raíces. Sube por la colina, hacia el búnker. Todavía está tibio.",

        "EXPEDIENTE 7 — CLASIFICADO\n\n" +
        "Objetivo: estudiar la anomalía de marea del sector Alcyone. Cada ciclo de siete días el mar sube y la memoria de los sujetos expuestos al agua se degrada.\n\n" +
        "El transmisor del canal siete no debe apagarse. Mientras emita, la marea respeta la isla.\n\n" +
        "Si estás leyendo esto, el transmisor sigue encendido. Alguien lo mantiene.\n\n— Dra. L. Arce"
    };

    void Awake()
    {
        instancia = this;
    }

    public void Empezar()
    {
        StartCoroutine(Dialogo(new string[] {
            "Nico|¿Dónde... dónde estoy?",
            "Nico|El Gaviota... se hundió. ¿Dónde están todos?",
            "Nico|¿Bigotes? Menos mal, gato. Al menos estás tú.",
            "Nico|Tengo la garganta seca. Necesito agua... o algo de comer."
        }, false));
        StartCoroutine(Consejos());
    }

    IEnumerator Consejos()
    {
        yield return new WaitForSeconds(14f);
        Interfaz.instancia.Aviso("WASD para caminar  ·  Mouse para mirar  ·  Shift para correr");
        yield return new WaitForSeconds(5f);
        Interfaz.instancia.Aviso("Mira un objeto y pulsa E para usarlo.");
        yield return new WaitForSeconds(5f);
        Interfaz.instancia.Aviso("Pulsa Tab para fabricar herramientas.");
        yield return new WaitForSeconds(40f);
        Interfaz.instancia.Aviso("¿Perdido? Pulsa Q: Bigotes sabe dónde buscar.");
    }

    bool Cumplido(int p)
    {
        Inventario inv = Inventario.instancia;
        if (p == 0) return comio;
        if (p == 1) return vioBarco;
        if (p == 2) return diariosLeidos[0];
        if (p == 3) return inv.tieneHacha;
        if (p == 4) return inv.Cantidad("pieza_radio") >= 3 || inv.radioReparada;
        if (p == 5) return inv.radioReparada;
        if (p == 6) return Juego.instancia.refugio != null;
        if (p == 7) return mareaTerminada;
        if (p == 8) return finalHecho;
        return false;
    }

    string TextoObjetivo(int p)
    {
        Inventario inv = Inventario.instancia;
        if (p == 0) return "Busca algo de comer o beber.\n<size=20>Los cocos caen bajo las palmeras.</size>";
        if (p == 1) return "Revisa los restos del barco.\n<size=20>Está en la orilla, al oeste de la playa.</size>";
        if (p == 2) return "Busca algo útil entre los restos del barco.\n<size=20>Algo brilla en la arena.</size>";
        if (p == 3) return "Junta 3 ramas, 2 piedras y 2 de fibra.\nFabrica un hacha  [Tab].";
        if (p == 4) return "Encuentra las piezas de radio  (" + inv.Cantidad("pieza_radio") + "/3).\n<size=20>Una caja del barco, una caja en la playa del este\ny el campamento del farero, subiendo hacia la montaña.</size>";
        if (p == 5) return "Repara la radio  [Tab].";
        if (p == 6) return "Construye un refugio elevado  [Tab]\nantes de la noche del día 3.\n<size=20>Necesitas 8 de madera: tala palmeras con el hacha.</size>";
        if (p == 7)
        {
            if (mareaEnCurso || mareaBajando) return "¡Sobrevive a la Gran Marea!\n<size=20>Quédate en un lugar alto.</size>";
            return "Espera la Gran Marea en un lugar alto.\n<size=20>Llegará la noche del día 3.</size>";
        }
        if (p == 8) return "Sube al faro, en la cima de la montaña del norte.";
        return "";
    }

    void Update()
    {
        if (Juego.instancia.estado != Estado.Jugando)
        {
            return;
        }

        Vector3 pos = Jugador.instancia.transform.position;
        if (!vioBarco && Plano(pos, Isla.instancia.posBarco) < 16f)
        {
            vioBarco = true;
            StartCoroutine(Dialogo(new string[] { "Nico|El Gaviota... no queda nadie a bordo." }, false));
        }

        int antes = paso;
        while (paso < 9 && Cumplido(paso))
        {
            paso++;
        }
        if (paso != antes && paso > 0)
        {
            Interfaz.instancia.Aviso("<color=#9fe09f>Objetivo completado</color>");
            Sonidos.instancia.Fabricar();
        }
        Interfaz.instancia.Objetivo(TextoObjetivo(paso));

        RevisarMarea();
        RevisarFantasmas();

        if (paso == 8 && !finalHecho && Plano(pos, Isla.instancia.posFaro) < 14f)
        {
            finalHecho = true;
            Juego.instancia.EmpezarFinal();
        }
    }

    float Plano(Vector3 a, Vector3 b)
    {
        a.y = 0;
        b.y = 0;
        return Vector3.Distance(a, b);
    }

    public bool PuedeDormir()
    {
        Reloj r = Reloj.instancia;
        if (mareaEnCurso || mareaBajando)
        {
            return false;
        }
        if (r.dia == 3 && r.hora >= 16f)
        {
            return false;
        }
        return true;
    }

    void RevisarMarea()
    {
        Reloj r = Reloj.instancia;
        Mar mar = Mar.instancia;

        if (!retiradaAnunciada && r.dia == 3 && r.hora >= 8f)
        {
            retiradaAnunciada = true;
            mar.velocidad = 0.04f;
            mar.nivelObjetivo = -1.6f;
            Bigotes.instancia.nervioso = true;
            Interfaz.instancia.Aviso("El mar se está retirando de la orilla...");
            StartCoroutine(Dialogo(new string[] { "Nico|El agua... se está yendo. Eso no es normal.", "Nico|Bigotes está muy nervioso. Esta noche viene algo." }, false));
        }

        if (!mareaEnCurso && !mareaTerminada && !mareaBajando && (r.dia > 3 || (r.dia == 3 && r.hora >= 18.5f)))
        {
            mareaEnCurso = true;
            Bigotes.instancia.nervioso = true;
            mar.mareaFuerte = true;
            mar.velocidad = 0.09f;
            mar.nivelObjetivo = 5f;
            Sonidos.instancia.Trueno();
            Interfaz.instancia.Aviso("<color=#7fd4ff>¡LLEGA LA GRAN MAREA!</color>");
            StartCoroutine(Cinematica.instancia.Marea());
            if (Inventario.instancia.radioReparada)
            {
                StartCoroutine(Dialogo(new string[] { "Lía|¡Nico! ¡Ya viene! ¡Sube, sube ahora!" }, true));
            }
        }

        if (mareaEnCurso && (r.dia >= 5 || (r.dia == 4 && r.hora >= 2.5f && r.hora < 12f)))
        {
            mareaEnCurso = false;
            mareaBajando = true;
            MojarDiarios();
            mar.velocidad = 0.06f;
            mar.nivelObjetivo = 0f;
            Interfaz.instancia.Aviso("El agua empieza a bajar.");
        }

        if (mareaBajando && mar.nivel < 0.6f)
        {
            mareaBajando = false;
            mareaTerminada = true;
            mar.mareaFuerte = false;
            Bigotes.instancia.nervioso = false;
            Isla.instancia.Restos();
            Interfaz.instancia.Aviso("Sobreviviste a la Gran Marea. El mar dejó cosas en la playa.");
        }

        if (mareaTerminada && !habloDespuesDeMarea && Inventario.instancia.radioReparada && !hablando)
        {
            habloDespuesDeMarea = true;
            StartCoroutine(Dialogo(new string[] {
                "Lía|Nico... ¿sigues ahí?",
                "Nico|Sigo aquí. Bigotes también.",
                "Lía|Bien. Ahora ya sabes que no te mentí.",
                "Lía|Sube a la montaña del norte, al faro. Hay algo que tienes que ver.",
                "Lía|Lo dejaron ahí en 1974... antes de olvidarse de todo."
            }, true));
        }

        if (mareaEnCurso || mareaBajando)
        {
            revisarAgua = revisarAgua - Time.deltaTime;
            if (revisarAgua <= 0)
            {
                revisarAgua = 0.5f;
                Interactuable[] todos = FindObjectsByType<Interactuable>();
                foreach (Interactuable it in todos)
                {
                    bool suelto = it.tipo == "rama" || it.tipo == "piedra" || it.tipo == "coco";
                    if (suelto && it.transform.position.y < mar.nivel - 0.3f)
                    {
                        Destroy(it.gameObject);
                    }
                }
            }
        }
    }

    void RevisarFantasmas()
    {
        Reloj r = Reloj.instancia;
        if (r.dia < 2 || !r.EsDeNoche() || Ahogado.actual != null)
        {
            return;
        }
        proximoFantasma = proximoFantasma - Time.deltaTime;
        if (proximoFantasma > 0)
        {
            return;
        }
        proximoFantasma = Random.Range(60f, 130f);
        Vector3 j = Jugador.instancia.transform.position;
        for (int i = 0; i < 20; i++)
        {
            Vector3 p = Isla.instancia.PuntoDePlaya(Random.Range(0f, 360f), Mar.instancia.nivel + 0.4f);
            float d = Plano(p, j);
            if (d > 30f && d < 90f)
            {
                GameObject g = new GameObject("Ahogado");
                g.transform.position = p;
                g.AddComponent<Ahogado>();
                return;
            }
        }
    }

    public void LeerDiario(int numero)
    {
        diariosLeidos[numero] = true;
        Sonidos.instancia.Pagina();
        if (diariosMojados[numero])
        {
            Interfaz.instancia.AbrirDiario(titulos[numero] + "  (mojado)", Borrar(textos[numero], numero));
            return;
        }
        Interfaz.instancia.AbrirDiario(titulos[numero], textos[numero]);
    }

    string Borrar(string texto, int semilla)
    {
        Random.State antes = Random.state;
        Random.InitState(semilla * 77 + 5);
        string[] palabras = texto.Split(' ');
        string salida = "";
        for (int i = 0; i < palabras.Length; i++)
        {
            string p = palabras[i];
            if (Random.value < 0.55f && !p.Contains("\n"))
            {
                p = "<color=#9a8f7a>" + new string('~', Mathf.Max(2, p.Length)) + "</color>";
            }
            salida = salida + p + " ";
        }
        Random.state = antes;
        return salida + "\n\n<i>El agua borró casi todo. Debiste leerlo antes de la marea.</i>";
    }

    public void MojarDiarios()
    {
        int mojados = 0;
        foreach (Interactuable it in FindObjectsByType<Interactuable>(FindObjectsSortMode.None))
        {
            if (it.tipo != "diario" || it.numero < 0 || it.numero >= diariosMojados.Length)
            {
                continue;
            }
            if (!diariosLeidos[it.numero] && it.transform.position.y < Mar.instancia.nivel + 1.5f)
            {
                diariosMojados[it.numero] = true;
                mojados++;
            }
        }
        if (mojados > 0)
        {
            Interfaz.instancia.Aviso("La marea alcanzó " + mojados + " página(s) que no leíste. Lo que toca el agua, se olvida.");
        }
    }

    public void AlRepararRadio()
    {
        Interfaz.instancia.CerrarFabricar();
        string[] lineas = {
            "Nico|Vamos... que funcione.",
            "Lía|...¿hola? ¿Alguien me escucha? Canal siete...",
            "Nico|¡Sí! ¡Te escucho! Me llamo Nico. Naufragué en la playa del sur.",
            "Lía|Nico... Yo soy Lía. Estoy al otro lado de la isla. No puedo llegar hasta ti.",
            "Lía|Escúchame bien: la marea grande viene cada siete días. Pero esta vez se adelantó.",
            "Lía|Será la noche del tercer día. Construye arriba, lejos de la arena.",
            "Lía|Lo que toca el agua... se olvida.",
            "Nico|¿Qué significa eso?",
            "Lía|Te llamaré cuando baje el agua. Y Nico... cuida al gato.",
            "Nico|...¿Cómo sabe que tengo un gato?"
        };
        StartCoroutine(Dialogo(lineas, true));
    }

    public IEnumerator Dialogo(string[] lineas, bool porRadio)
    {
        while (hablando)
        {
            yield return null;
        }
        hablando = true;
        foreach (string linea in lineas)
        {
            string[] partes = linea.Split('|');
            string quien = partes[0];
            string texto = partes[1];
            bool esRadio = porRadio && quien == "Lía";
            Sonidos.instancia.radioEncendida = esRadio;
            float duracion = 2.2f + texto.Length * 0.05f;
            Interfaz.instancia.Subtitulo(quien, texto, duracion);
            yield return new WaitForSeconds(duracion + 0.3f);
        }
        Sonidos.instancia.radioEncendida = false;
        hablando = false;
    }

    public IEnumerator DialogoFinal()
    {
        yield return Dialogo(new string[] {
            "Lía|Lo lograste. Mira el faro, Nico.",
            "Nico|Está encendido... pero nadie lo prendió.",
            "Lía|Nadie se va de esta isla sin que ella lo sepa.",
            "Lía|Mañana te diré quién soy. Por ahora... descansa."
        }, true);
    }
}
