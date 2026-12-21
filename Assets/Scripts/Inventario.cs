using System.Collections.Generic;
using UnityEngine;

public class Receta
{
    public string id;
    public string nombre;
    public string[] ingredientes;
    public int[] cantidades;

    public Receta(string id, string nombre, string[] ingredientes, int[] cantidades)
    {
        this.id = id;
        this.nombre = nombre;
        this.ingredientes = ingredientes;
        this.cantidades = cantidades;
    }
}

public class Inventario : MonoBehaviour
{
    public static Inventario instancia;

    public Dictionary<string, int> cosas = new Dictionary<string, int>();
    public List<Receta> recetas = new List<Receta>();
    public bool tieneHacha;
    public bool tieneAntorcha;
    public bool radioReparada;

    void Awake()
    {
        instancia = this;
        recetas.Add(new Receta("hacha", "Hacha", new string[] { "rama", "piedra", "fibra" }, new int[] { 3, 2, 2 }));
        recetas.Add(new Receta("antorcha", "Antorcha", new string[] { "rama", "fibra" }, new int[] { 1, 2 }));
        recetas.Add(new Receta("fogata", "Fogata", new string[] { "rama", "piedra" }, new int[] { 4, 4 }));
        recetas.Add(new Receta("refugio", "Refugio elevado", new string[] { "madera", "fibra", "rama" }, new int[] { 8, 6, 4 }));
        recetas.Add(new Receta("radio", "Reparar la radio", new string[] { "pieza_radio", "fibra" }, new int[] { 3, 1 }));
    }

    public static string Nombre(string id)
    {
        if (id == "rama") return "Ramas";
        if (id == "piedra") return "Piedras";
        if (id == "fibra") return "Fibra";
        if (id == "madera") return "Madera";
        if (id == "pieza_radio") return "Piezas de radio";
        if (id == "hacha") return "Hacha";
        if (id == "antorcha") return "Antorcha";
        if (id == "radio") return "Radio";
        return id;
    }

    public int Cantidad(string id)
    {
        if (cosas.ContainsKey(id))
        {
            return cosas[id];
        }
        return 0;
    }

    public void Agregar(string id, int cantidad)
    {
        cosas[id] = Cantidad(id) + cantidad;
        Interfaz.instancia.Aviso("+" + cantidad + " " + Nombre(id) + "   (" + Cantidad(id) + ")");
    }

    public bool PuedeFabricar(Receta r)
    {
        for (int i = 0; i < r.ingredientes.Length; i++)
        {
            if (Cantidad(r.ingredientes[i]) < r.cantidades[i])
            {
                return false;
            }
        }
        return true;
    }

    public bool YaLoTiene(Receta r)
    {
        if (r.id == "hacha") return tieneHacha;
        if (r.id == "antorcha") return tieneAntorcha;
        if (r.id == "radio") return radioReparada;
        if (r.id == "refugio") return Juego.instancia.refugio != null;
        return false;
    }

    public void Fabricar(Receta r)
    {
        if (YaLoTiene(r))
        {
            Interfaz.instancia.Aviso("Ya tienes eso.");
            return;
        }
        if (!PuedeFabricar(r))
        {
            Interfaz.instancia.Aviso("Te faltan materiales.");
            return;
        }

        Transform j = Jugador.instancia.transform;
        float distancia = 3f;
        if (r.id == "refugio")
        {
            distancia = 11f;
        }
        Vector3 frente = j.position + j.forward * distancia;
        float h = Isla.instancia.Altura(frente.x, frente.z);
        if ((r.id == "fogata" || r.id == "refugio") && h < Mar.instancia.nivel + 0.2f)
        {
            Interfaz.instancia.Aviso("No puedes construir en el agua.");
            return;
        }

        for (int i = 0; i < r.ingredientes.Length; i++)
        {
            cosas[r.ingredientes[i]] = Cantidad(r.ingredientes[i]) - r.cantidades[i];
        }
        Sonidos.instancia.Fabricar();

        if (r.id == "hacha")
        {
            tieneHacha = true;
            Interfaz.instancia.Aviso("Fabricaste un hacha. Clic izquierdo para talar palmeras.");
        }
        else if (r.id == "antorcha")
        {
            tieneAntorcha = true;
            Interfaz.instancia.Aviso("Fabricaste una antorcha. Pulsa F para encenderla.");
        }
        else if (r.id == "fogata")
        {
            CrearFogata(new Vector3(frente.x, h, frente.z));
            Interfaz.instancia.Aviso("Encendiste una fogata.");
        }
        else if (r.id == "refugio")
        {
            Vector3 adelante = j.forward;
            adelante.y = 0;
            CrearRefugio(new Vector3(frente.x, h, frente.z), Quaternion.LookRotation(adelante.normalized));
            Interfaz.instancia.Aviso("Construiste un refugio elevado. Sube por la rampa.");
        }
        else if (r.id == "radio")
        {
            radioReparada = true;
            Historia.instancia.AlRepararRadio();
        }
    }

    public void CrearFogata(Vector3 pos)
    {
        GameObject f = new GameObject("Fogata");
        f.transform.position = pos;
        f.AddComponent<Fogata>();
        SphereCollider c = f.AddComponent<SphereCollider>();
        c.radius = 0.9f;
        c.center = new Vector3(0, 0.4f, 0);
        c.isTrigger = true;
        Interactuable it = f.AddComponent<Interactuable>();
        it.tipo = "fogata";
        it.texto = "Calentarte junto al fuego";
    }

    public void CrearRefugio(Vector3 pos, Quaternion rot)
    {
        GameObject r = new GameObject("Refugio");
        r.transform.position = pos;
        r.transform.rotation = rot;
        Color madera = new Color(0.58f, 0.42f, 0.26f);
        Color oscura = new Color(0.42f, 0.3f, 0.19f);
        Color hojas = new Color(0.4f, 0.52f, 0.24f);
        float alto = 5.5f;

        GameObject piso = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(0, alto, 0), new Vector3(4.2f, 0.3f, 4.2f), madera);
        piso.AddComponent<BoxCollider>();
        for (int i = 0; i < 4; i++)
        {
            float x = (i % 2 == 0) ? -1.9f : 1.9f;
            float z = (i < 2) ? -1.9f : 1.9f;
            GameObject poste = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(x, (alto - 2f) / 2f, z), new Vector3(0.3f, alto + 2f, 0.3f), oscura);
            poste.AddComponent<BoxCollider>();
            Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(x, alto + 1.4f, z), new Vector3(0.18f, 2.6f, 0.18f), oscura);
        }
        GameObject baranda1 = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(0, alto + 0.7f, 2.05f), new Vector3(4.2f, 0.1f, 0.1f), oscura);
        baranda1.AddComponent<BoxCollider>().size = new Vector3(1f, 12f, 1f);
        GameObject baranda2 = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(2.05f, alto + 0.7f, 0), new Vector3(0.1f, 0.1f, 4.2f), oscura);
        baranda2.AddComponent<BoxCollider>().size = new Vector3(1f, 12f, 1f);
        GameObject baranda3 = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(-2.05f, alto + 0.7f, 0), new Vector3(0.1f, 0.1f, 4.2f), oscura);
        baranda3.AddComponent<BoxCollider>().size = new Vector3(1f, 12f, 1f);

        GameObject techo1 = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(0, alto + 2.9f, -1.05f), new Vector3(4.8f, 0.12f, 2.6f), hojas);
        techo1.transform.localRotation = Quaternion.Euler(-28f, 0, 0);
        GameObject techo2 = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(0, alto + 2.9f, 1.05f), new Vector3(4.8f, 0.12f, 2.6f), hojas);
        techo2.transform.localRotation = Quaternion.Euler(28f, 0, 0);

        float largoZ = 7.2f;
        float largo = Mathf.Sqrt(largoZ * largoZ + alto * alto);
        float angulo = Mathf.Atan2(alto, largoZ) * Mathf.Rad2Deg;
        GameObject rampa = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(0, alto / 2f, -2f - largoZ / 2f), new Vector3(1.5f, 0.2f, largo), madera);
        rampa.transform.localRotation = Quaternion.Euler(-angulo, 0, 0);
        rampa.AddComponent<BoxCollider>();

        GameObject cama = Formas.Pieza(PrimitiveType.Cube, r.transform, new Vector3(0, alto + 0.17f, 0.8f), new Vector3(1.4f, 0.04f, 2f), new Color(0.65f, 0.58f, 0.42f));
        GameObject saco = Modelos.Crear("Supervivencia/bedroll", r.transform, r.transform.TransformPoint(new Vector3(0, alto + 0.15f, 0.8f)), 0.25f, 0f);
        if (saco != null)
        {
            saco.transform.localRotation = Quaternion.Euler(0, 90f, 0);
        }
        BoxCollider cc = cama.AddComponent<BoxCollider>();
        cc.isTrigger = true;
        cc.size = new Vector3(1f, 6f, 1f);
        Interactuable it = cama.AddComponent<Interactuable>();
        it.tipo = "refugio";
        it.texto = "Dormir hasta el amanecer";

        Formas.PiezaBrillante(PrimitiveType.Cube, r.transform, new Vector3(1.6f, alto + 2f, -1.6f), new Vector3(0.2f, 0.3f, 0.2f), new Color(2f, 1.4f, 0.6f));
        GameObject l = new GameObject("Farol");
        l.transform.SetParent(r.transform, false);
        l.transform.localPosition = new Vector3(1.6f, alto + 1.7f, -1.6f);
        Light luz = l.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 9f;
        Grafica.Puntual(luz, 160f);
        luz.color = new Color(1f, 0.75f, 0.45f);

        Juego.instancia.refugio = r.transform;
    }
}
