using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class Zonas : MonoBehaviour
{
    public static Zonas instancia;
    public Vector3 posRuinas;
    public Vector3 posSelva;
    public Vector3 posManglar;
    public List<Transform> secretos = new List<Transform>();

    Isla isla;
    Transform cosas;
    Light luzAntena;

    void Awake()
    {
        instancia = this;
    }

    public void Crear(Isla i, Transform padre)
    {
        isla = i;
        cosas = padre;
        float e = isla.escala;
        posSelva = isla.BuscarPlano(-40f * e, -105f * e, 40f, 6f);
        posRuinas = isla.BuscarPlano(15f * e, -70f * e, 30f, 9f);
        posManglar = isla.Suelo(-212f * e, 50f * e);
        CrearSelvaProfunda();
        CrearRuinas();
        CrearManglar();
        MejorarCuevas();
    }

    Material Mat(string nombre)
    {
        return Resources.Load<Material>(nombre);
    }

    Vector3 Cerca(Vector3 centro, float radio)
    {
        Vector2 r = Random.insideUnitCircle * radio;
        return isla.Suelo(centro.x + r.x, centro.z + r.y);
    }

    void CrearSelvaProfunda()
    {
        GameObject zona = new GameObject("SelvaProfunda");
        zona.transform.SetParent(cosas);
        zona.transform.position = posSelva;
        string[] arboles = { "Arboles/island_tree_01", "Arboles/island_tree_02", "Arboles/island_tree_03", "Arboles/tree_small_02" };
        for (int k = 0; k < 55; k++)
        {
            Vector3 p = Cerca(posSelva, 48f);
            if (isla.DistanciaRioMundo(p.x, p.z) < 8f || p.y < 2f)
            {
                continue;
            }
            string elegido = arboles[Random.Range(0, arboles.Length)];
            float alto = elegido.Contains("small") ? Random.Range(5f, 8f) : Random.Range(12f, 19f);
            GameObject a = Modelos.Crear(elegido, zona.transform, p - Vector3.up * 0.3f, alto, Random.Range(0f, 360f));
            if (a == null)
            {
                continue;
            }
            a.name = "arbol selva profunda";
            CapsuleCollider c = a.AddComponent<CapsuleCollider>();
            c.radius = 0.35f / Mathf.Max(0.01f, a.transform.localScale.x);
            c.height = 4f / Mathf.Max(0.01f, a.transform.localScale.y);
            c.center = new Vector3(0, c.height / 2f, 0);
        }
        string[] suelo = { "Vegetacion/fern_02", "Vegetacion/shrub_02", "Vegetacion/calathea_orbifolia_01", "Vegetacion/shrub_04", "Vegetacion/anthurium_botany_01", "Vegetacion/root_cluster_01", "Vegetacion/fern_02" };
        for (int k = 0; k < 170; k++)
        {
            Vector3 p = Cerca(posSelva, 50f);
            if (isla.DistanciaRioMundo(p.x, p.z) < 7f || p.y < 2f)
            {
                continue;
            }
            string elegido = suelo[Random.Range(0, suelo.Length)];
            float alto = elegido.Contains("root") ? Random.Range(0.8f, 1.6f) : (elegido.Contains("moss") ? 0.25f : Random.Range(0.6f, 1.5f));
            GameObject g = Modelos.Crear(elegido, zona.transform, p - Vector3.up * 0.05f, alto, Random.Range(0f, 360f));
            if (g != null)
            {
                Modelos.SinSombras(g);
            }
        }
        for (int k = 0; k < 9; k++)
        {
            Vector3 p = Cerca(posSelva, 40f);
            GameObject tronco = Modelos.Crear("Vegetacion/dead_tree_trunk", zona.transform, p - Vector3.up * 0.2f, Random.Range(0.8f, 1.3f), Random.Range(0f, 360f));
            if (tronco != null)
            {
                Modelos.ColisionConvexa(tronco);
            }
        }

        GameObject niebla = new GameObject("NieblaSelva");
        niebla.transform.SetParent(zona.transform);
        niebla.transform.position = posSelva + Vector3.up * 6f;
        LocalVolumetricFog f = niebla.AddComponent<LocalVolumetricFog>();
        LocalVolumetricFogArtistParameters par = f.parameters;
        par.albedo = new Color(0.72f, 0.8f, 0.68f);
        par.meanFreePath = 28f;
        par.size = new Vector3(110f, 16f, 110f);
        f.parameters = par;

        Vector3 pd = Cerca(posSelva, 12f);
        isla.CrearDiario(pd, 4, false);
    }

    void Pieza(Transform padre, Vector3 local, Vector3 tam, Material m, float giro)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.transform.SetParent(padre, false);
        g.transform.localPosition = local;
        g.transform.localRotation = Quaternion.Euler(0, giro, 0);
        g.transform.localScale = tam;
        if (m != null)
        {
            g.GetComponent<Renderer>().sharedMaterial = m;
        }
        Tiling(g, tam);
    }

    void Tiling(GameObject g, Vector3 tam)
    {
        MeshFilter mf = g.GetComponent<MeshFilter>();
        Mesh malla = Object.Instantiate(mf.sharedMesh);
        Vector3[] v = malla.vertices;
        Vector3[] n = malla.normals;
        Vector2[] uv = new Vector2[v.Length];
        for (int i = 0; i < v.Length; i++)
        {
            Vector3 p = Vector3.Scale(v[i], tam);
            Vector3 a = new Vector3(Mathf.Abs(n[i].x), Mathf.Abs(n[i].y), Mathf.Abs(n[i].z));
            if (a.x > a.y && a.x > a.z)
            {
                uv[i] = new Vector2(p.z, p.y) / 2f;
            }
            else if (a.y > a.z)
            {
                uv[i] = new Vector2(p.x, p.z) / 2f;
            }
            else
            {
                uv[i] = new Vector2(p.x, p.y) / 2f;
            }
        }
        malla.uv = uv;
        mf.sharedMesh = malla;
    }

    void CrearRuinas()
    {
        GameObject r = new GameObject("RuinasAlcyone");
        r.transform.SetParent(cosas);
        Vector3 haciaCentro = -new Vector3(posRuinas.x, 0, posRuinas.z).normalized;
        float minimo = 999f;
        for (int k = 0; k < 8; k++)
        {
            float ang = k * Mathf.PI / 4f;
            minimo = Mathf.Min(minimo, isla.AlturaReal(posRuinas.x + Mathf.Cos(ang) * 5f, posRuinas.z + Mathf.Sin(ang) * 5f));
        }
        r.transform.position = new Vector3(posRuinas.x, minimo - 0.6f, posRuinas.z);
        r.transform.rotation = Quaternion.LookRotation(haciaCentro);
        Transform t = r.transform;
        Material muro = Mat("Faro/Mat_concrete_moss");
        Material piso = Mat("Faro/Mat_concrete_floor_damaged_01");
        Material oxido = Mat("Faro/Mat_rusty_painted_metal");

        if (muro != null)
        {
            muro = new Material(muro);
            muro.SetColor("_BaseColor", new Color(0.42f, 0.46f, 0.38f));
        }
        Material pared = piso != null ? piso : muro;
        Pieza(t, new Vector3(0, 0.1f, 0), new Vector3(9f, 0.2f, 7f), piso, 0);
        Pieza(t, new Vector3(-4.35f, 1.6f, 0), new Vector3(0.3f, 3.2f, 7f), pared, 0);
        Pieza(t, new Vector3(4.35f, 1.0f, -1.2f), new Vector3(0.3f, 2.0f, 4.6f), pared, 0);
        Pieza(t, new Vector3(4.35f, 2.6f, -2.4f), new Vector3(0.3f, 1.2f, 2.2f), pared, 0);
        Pieza(t, new Vector3(-1.6f, 1.6f, -3.35f), new Vector3(5.8f, 3.2f, 0.3f), pared, 0);
        Pieza(t, new Vector3(3.4f, 1.6f, -3.35f), new Vector3(2.2f, 3.2f, 0.3f), pared, 0);
        Pieza(t, new Vector3(1.7f, 0.55f, -3.35f), new Vector3(1.2f, 1.1f, 0.3f), pared, 0);
        Pieza(t, new Vector3(1.7f, 2.85f, -3.35f), new Vector3(1.2f, 0.7f, 0.3f), pared, 0);
        Pieza(t, new Vector3(-2.9f, 1.6f, 3.35f), new Vector3(3.2f, 3.2f, 0.3f), pared, 0);
        Pieza(t, new Vector3(2.9f, 1.2f, 3.35f), new Vector3(3.2f, 2.4f, 0.3f), pared, 0);
        Pieza(t, new Vector3(-0.9f, 2.75f, 3.35f), new Vector3(0.8f, 0.9f, 0.3f), pared, 0);
        Pieza(t, new Vector3(-2.3f, 3.35f, -0.3f), new Vector3(5.0f, 0.4f, 7.0f), muro, 0);
        Pieza(t, new Vector3(3.0f, 3.25f, -2.3f), new Vector3(3.4f, 0.4f, 3.0f), muro, 0);
        GameObject losa = GameObject.CreatePrimitive(PrimitiveType.Cube);
        losa.name = "LosaCaida";
        losa.transform.SetParent(t, false);
        losa.transform.localPosition = new Vector3(2.4f, 1.7f, 1.4f);
        losa.transform.localRotation = Quaternion.Euler(18f, 8f, -34f);
        losa.transform.localScale = new Vector3(3.6f, 0.35f, 3.4f);
        if (muro != null)
        {
            losa.GetComponent<Renderer>().sharedMaterial = muro;
        }
        Tiling(losa, losa.transform.localScale);
        for (int k = 0; k < 9; k++)
        {
            GameObject cascote = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cascote.transform.SetParent(t, false);
            float tam = Random.Range(0.2f, 0.7f);
            cascote.transform.localPosition = new Vector3(Random.Range(1.5f, 5.5f), tam * 0.3f, Random.Range(0f, 4.5f));
            cascote.transform.localRotation = Quaternion.Euler(Random.Range(0f, 40f), Random.Range(0f, 360f), Random.Range(0f, 40f));
            cascote.transform.localScale = new Vector3(tam, tam * 0.6f, tam * 0.8f);
            if (pared != null)
            {
                cascote.GetComponent<Renderer>().sharedMaterial = pared;
            }
            Tiling(cascote, cascote.transform.localScale);
        }
        for (int k = 0; k < 6; k++)
        {
            GameObject varilla = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.Destroy(varilla.GetComponent<Collider>());
            varilla.transform.SetParent(t, false);
            varilla.transform.localPosition = new Vector3(0.2f + k * 0.18f, 3.45f, 0.5f + Random.Range(-0.3f, 0.3f));
            varilla.transform.localRotation = Quaternion.Euler(Random.Range(50f, 80f), Random.Range(-20f, 20f), 0);
            varilla.transform.localScale = new Vector3(0.025f, Random.Range(0.3f, 0.6f), 0.025f);
            if (oxido != null)
            {
                varilla.GetComponent<Renderer>().sharedMaterial = oxido;
            }
        }
        Pieza(t, new Vector3(0.9f, 1.15f, 3.7f), new Vector3(0.12f, 2.3f, 1.4f), oxido, 38f);
        Pieza(t, new Vector3(0, 0.45f, -2.6f), new Vector3(2.4f, 0.9f, 0.9f), oxido, 0);

        GameObject radio = Modelos.Crear("Vegetacion/vintage_radio_transceiver", t, t.TransformPoint(new Vector3(-0.5f, 0.9f, -2.6f)), 0.35f, 0);
        if (radio != null)
        {
            radio.transform.rotation = t.rotation * Quaternion.Euler(0, 180f, 0);
        }
        Modelos.Crear("Vegetacion/old_military_crate", t, t.TransformPoint(new Vector3(-3.2f, 0.2f, -2.2f)), 0.55f, 15f);
        Modelos.Crear("Vegetacion/old_military_crate", t, t.TransformPoint(new Vector3(-3.3f, 0.75f, -2.3f)), 0.5f, -10f);
        Modelos.Crear("Vegetacion/metal_jerrycan", t, t.TransformPoint(new Vector3(3.4f, 0.2f, -2.5f)), 0.5f, 40f);
        Modelos.Crear("Vegetacion/wooden_lantern_01", t, t.TransformPoint(new Vector3(1.0f, 0.9f, -2.5f)), 0.35f, 0f);

        for (int k = 0; k < 4; k++)
        {
            float x = (k % 2 == 0 ? -1f : 1f) * 0.6f;
            float z = (k < 2 ? -1f : 1f) * 0.6f;
            GameObject pata = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pata.transform.SetParent(t, false);
            pata.transform.localPosition = new Vector3(6.5f + x, 6.5f, -1f + z);
            pata.transform.localScale = new Vector3(0.12f, 6.5f, 0.12f);
            pata.transform.localRotation = Quaternion.Euler(-x * 3f, 0, z * 3f);
            if (oxido != null)
            {
                pata.GetComponent<Renderer>().sharedMaterial = oxido;
            }
        }
        for (int k = 0; k < 7; k++)
        {
            GameObject barra = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barra.transform.SetParent(t, false);
            barra.transform.localPosition = new Vector3(6.5f, 1.5f + k * 1.7f, -1f);
            barra.transform.localScale = new Vector3(1.3f - k * 0.04f, 0.06f, 1.3f - k * 0.04f);
            if (oxido != null)
            {
                barra.GetComponent<Renderer>().sharedMaterial = oxido;
            }
        }
        GameObject foco = new GameObject("LuzAntena");
        foco.transform.SetParent(t, false);
        foco.transform.localPosition = new Vector3(6.5f, 13.2f, -1f);
        GameObject bombilla = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bombilla.transform.SetParent(foco.transform, false);
        bombilla.transform.localScale = Vector3.one * 0.25f;
        Object.Destroy(bombilla.GetComponent<Collider>());
        bombilla.GetComponent<Renderer>().sharedMaterial = Materiales.Brillante(new Color(3f, 0.2f, 0.1f));
        luzAntena = foco.AddComponent<Light>();
        luzAntena.type = LightType.Point;
        luzAntena.color = new Color(1f, 0.15f, 0.08f);
        luzAntena.range = 25f;
        Grafica.Puntual(luzAntena, 200f);

        GameObject dentro = new GameObject("LuzBunker");
        dentro.transform.SetParent(t, false);
        dentro.transform.localPosition = new Vector3(0.9f, 2.4f, -2.2f);
        Light ld = dentro.AddComponent<Light>();
        ld.type = LightType.Point;
        ld.color = new Color(1f, 0.7f, 0.4f);
        ld.range = 8f;
        Grafica.Puntual(ld, 60f);

        isla.CrearDiario(t.TransformPoint(new Vector3(0.4f, 0.92f, -2.5f)), 5, false);
        Transform marca = new GameObject("SecretoRuinas").transform;
        marca.SetParent(t, false);
        marca.localPosition = new Vector3(0, 0.3f, 1.5f);
        secretos.Add(marca);

        for (int k = 0; k < 16; k++)
        {
            Vector3 p = Cerca(posRuinas, 14f);
            GameObject g = Modelos.Crear(k % 3 == 0 ? "Vegetacion/root_cluster_01" : "Vegetacion/fern_02", t, p - Vector3.up * 0.05f, Random.Range(0.6f, 1.3f), Random.Range(0f, 360f));
            if (g != null)
            {
                Modelos.SinSombras(g);
            }
        }
    }

    void CrearManglar()
    {
        GameObject zona = new GameObject("Manglar");
        zona.transform.SetParent(cosas);
        for (int k = 0; k < 40; k++)
        {
            Vector3 p = Cerca(posManglar, 26f);
            if (p.y > 2.2f)
            {
                continue;
            }
            GameObject g = Modelos.Crear("Vegetacion/root_cluster_01", zona.transform, p - Vector3.up * 0.15f, Random.Range(1.2f, 2.6f), Random.Range(0f, 360f));
            if (g != null)
            {
                g.name = "raices manglar";
            }
            if (k % 3 == 0)
            {
                Modelos.Crear("Vegetacion/pachira_aquatica_01", zona.transform, p - Vector3.up * 0.2f, Random.Range(3f, 5f), Random.Range(0f, 360f));
            }
        }
    }

    void MejorarCuevas()
    {
        Material brillo = Materiales.Brillante(new Color(0.2f, 1.6f, 1.8f));
        foreach (Transform c in cosas)
        {
            if (c.name != "Cueva")
            {
                continue;
            }
            Bounds b = Modelos.Limites(c.gameObject);
            for (int k = 0; k < 140; k++)
            {
                Vector3 desde = b.center + new Vector3(Random.Range(-b.extents.x, b.extents.x) * 0.7f, 0, Random.Range(-b.extents.z, b.extents.z) * 0.7f);
                RaycastHit hit;
                if (Physics.Raycast(desde, Vector3.up, out hit, b.extents.y * 2f))
                {
                    GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.Destroy(g.GetComponent<Collider>());
                    g.transform.SetParent(c, true);
                    g.transform.position = hit.point - Vector3.up * Random.Range(0.02f, 0.25f);
                    g.transform.localScale = Vector3.one * Random.Range(0.025f, 0.05f);
                    Renderer r = g.GetComponent<Renderer>();
                    r.sharedMaterial = brillo;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            Transform marca = new GameObject("SecretoCueva").transform;
            marca.SetParent(c, false);
            marca.position = b.center;
            secretos.Add(marca);
        }
    }

    HashSet<Transform> visitados = new HashSet<Transform>();

    public bool Visitado(Transform t)
    {
        return visitados.Contains(t);
    }

    void Update()
    {
        if (Jugador.instancia != null)
        {
            foreach (Transform s in secretos)
            {
                if (!visitados.Contains(s) && Vector3.Distance(s.position, Jugador.instancia.transform.position) < 6f)
                {
                    visitados.Add(s);
                }
            }
        }
        if (luzAntena != null)
        {
            bool encendida = Mathf.Repeat(Time.time, 2.2f) < 0.35f;
            luzAntena.enabled = encendida;
        }
    }
}
