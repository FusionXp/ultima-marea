using System.Collections.Generic;
using UnityEngine;

public class Isla : MonoBehaviour
{
    public static Isla instancia;

    public float radio = 275f;
    public float escala = 1.45f;
    TerrainData datosTerreno;
    TerrainCollider colTerreno;
    float bajoTerreno;
    float tamTerreno;
    Vector2[] rio = { new Vector2(-55f, 15f), new Vector2(-80f, 32f), new Vector2(-108f, 38f), new Vector2(-135f, 30f), new Vector2(-160f, 40f), new Vector2(-190f, 48f), new Vector2(-225f, 52f) };
    public Vector3 posInicio;
    public Vector3 posBarco;
    public Vector3 posCaja;
    public Vector3 posCampamento;
    public Vector3 posManantial;
    public Vector3 posFaro;
    public Transform faro;
    public GameObject lamparaFaro;

    public List<Interactuable> arbustos = new List<Interactuable>();
    List<Vector3> lugaresPalmas = new List<Vector3>();
    Transform cosas;
    Mesh[] rocas = new Mesh[4];

    Color colorArena = new Color(0.93f, 0.83f, 0.6f);
    Color colorPasto = new Color(0.36f, 0.6f, 0.24f);
    Color colorPasto2 = new Color(0.45f, 0.66f, 0.27f);
    Color colorRoca = new Color(0.52f, 0.5f, 0.47f);
    Color colorMadera = new Color(0.47f, 0.33f, 0.21f);

    void Awake()
    {
        instancia = this;
    }

    public static Vector2 centroLago = new Vector2(-55f, 15f);
    float nivelLago = -999f;

    public float RadioLago(float angulo)
    {
        return 8.5f + (Mathf.PerlinNoise(Mathf.Cos(angulo) * 1.3f + 7f, Mathf.Sin(angulo) * 1.3f + 3f) - 0.5f) * 6f;
    }

    public float NivelLago()
    {
        if (nivelLago < -900f)
        {
            float suma = 0f;
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                suma = suma + AlturaBase((centroLago.x + Mathf.Cos(a) * 12f) * escala, (centroLago.y + Mathf.Sin(a) * 12f) * escala);
            }
            nivelLago = suma / 8f - 0.25f;
        }
        return nivelLago;
    }

    public Vector3 CentroLagoMundo()
    {
        return new Vector3(centroLago.x * escala, NivelLago(), centroLago.y * escala);
    }

    public float Altura(float x, float z)
    {
        float h = AlturaBase(x, z);
        float lx = x / escala - centroLago.x;
        float lz = z / escala - centroLago.y;
        float d = Mathf.Sqrt(lx * lx + lz * lz);
        if (d < 26f)
        {
            float rLago = RadioLago(Mathf.Atan2(lz, lx));
            float agua = NivelLago();
            float orilla = agua + 0.35f + (Mathf.PerlinNoise(x * 0.3f, z * 0.3f) - 0.5f) * 0.25f;
            float k = d / rLago;
            float cuenca = orilla - 2.4f * Mathf.Max(0f, 1f - k * k) * Mathf.Max(0f, 1f - k * k * 0.2f);
            float plano = Mathf.Lerp(orilla, h, Mathf.SmoothStep(0f, 1f, (d - rLago) / (26f - rLago)));
            h = d < rLago ? cuenca : plano;
        }
        return h;
    }

    float AlturaBase(float x, float z)
    {
        float xo = x;
        float zo = z;
        x = x / escala;
        z = z / escala;
        float r = Mathf.Sqrt(x * x + z * z) / 190f;
        float tierra = Mathf.Clamp01(1f - r);
        float h = Mathf.Lerp(-7f, 3.5f, Mathf.SmoothStep(0f, 1f, tierra / 0.3f));

        float angulo = Mathf.Atan2(z, x) * Mathf.Rad2Deg;
        float difAng = Mathf.Abs(Mathf.DeltaAngle(angulo, 110f));
        float acantilado = 1f - Mathf.SmoothStep(0f, 1f, (difAng - 30f) / 25f);
        if (acantilado > 0f)
        {
            float borde = Mathf.PerlinNoise(x * 0.05f, z * 0.05f) * 0.02f;
            float pared = Mathf.Lerp(-11f, 13f, Mathf.SmoothStep(0f, 1f, (tierra - 0.012f - borde) / 0.022f));
            pared = pared + Mathf.Clamp01((tierra - 0.04f) / 0.2f) * 3f;
            h = Mathf.Lerp(h, pared, acantilado);
        }

        float colinas = (Mathf.PerlinNoise(x * 0.012f + 31f, z * 0.012f + 17f) - 0.35f) * 12f;
        if (colinas < 0)
        {
            colinas = 0;
        }
        h = h + colinas * Mathf.SmoothStep(0f, 1f, (tierra - 0.15f) / 0.35f);

        float dx = x - 50f;
        float dz = z - 70f;
        h = h + 26f * Mathf.Exp(-(dx * dx + dz * dz) / (2f * 32f * 32f)) * Mathf.Clamp01(tierra * 3f);

        float rx = x + 75f;
        float rz = z + 55f;
        float zonaRoca = Mathf.Clamp01(1f - Mathf.Sqrt(rx * rx + rz * rz) / 75f) * Mathf.Clamp01(tierra * 3f);
        if (zonaRoca > 0f)
        {
            float cresta = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.025f + 3f, z * 0.025f + 9f) * 2f - 1f);
            cresta = cresta * cresta * cresta;
            float extra = zonaRoca * (cresta * 18f + Mathf.PerlinNoise(x * 0.07f, z * 0.07f) * 5f);
            float paso = 3.2f;
            float alto = h + extra;
            float escalon = Mathf.Floor(alto / paso) * paso + paso * Mathf.SmoothStep(0.65f, 1f, (alto % paso) / paso);
            h = Mathf.Lerp(alto, escalon, zonaRoca * 0.8f);
        }

        float dRio = DistanciaRio(x, z);
        float cercaDelRio = 0f;
        if (dRio < 20f && h > -2f)
        {
            float fondo = AlturaFondoRio(x, z);
            float agua = fondo + 0.9f;
            float orilla = Mathf.Max(h, agua + 0.5f);
            float ancho = Mathf.Clamp(3f + (orilla - agua) * 1.2f, 3f, 11f);
            float banco = Mathf.SmoothStep(0f, 1f, (dRio - 2.0f) / ancho);
            float cauce = Mathf.Lerp(fondo, orilla, banco);
            cercaDelRio = 1f - Mathf.SmoothStep(0f, 1f, (dRio - (2.5f + ancho)) / 5f);
            h = Mathf.Lerp(h, cauce, cercaDelRio);
        }

        h = h + (Mathf.PerlinNoise(xo * 0.08f, zo * 0.08f) - 0.5f) * 0.8f * (1f - cercaDelRio * 0.85f);
        return h;
    }

    public float NivelAguaDulce(float x, float z)
    {
        if (EnLago(x, z, 0.6f))
        {
            return NivelLago() - 0.05f;
        }
        float xi = x / escala;
        float zi = z / escala;
        if (DistanciaRio(xi, zi) < 5.5f)
        {
            return AlturaFondoRio(xi, zi) + 0.9f;
        }
        return -999f;
    }

    public bool EnLago(float x, float z, float margen)
    {
        float lx = x / escala - centroLago.x;
        float lz = z / escala - centroLago.y;
        return Mathf.Sqrt(lx * lx + lz * lz) < RadioLago(Mathf.Atan2(lz, lx)) + margen;
    }

    public float DistanciaRioMundo(float x, float z)
    {
        return DistanciaRio(x / escala, z / escala) * escala;
    }

    float DistanciaRio(float x, float z)
    {
        Vector2 p = new Vector2(x, z);
        float mejor = 9999f;
        for (int i = 0; i < rio.Length - 1; i++)
        {
            Vector2 a = rio[i];
            Vector2 b = rio[i + 1];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, a + ab * t);
            if (d < mejor)
            {
                mejor = d;
            }
        }
        return mejor;
    }

    float AvanceRio(float x, float z)
    {
        Vector2 p = new Vector2(x, z);
        float mejor = 9999f;
        float avance = 0f;
        float acumulado = 0f;
        for (int i = 0; i < rio.Length - 1; i++)
        {
            Vector2 a = rio[i];
            Vector2 b = rio[i + 1];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            float d = Vector2.Distance(p, a + ab * t);
            if (d < mejor)
            {
                mejor = d;
                avance = acumulado + ab.magnitude * t;
            }
            acumulado = acumulado + ab.magnitude;
        }
        return avance / acumulado;
    }

    float AlturaFondoRio(float x, float z)
    {
        float k = AvanceRio(x, z);
        return Mathf.Lerp(7.5f, -1.5f, Mathf.Pow(k, 0.8f));
    }

    public float AlturaReal(float x, float z)
    {
        if (datosTerreno == null)
        {
            return Altura(x, z);
        }
        float u = (x + tamTerreno / 2f) / tamTerreno;
        float v = (z + tamTerreno / 2f) / tamTerreno;
        return datosTerreno.GetInterpolatedHeight(u, v) + bajoTerreno;
    }

    public Vector3 Suelo(float x, float z)
    {
        return new Vector3(x, AlturaReal(x, z), z);
    }

    public Vector3 PuntoDePlaya(float angulo, float alturaBuscada)
    {
        float rad = angulo * Mathf.Deg2Rad;
        Vector3 dir = new Vector3(Mathf.Cos(rad), 0, Mathf.Sin(rad));
        for (float r = radio * 0.3f; r < radio * 1.3f; r += 1f)
        {
            Vector3 p = dir * r;
            if (Altura(p.x, p.z) < alturaBuscada)
            {
                return Suelo(p.x, p.z);
            }
        }
        return Suelo(dir.x * radio, dir.z * radio);
    }

    public void Generar()
    {
        Random.InitState(1974);
        cosas = new GameObject("Cosas").transform;
        cosas.SetParent(transform);
        for (int i = 0; i < rocas.Length; i++)
        {
            rocas[i] = Formas.MallaRoca(i + 3);
        }

        CrearTerreno();

        posInicio = PuntoDePlaya(268f, 1.8f);
        posBarco = PuntoDePlaya(245f, 0.5f);
        posCaja = PuntoDePlaya(15f, 1.5f);
        posManantial = Suelo(-55f * escala, 15f * escala);
        posCampamento = BuscarPlano(22f * escala, 30f * escala, 22f, 8f);
        posFaro = BuscarCima(50f * escala, 70f * escala);

        CrearBarco();
        CrearCampamento();
        CrearManantial();
        CrearFaro();
        CrearCaja(posCaja, "pieza_radio", 1, "Abrir caja arrastrada por el mar");
        CrearCoco(posCaja + new Vector3(2f, 0, 1.5f));

        Decorar();
        Physics.SyncTransforms();
        Zonas zonas = gameObject.AddComponent<Zonas>();
        zonas.Crear(this, cosas);
        AsentarRocas();
        Physics.SyncTransforms();
    }

    bool EsRoca(string n)
    {
        string m = n.ToLower();
        return (m.Contains("rock") || m.Contains("boulder") || m.Contains("roca") || m.Contains("piedra")) && !m.Contains("rock_face") && !m.Contains("cueva");
    }

    void AsentarRocas()
    {
        int n = 0;
        Dictionary<Transform, Bounds> piezas = new Dictionary<Transform, Bounds>();
        foreach (Transform t in cosas.GetComponentsInChildren<Transform>(true))
        {
            if (!EsRoca(t.name))
            {
                continue;
            }
            if (t.parent != null && EsRoca(t.parent.name))
            {
                continue;
            }
            foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (piezas.ContainsKey(r.transform))
                {
                    Bounds b = piezas[r.transform];
                    b.Encapsulate(r.bounds);
                    piezas[r.transform] = b;
                }
                else
                {
                    piezas[r.transform] = r.bounds;
                }
            }
        }
        foreach (KeyValuePair<Transform, Bounds> par in piezas)
        {
            Bounds b = par.Value;
            if (b.size.y < 0.05f || b.size.x > 25f)
            {
                continue;
            }
            Vector3 c = b.center;
            float ex = b.extents.x * 0.4f;
            float ez = b.extents.z * 0.4f;
            float suelo = Altura(c.x, c.z);
            suelo = Mathf.Min(suelo, Altura(c.x + ex, c.z + ez));
            suelo = Mathf.Min(suelo, Altura(c.x - ex, c.z + ez));
            suelo = Mathf.Min(suelo, Altura(c.x + ex, c.z - ez));
            suelo = Mathf.Min(suelo, Altura(c.x - ex, c.z - ez));
            float objetivo = suelo - b.size.y * 0.22f;
            float mover = objetivo - b.min.y;
            if (mover > -6f && mover < 6f && Mathf.Abs(mover) > 0.03f)
            {
                par.Key.position = par.Key.position + Vector3.up * mover;
                n++;
            }
        }
        Debug.Log("ROCAS asentadas " + n + " de " + piezas.Count);
    }

    public Vector3 BuscarPlano(float cx, float cz, float rango, float minimo)
    {
        Vector3 mejor = Suelo(cx, cz);
        float mejorPendiente = 999f;
        for (float x = cx - rango; x <= cx + rango; x += 2f)
        {
            for (float z = cz - rango; z <= cz + rango; z += 2f)
            {
                float h = Altura(x, z);
                if (h < minimo)
                {
                    continue;
                }
                float pendiente = 0;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI / 4f;
                    pendiente = pendiente + Mathf.Abs(Altura(x + Mathf.Cos(a) * 3f, z + Mathf.Sin(a) * 3f) - h);
                }
                if (pendiente < mejorPendiente)
                {
                    mejorPendiente = pendiente;
                    mejor = new Vector3(x, h, z);
                }
            }
        }
        return mejor;
    }

    Vector3 BuscarCima(float cx, float cz)
    {
        Vector3 mejor = Suelo(cx, cz);
        for (float x = cx - 25f; x <= cx + 25f; x += 2f)
        {
            for (float z = cz - 25f; z <= cz + 25f; z += 2f)
            {
                float h = Altura(x, z);
                if (h > mejor.y)
                {
                    mejor = new Vector3(x, h, z);
                }
            }
        }
        return mejor;
    }

    void CrearTerreno()
    {
        float tam = 680f;
        float bajo = -14f;
        float alto = 62f;
        int res = 1025;

        TerrainData datos = new TerrainData();
        datos.heightmapResolution = res;
        datos.size = new Vector3(tam, alto, tam);
        float[,] alturas = new float[res, res];
        for (int z = 0; z < res; z++)
        {
            for (int x = 0; x < res; x++)
            {
                float wx = -tam / 2f + x * tam / (res - 1);
                float wz = -tam / 2f + z * tam / (res - 1);
                alturas[z, x] = Mathf.Clamp01((Altura(wx, wz) - bajo) / alto);
            }
        }
        datos.SetHeights(0, 0, alturas);
        datosTerreno = datos;
        bajoTerreno = bajo;
        tamTerreno = tam;

        datos.terrainLayers = new TerrainLayer[] {
            Capa("arena", colorArena, 5f, 0.15f),
            Capa("pasto", colorPasto, 4f, 0.05f),
            Capa("tierra", new Color(0.4f, 0.32f, 0.22f), 4f, 0.1f),
            Capa("roca", colorRoca, 8f, 0.2f)
        };

        int ra = 768;
        datos.alphamapResolution = ra;
        float[,,] mezcla = new float[ra, ra, 4];
        for (int z = 0; z < ra; z++)
        {
            for (int x = 0; x < ra; x++)
            {
                float u = x / (float)(ra - 1);
                float v = z / (float)(ra - 1);
                float wx = -tam / 2f + u * tam;
                float wz = -tam / 2f + v * tam;
                float h = Altura(wx, wz);
                float pendiente = datos.GetSteepness(u, v);

                float limitePlaya = 2.2f + Mathf.PerlinNoise(wx * 0.05f, wz * 0.05f) * 1.2f;
                float arena = 1f - Mathf.SmoothStep(0f, 1f, (h - limitePlaya + 0.6f) / 1.2f);
                float roca = Mathf.SmoothStep(0f, 1f, (pendiente - 28f) / 12f);
                roca = Mathf.Max(roca, Mathf.SmoothStep(0f, 1f, (h - 22f) / 4f) * Mathf.SmoothStep(0f, 1f, (pendiente - 9f) / 10f + (Mathf.PerlinNoise(wx * 0.06f, wz * 0.06f) - 0.6f)));
                float manchas = Mathf.PerlinNoise(wx * 0.03f + 7f, wz * 0.03f + 3f);
                float tierra = Mathf.SmoothStep(0f, 1f, (manchas - 0.45f) / 0.2f);

                float resto = 1f - roca;
                float a = arena * resto;
                float resto2 = resto - a;
                float t = tierra * resto2;
                float p = resto2 - t;
                mezcla[z, x, 0] = a;
                mezcla[z, x, 1] = p;
                mezcla[z, x, 2] = t;
                mezcla[z, x, 3] = roca;
            }
        }
        datos.SetAlphamaps(0, 0, mezcla);

        GameObject proto = new GameObject("CespedProto");
        proto.transform.SetParent(transform);
        proto.AddComponent<MeshFilter>().sharedMesh = MallaCesped();
        proto.AddComponent<MeshRenderer>().sharedMaterial = MaterialCesped();
        proto.SetActive(false);
        DetailPrototype dp = new DetailPrototype();
        dp.prototype = proto;
        dp.usePrototypeMesh = true;
        dp.renderMode = DetailRenderMode.VertexLit;
        dp.useInstancing = true;
        dp.minWidth = 0.7f;
        dp.maxWidth = 1.3f;
        dp.minHeight = 0.6f;
        dp.maxHeight = 1.3f;
        dp.noiseSpread = 0.4f;
        dp.alignToGround = 0.6f;
        datos.detailPrototypes = new DetailPrototype[] { dp };
        datos.SetDetailResolution(ra, 16);
        int[,] densidad = new int[ra, ra];
        for (int z = 0; z < ra; z++)
        {
            for (int x = 0; x < ra; x++)
            {
                float valor = mezcla[z, x, 1] * 2.4f + mezcla[z, x, 2] * 0.8f + mezcla[z, x, 0] * 0.15f;
                densidad[z, x] = Mathf.FloorToInt(valor + Random.value);
            }
        }
        datos.SetDetailLayer(0, 0, 0, new int[ra, ra]);

        List<Matrix4x4> matas = new List<Matrix4x4>();
        float celdaM = tam / ra;
        for (int z = 0; z < ra; z++)
        {
            for (int x = 0; x < ra; x++)
            {
                int cuantas = densidad[z, x];
                for (int k = 0; k < cuantas; k++)
                {
                    float wx = -tam / 2f + (x + Random.value) * celdaM;
                    float wz = -tam / 2f + (z + Random.value) * celdaM;
                    if (DistanciaRio(wx / escala, wz / escala) < 4.9f || EnLago(wx, wz, 0.2f))
                    {
                        continue;
                    }
                    float hh = AlturaReal(wx, wz);
                    float esc = Random.Range(0.75f, 1.35f);
                    matas.Add(Matrix4x4.TRS(new Vector3(wx, hh - 0.04f, wz), Quaternion.Euler(Random.Range(-5f, 5f), Random.Range(0f, 360f), Random.Range(-5f, 5f)), new Vector3(esc, esc * Random.Range(0.8f, 1.25f), esc)));
                }
            }
        }
        Cesped cesped = gameObject.AddComponent<Cesped>();
        cesped.malla = proto.GetComponent<MeshFilter>().sharedMesh;
        cesped.material = proto.GetComponent<MeshRenderer>().sharedMaterial;
        Material pastoReal = Resources.Load<Material>("Vegetacion/Veg_grass_medium_01");
        if (pastoReal != null)
        {
            cesped.material = pastoReal;
        }
        cesped.Agregar(matas);

        GameObject g = Terrain.CreateTerrainGameObject(datos);
        g.name = "Terreno";
        g.transform.SetParent(transform);
        g.transform.position = new Vector3(-tam / 2f, bajo, -tam / 2f);
        Terrain terreno = g.GetComponent<Terrain>();
        Shader s = Shader.Find("HDRP/TerrainLit");
        if (s != null)
        {
            terreno.materialTemplate = new Material(s);
        }
        terreno.heightmapPixelError = 1f;
        colTerreno = g.GetComponent<TerrainCollider>();
        terreno.basemapDistance = 400f;
        terreno.drawInstanced = true;
        terreno.detailObjectDistance = 110f;
        terreno.detailObjectDensity = 1f;
    }

    Mesh MallaCesped()
    {
        Rect[] matas = {
            new Rect(0.200f, 0.1245f, 0.293f, 0.128f),
            new Rect(0.591f, 0.146f, 0.220f, 0.100f),
            new Rect(0.0215f, 0.0215f, 0.175f, 0.107f),
            new Rect(0.243f, 0.0176f, 0.255f, 0.092f),
            new Rect(0.576f, 0.005f, 0.213f, 0.134f)
        };
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<Vector3> n = new List<Vector3>();
        List<int> t = new List<int>();
        int cartas = 3;
        for (int k = 0; k < cartas; k++)
        {
            Rect r = matas[Random.Range(0, matas.Length)];
            float aspecto = (r.width / r.height);
            float alto = Random.Range(0.42f, 0.6f);
            float ancho = alto * aspecto * 0.5f;
            float a = (k * 180f / cartas + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
            Vector3 lado = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * ancho;
            Vector3 frente = new Vector3(-lado.z, 0, lado.x).normalized;
            int i0 = v.Count;
            int pasos = 2;
            for (int p = 0; p <= pasos; p++)
            {
                float f = p / (float)pasos;
                Vector3 desplaza = frente * 0.06f * f * f + Vector3.up * alto * f;
                v.Add(-lado + desplaza);
                v.Add(lado + desplaza);
                uv.Add(new Vector2(r.xMin, r.yMin + r.height * f));
                uv.Add(new Vector2(r.xMax, r.yMin + r.height * f));
                Vector3 normal = (Vector3.up * 2.5f + frente * 0.5f).normalized;
                n.Add(normal);
                n.Add(normal);
            }
            for (int p = 0; p < pasos; p++)
            {
                int q = i0 + p * 2;
                t.Add(q);
                t.Add(q + 2);
                t.Add(q + 1);
                t.Add(q + 1);
                t.Add(q + 2);
                t.Add(q + 3);
            }
        }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetNormals(n);
        m.SetTriangles(t, 0);
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }

    Material MaterialCesped()
    {
        int tam = 512;
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, true);
        Color[] px = new Color[tam * tam];
        for (int i = 0; i < px.Length; i++)
        {
            px[i] = new Color(0.2f, 0.3f, 0.1f, 0f);
        }
        for (int b = 0; b < 260; b++)
        {
            float x0 = Random.Range(6f, tam - 6f);
            float borde = Mathf.Min(x0 % (tam / 3f), tam / 3f - x0 % (tam / 3f)) / (tam / 6f);
            float alto = Random.Range(0.35f, 1f) * tam * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(borde * 1.5f));
            float curva = Random.Range(-30f, 30f);
            float ancho = Random.Range(3f, 6f);
            Color baseC = Color.Lerp(new Color(0.07f, 0.16f, 0.03f), new Color(0.13f, 0.24f, 0.05f), Random.value);
            Color punta = Color.Lerp(new Color(0.35f, 0.5f, 0.14f), new Color(0.55f, 0.58f, 0.22f), Random.value * Random.value);
            for (int y = 0; y < alto; y++)
            {
                float k = y / alto;
                float cx = x0 + curva * k * k;
                float w = ancho * (1f - k);
                Color c = Color.Lerp(baseC, punta, Mathf.Pow(k, 0.7f));
                for (int x = Mathf.FloorToInt(cx - w - 1); x <= Mathf.CeilToInt(cx + w + 1); x++)
                {
                    if (x < 0 || x >= tam)
                    {
                        continue;
                    }
                    float d = Mathf.Abs(x - cx);
                    float alfa = Mathf.Clamp01(w + 0.8f - d);
                    if (alfa > 0f)
                    {
                        float sombra = 0.8f + 0.2f * (1f - d / (w + 0.8f));
                        Color previo = px[y * tam + x];
                        Color nuevo = new Color(c.r * sombra, c.g * sombra, c.b * sombra, 1f);
                        px[y * tam + x] = Color.Lerp(previo, nuevo, alfa);
                        px[y * tam + x].a = Mathf.Max(previo.a, alfa);
                    }
                }
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 4;
        Material m = Materiales.Recorte(Color.white);
        m.SetTexture("_BaseColorMap", tex);
        m.SetFloat("_Smoothness", 0.25f);
        return m;
    }

    TerrainLayer Capa(string nombre, Color color, float tamano, float brillo)
    {
        TerrainLayer capa = new TerrainLayer();
        Texture2D color1 = Resources.Load<Texture2D>("Texturas/" + nombre + "_diff");
        Texture2D normal = Resources.Load<Texture2D>("Texturas/" + nombre + "_nor");
        if (color1 == null)
        {
            color1 = new Texture2D(2, 2);
            Color[] px = { color, color, color, color };
            color1.SetPixels(px);
            color1.Apply();
        }
        capa.diffuseTexture = color1;
        capa.normalMapTexture = normal;
        capa.normalScale = 1f;
        capa.tileSize = new Vector2(tamano, tamano);
        capa.smoothness = brillo;
        if (nombre == "pasto")
        {
            capa.diffuseRemapMax = new Vector4(0.7f, 0.95f, 0.55f, 1f);
        }
        capa.metallic = 0f;
        return capa;
    }

    void Triangulo(Vector3 a, Vector3 b, Vector3 c, List<Vector3> v, List<int> arena, List<int> pasto, List<int> pasto2, List<int> roca)
    {
        Vector3 normal = Vector3.Cross(b - a, c - a);
        if (normal.y < 0)
        {
            Vector3 temp = b;
            b = c;
            c = temp;
            normal = -normal;
        }
        normal.Normalize();
        float h = (a.y + b.y + c.y) / 3f;
        float cx = (a.x + b.x + c.x) / 3f;
        float cz = (a.z + b.z + c.z) / 3f;

        List<int> lista = pasto;
        if (Mathf.PerlinNoise(cx * 0.04f + 5f, cz * 0.04f + 9f) > 0.55f)
        {
            lista = pasto2;
        }
        if (h < 2.0f + Mathf.PerlinNoise(cx * 0.1f, cz * 0.1f) * 0.8f)
        {
            lista = arena;
        }
        if (normal.y < 0.8f || h > 20f)
        {
            lista = roca;
        }

        int k = v.Count;
        v.Add(a);
        v.Add(b);
        v.Add(c);
        lista.Add(k);
        lista.Add(k + 1);
        lista.Add(k + 2);
    }

    bool LejosDeTodo(float x, float z, float distancia)
    {
        if (DistanciaRio(x / escala, z / escala) < 5.2f || EnLago(x, z, 2.5f))
        {
            return false;
        }
        Vector3 p = new Vector3(x, 0, z);
        Vector3[] lugares = { posInicio, posBarco, posCaja, posCampamento, posManantial, posFaro };
        foreach (Vector3 l in lugares)
        {
            Vector3 plano = new Vector3(l.x, 0, l.z);
            if (Vector3.Distance(p, plano) < distancia)
            {
                return false;
            }
        }
        return true;
    }

    Vector3 PuntoAlAzar(float minAltura, float maxAltura, float distancia)
    {
        for (int intento = 0; intento < 200; intento++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(Random.Range(0.02f, 1f)) * radio * 0.95f;
            float x = Mathf.Cos(ang) * r;
            float z = Mathf.Sin(ang) * r;
            float h = Altura(x, z);
            if (h > minAltura && h < maxAltura && LejosDeTodo(x, z, distancia))
            {
                return new Vector3(x, h, z);
            }
        }
        return posInicio;
    }

    void Decorar()
    {
        for (int i = 0; i < 330; i++)
        {
            Vector3 p = PuntoAlAzar(0.9f, 14f, 6f);
            CrearPalma(p + Vector3.down * 0.2f);
        }
        for (int i = 0; i < 230; i++)
        {
            CrearArbusto(PuntoAlAzar(1.6f, 22f, 6f));
        }
        string[] rocasGrandes = { "Vegetacion/boulder_01", "Vegetacion/rock_07", "Vegetacion/rock_09", "Vegetacion/rock_moss_set_02" };
        for (int i = 0; i < 80; i++)
        {
            Vector3 p = PuntoAlAzar(-3f, 30f, 8f);
            GameObject r = Modelos.Crear(rocasGrandes[Random.Range(0, rocasGrandes.Length)], cosas, p + Vector3.down * 0.6f, Random.Range(1.2f, 3.2f), Random.Range(0f, 360f));
            if (r != null)
            {
                Modelos.ColisionConvexa(r);
            }
        }
        for (int i = 0; i < 1700; i++)
        {
            CrearMata(PuntoAlAzar(2.6f, 20f, 2f));
        }
        for (int i = 0; i < 30; i++)
        {
            Vector3 p = PuntoDePlaya(Random.Range(0f, 360f), Random.Range(0.3f, 1.6f));
            GameObject c = Modelos.Crear("Vegetacion/lambis_shell", cosas, p + Vector3.up * 0.02f, Random.Range(0.08f, 0.14f), Random.Range(0f, 360f));
            if (c != null)
            {
                c.transform.Rotate(Random.Range(-20f, 20f), 0, Random.Range(-90f, 90f));
                Modelos.SinSombras(c);
            }
        }
        for (int i = 0; i < 12; i++)
        {
            Vector3 p = PuntoAlAzar(2.5f, 14f, 5f);
            GameObject t = Modelos.Crear(Random.value < 0.5f ? "Vegetacion/tree_stump_01" : "Vegetacion/dead_tree_trunk", cosas, p - Vector3.up * 0.1f, Random.Range(0.5f, 0.9f), Random.Range(0f, 360f));
            if (t != null)
            {
                Modelos.ColisionConvexa(t);
            }
        }
        for (int i = 0; i < 25; i++)
        {
            Vector3 p = PuntoDePlaya(Random.Range(0f, 360f), Random.Range(0.6f, 1.8f));
            Modelos.Crear(Random.value < 0.5f ? "Vegetacion/rock_07" : "Vegetacion/rock_09", cosas, p - Vector3.up * 0.15f, Random.Range(0.4f, 1.1f), Random.Range(0f, 360f));
        }
        for (int i = 0; i < 60; i++)
        {
            CrearRama(PuntoAlAzar(0.4f, 15f, 3f));
        }
        for (int i = 0; i < 45; i++)
        {
            CrearPiedra(PuntoAlAzar(0.4f, 20f, 3f));
        }
        for (int i = 0; i < 25; i++)
        {
            CrearFlor(PuntoAlAzar(2.5f, 18f, 3f));
        }
        CrearSelva();
        CrearRio();
        CrearAcantilados();
        CrearCuevas();
        CrearCangrejos();
        Asentar();

        Vector3 cercaInicio = posInicio + new Vector3(4f, 0, 6f);
        CrearRama(Suelo(cercaInicio.x, cercaInicio.z));
        CrearRama(Suelo(cercaInicio.x + 2f, cercaInicio.z - 1f));
        CrearPiedra(Suelo(cercaInicio.x - 2f, cercaInicio.z + 2f));
        CrearCoco(Suelo(posInicio.x + 6f, posInicio.z + 3f));
    }


    bool EnSuelo(Vector3 desde, out float y)
    {
        y = 0f;
        if (colTerreno == null)
        {
            y = Altura(desde.x, desde.z);
            return true;
        }
        RaycastHit hit;
        if (colTerreno.Raycast(new Ray(new Vector3(desde.x, 200f, desde.z), Vector3.down), out hit, 400f))
        {
            y = hit.point.y;
            return true;
        }
        return false;
    }

    void Asentar()
    {
        int movidos = 0;
        foreach (Transform t in cosas)
        {
            string n = t.name;
            bool roca = (n.Contains("boulder") || n.Contains("rock") || n.Contains("Piedra")) && !n.Contains("rock_face");
            bool planta = n.Contains("Palma") || n.Contains("Arbusto") || n.Contains("fern") || n.Contains("shrub") || n.Contains("anthurium") || n.Contains("calathea") || n.Contains("arbol") || n.Contains("Rama") || n.Contains("stump") || n.Contains("trunk") || n.Contains("Coco") || n.Contains("lambis");
            if (!roca && !planta)
            {
                continue;
            }
            Renderer[] rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0)
            {
                continue;
            }
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs)
            {
                b.Encapsulate(r.bounds);
            }
            float centro;
            if (!EnSuelo(b.center, out centro))
            {
                continue;
            }
            float objetivo;
            if (roca)
            {
                float minimo = centro;
                Vector3[] esquinas = { new Vector3(b.min.x, 0, b.min.z), new Vector3(b.max.x, 0, b.min.z), new Vector3(b.min.x, 0, b.max.z), new Vector3(b.max.x, 0, b.max.z) };
                foreach (Vector3 e in esquinas)
                {
                    float y;
                    if (EnSuelo(e, out y) && y < minimo)
                    {
                        minimo = y;
                    }
                }
                objetivo = minimo - b.size.y * 0.18f;
            }
            else if (n.Contains("Coco"))
            {
                objetivo = centro;
            }
            else
            {
                objetivo = centro - 0.08f;
            }
            float mover = objetivo - b.min.y;
            if (n.Contains("Coco"))
            {
                mover = centro + 0.14f - t.position.y;
            }
            if (Mathf.Abs(mover) > 0.01f)
            {
                t.position = t.position + Vector3.up * mover;
                movidos++;
            }
        }
        Debug.Log("ASENTADOS " + movidos);
    }

    void CrearRio()
    {
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        float largo = 0f;
        float ultimaY = 999f;
        float mitad = 4.6f * escala;
        for (int i = 0; i < rio.Length - 1; i++)
        {
            Vector2 a = rio[i] * escala;
            Vector2 b = rio[i + 1] * escala;
            int pasos = Mathf.CeilToInt(Vector2.Distance(a, b) / 1.5f);
            Vector2 dirAnterior = i > 0 ? (rio[i] - rio[i - 1]).normalized : (b - a).normalized;
            for (int k = 0; k < pasos; k++)
            {
                float t = k / (float)pasos;
                Vector2 p = Vector2.Lerp(a, b, t);
                Vector2 dir = Vector2.Lerp(dirAnterior, (b - a).normalized, Mathf.Clamp01(t * 3f)).normalized;
                Vector2 lado = new Vector2(-dir.y, dir.x);
                float y = AlturaFondoRio(p.x / escala, p.y / escala) + 0.9f;
                y = Mathf.Min(y, ultimaY);
                y = Mathf.Max(y, Mar.instancia != null ? Mar.instancia.nivel + 0.05f : 0.05f);
                ultimaY = y;
                v.Add(new Vector3(p.x - lado.x * mitad, y, p.y - lado.y * mitad));
                v.Add(new Vector3(p.x + lado.x * mitad, y, p.y + lado.y * mitad));
                uv.Add(new Vector2(0, largo / 8f));
                uv.Add(new Vector2(1.2f, largo / 8f));
                largo = largo + Vector2.Distance(a, b) / pasos;
            }
        }
        for (int i = 0; i < v.Count / 2 - 1; i++)
        {
            int q = i * 2;
            tri.Add(q);
            tri.Add(q + 2);
            tri.Add(q + 1);
            tri.Add(q + 1);
            tri.Add(q + 2);
            tri.Add(q + 3);
        }
        Mesh m = new Mesh();
        m.SetVertices(v);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        Vector3[] arriba = new Vector3[v.Count];
        for (int i = 0; i < arriba.Length; i++)
        {
            arriba[i] = Vector3.up;
        }
        m.normals = arriba;
        m.RecalculateTangents();
        m.RecalculateBounds();
        if (Vector3.Dot(Vector3.Cross(v[2] - v[0], v[1] - v[0]), Vector3.up) < 0f)
        {
            int[] t2 = m.triangles;
            for (int i = 0; i < t2.Length; i += 3)
            {
                int c = t2[i + 1];
                t2[i + 1] = t2[i + 2];
                t2[i + 2] = c;
            }
            m.triangles = t2;
        }
        GameObject g = new GameObject("Rio");
        g.transform.SetParent(transform);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer mr = g.AddComponent<MeshRenderer>();
        Material mat = Resources.Load<Material>("Cabina/Mat_Rio");
        if (mat == null)
        {
            mat = Materiales.Mate(new Color(0.05f, 0.18f, 0.2f), 0.95f);
        }
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        g.AddComponent<Corriente>();

        string[] rocasRio = { "Vegetacion/rock_moss_set_01", "Vegetacion/rock_moss_set_02", "Vegetacion/rock_09", "Vegetacion/rock_07" };
        float total = 0f;
        for (int i = 0; i < rio.Length - 1; i++)
        {
            total = total + Vector2.Distance(rio[i], rio[i + 1]);
        }
        for (int i = 0; i < 46; i++)
        {
            float k = Random.Range(0.02f, 0.95f) * total;
            int seg = 0;
            while (seg < rio.Length - 2 && k > Vector2.Distance(rio[seg], rio[seg + 1]))
            {
                k = k - Vector2.Distance(rio[seg], rio[seg + 1]);
                seg++;
            }
            Vector2 a = rio[seg];
            Vector2 b = rio[seg + 1];
            Vector2 dir = (b - a).normalized;
            Vector2 p = a + dir * Mathf.Min(k, Vector2.Distance(a, b));
            Vector2 lado = new Vector2(-dir.y, dir.x) * (Random.value < 0.5f ? -1f : 1f);
            float desde = Random.value < 0.2f ? Random.Range(0.5f, 2.0f) : Random.Range(3.6f, 5.6f);
            Vector2 w = (p + lado * desde) * escala;
            float alto = Random.Range(0.6f, 1.8f);
            float suelo = Altura(w.x, w.y);
            GameObject r = Modelos.Crear(rocasRio[Random.Range(0, rocasRio.Length)], cosas, new Vector3(w.x, suelo - alto * 0.4f, w.y), alto, Random.Range(0f, 360f));
            if (r != null)
            {
                r.name = "RocaRio";
                Modelos.ColisionConvexa(r);
            }
        }
        for (int i = 0; i < 30; i++)
        {
            int seg = Random.Range(0, rio.Length - 1);
            Vector2 p = Vector2.Lerp(rio[seg], rio[seg + 1], Random.value);
            Vector2 dir = (rio[seg + 1] - rio[seg]).normalized;
            Vector2 lado = new Vector2(-dir.y, dir.x) * (Random.value < 0.5f ? -1f : 1f);
            Vector2 w = (p + lado * Random.Range(4.8f, 6.5f)) * escala;
            GameObject f = Modelos.Crear(Random.value < 0.5f ? "Vegetacion/fern_02" : "Vegetacion/calathea_orbifolia_01", cosas, new Vector3(w.x, Altura(w.x, w.y) - 0.05f, w.y), Random.Range(0.6f, 1.2f), Random.Range(0f, 360f));
            if (f != null)
            {
                f.name = "fern_rio";
                Modelos.SinSombras(f);
            }
        }
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (cam == null || Sonidos.instancia == null)
        {
            return;
        }
        Vector3 p = cam.transform.position;
        float d = DistanciaRioMundo(p.x, p.z);
        Sonidos.instancia.cercaRio = 1f - Mathf.Clamp01((d - 6f) / 30f);
    }

    void CrearAcantilados()
    {
        string[] caras = { "Vegetacion/rock_face_01", "Vegetacion/rock_face_02", "Vegetacion/boulder_01" };
        for (int i = 0; i < 70; i++)
        {
            float ang = (110f + Random.Range(-38f, 38f)) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang));
            Vector3 lugar = Vector3.zero;
            bool hallado = false;
            for (float r = radio * 0.85f; r < radio * 1.15f; r += 1f)
            {
                Vector3 p = dir * r;
                if (AlturaReal(p.x, p.z) < 1.5f)
                {
                    lugar = dir * (r + Random.Range(-1f, 3f));
                    hallado = true;
                    break;
                }
            }
            if (!hallado)
            {
                continue;
            }
            float alto = Random.Range(7f, 15f);
            GameObject g = Modelos.Crear(caras[Random.Range(0, caras.Length)], cosas, new Vector3(lugar.x, -4f, lugar.z), alto, Random.Range(0f, 360f));
            if (g != null)
            {
                Modelos.ColisionConvexa(g);
            }
        }
    }

    void CrearCuevas()
    {
        GameObject prefab = Resources.Load<GameObject>("Fauna/cueva");
        if (prefab == null)
        {
            return;
        }
        Vector3[] lugares = { BuscarPlano(-95f * escala, -40f * escala, 30f, 3f), BuscarPlano(25f * escala, 115f * escala, 30f, 3f) };
        foreach (Vector3 l in lugares)
        {
            GameObject c = Instantiate(prefab, cosas);
            c.name = "Cueva";
            c.transform.position = l;
            Transform entrada = null;
            Transform dentro = null;
            foreach (Transform t in c.GetComponentsInChildren<Transform>())
            {
                if (t.name == "PuntoEntrada") entrada = t;
                if (t.name == "PuntoDentro") dentro = t;
            }
            if (entrada != null && dentro != null)
            {
                Vector3 haciaDentro = dentro.position - entrada.position;
                haciaDentro.y = 0;
                Vector3 haciaCentro = -new Vector3(l.x, 0, l.z).normalized;
                c.transform.rotation = Quaternion.FromToRotation(haciaDentro.normalized, haciaCentro) * c.transform.rotation;
                float suelo;
                EnSuelo(entrada.position, out suelo);
                c.transform.position = c.transform.position + Vector3.up * (suelo - entrada.position.y + 0.1f);
            }
            Material roca = Resources.Load<Material>("Cabina/Mat_cliff_side");
            foreach (MeshRenderer mr in c.GetComponentsInChildren<MeshRenderer>())
            {
                if (roca != null)
                {
                    Material[] ms = mr.sharedMaterials;
                    for (int i = 0; i < ms.Length; i++)
                    {
                        ms[i] = roca;
                    }
                    mr.sharedMaterials = ms;
                }
                MeshCollider mc = mr.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mr.GetComponent<MeshFilter>().sharedMesh;
            }
            if (dentro != null)
            {
                float y;
                EnSuelo(dentro.position, out y);
                CrearCaja(new Vector3(dentro.position.x, y, dentro.position.z), "madera", 4, "Abrir caja escondida en la cueva");
                GameObject luz = new GameObject("BrilloCueva");
                luz.transform.SetParent(c.transform);
                luz.transform.position = new Vector3(dentro.position.x, y + 1.5f, dentro.position.z);
                Light li = luz.AddComponent<Light>();
                li.type = LightType.Point;
                li.color = new Color(0.4f, 0.8f, 1f);
                li.range = 6f;
                Grafica.Puntual(li, 15f);
            }
        }
    }

    void CrearCangrejos()
    {
        GameObject prefab = Resources.Load<GameObject>("Fauna/cangrejo");
        if (prefab == null)
        {
            return;
        }
        for (int i = 0; i < 26; i++)
        {
            float ang = Random.Range(0f, 360f);
            if (Mathf.Abs(Mathf.DeltaAngle(ang, 110f)) < 50f)
            {
                ang = ang + 100f;
            }
            Vector3 p = PuntoDePlaya(ang, Random.Range(0.6f, 1.6f));
            GameObject c = Instantiate(prefab, cosas);
            c.name = "Cangrejo";
            c.transform.position = p;
            c.transform.localScale = Vector3.one * Random.Range(0.8f, 1.3f);
            c.AddComponent<Cangrejo>().Iniciar(p);
        }
    }

    void CrearSelva()
    {
        int puestos = 0;
        for (int i = 0; i < 9000 && puestos < 380; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            float r = Mathf.Sqrt(Random.value) * radio * 0.85f;
            float x = Mathf.Cos(ang) * r;
            float z = Mathf.Sin(ang) * r;
            float h = Altura(x, z);
            if (h < 4f || h > 20f || Mathf.PerlinNoise(x * 0.009f + 50f, z * 0.009f + 20f) < 0.38f || !LejosDeTodo(x, z, 8f))
            {
                continue;
            }
            puestos++;
            int tipo = Random.Range(1, 4);
            float alto = Random.Range(9f, 16f);
            string[] arboles = { "Arboles/island_tree_01", "Arboles/island_tree_02", "Arboles/island_tree_03", "Arboles/tree_small_02", "Vegetacion/pachira_aquatica_01" };
            string elegido = arboles[Random.Range(0, arboles.Length)];
            if (elegido.Contains("small") || elegido.Contains("pachira"))
            {
                alto = Random.Range(4f, 7f);
            }
            GameObject a = Modelos.Crear(elegido, cosas, new Vector3(x, h - 0.3f, z), alto, Random.Range(0f, 360f));
            if (a == null)
            {
                a = Modelos.Crear("Vegetacion/arbol_selva_" + tipo, cosas, new Vector3(x, h - 0.3f, z), alto, Random.Range(0f, 360f));
            }
            if (a != null)
            {
                a.name = "arbol " + elegido;
            }
            if (a != null)
            {
                GameObject col = new GameObject("TroncoCol");
                col.transform.SetParent(cosas);
                col.transform.position = new Vector3(x, h + 3f, z);
                CapsuleCollider c = col.AddComponent<CapsuleCollider>();
                c.radius = 0.45f;
                c.height = 6f;
            }
            for (int k = 0; k < 3; k++)
            {
                Vector2 off = Random.insideUnitCircle * 3.5f;
                CrearMata(Suelo(x + off.x, z + off.y));
            }
            if (Random.value < 0.5f)
            {
                Vector2 off = Random.insideUnitCircle * 4f;
                CrearArbusto(Suelo(x + off.x, z + off.y));
            }
        }

        string[] grandes = { "Vegetacion/boulder_01", "Vegetacion/boulder_01", "Vegetacion/rock_07" };
        for (int i = 0; i < 40; i++)
        {
            Vector2 p = (new Vector2(-75f, -55f) + Random.insideUnitCircle * 65f) * escala;
            float h = Altura(p.x, p.y);
            if (h < 1f)
            {
                continue;
            }
            float altoRoca = Random.Range(2f, 5.5f);
            GameObject g = Modelos.Crear(grandes[Random.Range(0, grandes.Length)], cosas, new Vector3(p.x, h - altoRoca * 0.35f, p.y), altoRoca, Random.Range(0f, 360f));
            if (g != null)
            {
                Modelos.ColisionConvexa(g);
            }
        }
    }

    void CrearPasto()
    {
        Texture2D tex = new Texture2D(16, 128, TextureFormat.RGBA32, true);
        for (int y = 0; y < 128; y++)
        {
            float k = y / 127f;
            Color c = Color.Lerp(new Color(0.08f, 0.17f, 0.04f), new Color(0.36f, 0.52f, 0.16f), Mathf.Sqrt(k));
            c = Color.Lerp(c, new Color(0.55f, 0.55f, 0.25f), Mathf.Clamp01((k - 0.85f) * 5f) * 0.5f);
            for (int x = 0; x < 16; x++)
            {
                float borde = 1f - Mathf.Abs(x / 15f - 0.5f) * 0.4f;
                tex.SetPixel(x, y, c * borde);
            }
        }
        tex.Apply();

        Color[] tonos = { new Color(1f, 1f, 1f), new Color(0.85f, 1f, 0.8f), new Color(1.1f, 1.05f, 0.85f) };
        for (int grupo = 0; grupo < 3; grupo++)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            List<int> t = new List<int>();
            int puestos = 0;
            for (int i = 0; i < 40000 && puestos < 3000; i++)
            {
                float ang = Random.Range(0f, Mathf.PI * 2f);
                float r = Mathf.Sqrt(Random.value) * radio;
                float x = Mathf.Cos(ang) * r;
                float z = Mathf.Sin(ang) * r;
                float h = Altura(x, z);
                if (h < 2.6f || h > 20f)
                {
                    continue;
                }
                float pendiente = Mathf.Abs(Altura(x + 1f, z) - Altura(x - 1f, z)) + Mathf.Abs(Altura(x, z + 1f) - Altura(x, z - 1f));
                if (pendiente > 1.3f)
                {
                    continue;
                }
                puestos++;
                int hojas = Random.Range(6, 11);
                for (int k = 0; k < hojas; k++)
                {
                    Hoja(v, uv, t, new Vector3(x + Random.Range(-0.25f, 0.25f), 0, z + Random.Range(-0.25f, 0.25f)));
                }
            }
            Mesh malla = new Mesh();
            malla.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            malla.SetVertices(v);
            malla.SetUVs(0, uv);
            malla.SetTriangles(t, 0);
            Vector3[] normales = new Vector3[v.Count];
            for (int i = 0; i < normales.Length; i++)
            {
                normales[i] = Vector3.up;
            }
            malla.normals = normales;
            malla.RecalculateBounds();
            GameObject g = new GameObject("Pasto");
            g.transform.SetParent(transform);
            g.AddComponent<MeshFilter>().sharedMesh = malla;
            MeshRenderer mr = g.AddComponent<MeshRenderer>();
            Material m = new Material(Materiales.Mate(tonos[grupo], 0.2f));
            m.SetTexture("_BaseColorMap", tex);
            Materiales.DobleCara(m);
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void Hoja(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 b)
    {
        b.y = AlturaReal(b.x, b.z) - 0.04f;
        float alto = Random.Range(0.3f, 0.75f);
        float a = Random.Range(0f, Mathf.PI * 2f);
        Vector3 dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
        Vector3 lado = new Vector3(-dir.z, 0, dir.x);
        float curva = Random.Range(0.1f, 0.45f);
        float ancho = Random.Range(0.012f, 0.022f);
        int n = v.Count;
        int pasos = 4;
        for (int i = 0; i <= pasos; i++)
        {
            float k = i / (float)pasos;
            Vector3 p = b + Vector3.up * alto * k + dir * curva * alto * k * k;
            float w = ancho * (1f - k * 0.9f);
            v.Add(p - lado * w);
            v.Add(p + lado * w);
            uv.Add(new Vector2(0, k));
            uv.Add(new Vector2(1, k));
        }
        for (int i = 0; i < pasos; i++)
        {
            int q = n + i * 2;
            t.Add(q);
            t.Add(q + 2);
            t.Add(q + 1);
            t.Add(q + 1);
            t.Add(q + 2);
            t.Add(q + 3);
        }
    }

    string[] palmas = { "Vegetacion/palmera_alta", "Vegetacion/palmera_curva", "Vegetacion/palmera_media", "Vegetacion/palmera_baja" };
    float[] altosMin = { 8f, 6.5f, 5.2f, 3.6f };
    float[] altosMax = { 10.5f, 8.5f, 6.8f, 4.8f };

    void CrearPalma(Vector3 pos)
    {
        GameObject palma = new GameObject("Palma");
        palma.transform.SetParent(cosas);
        palma.transform.position = pos;
        int tipo = Random.Range(0, palmas.Length);
        float alto = Random.Range(altosMin[tipo], altosMax[tipo]);
        GameObject modelo = Modelos.Crear(palmas[tipo], palma.transform, pos, alto, Random.Range(0f, 360f));
        if (modelo != null)
        {
            Balanceo b = modelo.AddComponent<Balanceo>();
            b.fuerza = 0.7f;
            b.velocidad = 0.6f;
        }

        CapsuleCollider col = palma.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0, alto / 2f, 0);
        col.height = alto;
        col.radius = 0.4f;
        Interactuable it = palma.AddComponent<Interactuable>();
        it.tipo = "palma";
        it.texto = "Palmera";

        lugaresPalmas.Add(pos);
        if (Random.value < 0.6f)
        {
            Vector2 off = Random.insideUnitCircle * 2.5f;
            CrearCoco(Suelo(pos.x + off.x, pos.z + off.y));
        }
    }

    string[] arbustosModelos = { "Vegetacion/calathea_orbifolia_01", "Vegetacion/shrub_03", "Vegetacion/anthurium_botany_01", "Vegetacion/shrub_02", "Vegetacion/shrub_04" };

    void CrearArbusto(Vector3 pos)
    {
        GameObject a = new GameObject("Arbusto");
        a.transform.SetParent(cosas);
        a.transform.position = pos;
        Modelos.Crear(arbustosModelos[Random.Range(0, arbustosModelos.Length)], a.transform, pos, Random.Range(1.1f, 1.7f), Random.Range(0f, 360f));
        for (int i = 0; i < 4; i++)
        {
            Formas.Pieza(PrimitiveType.Sphere, a.transform, new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.3f, 0.8f), Random.Range(-0.5f, 0.5f)), Vector3.one * 0.06f, new Color(0.55f, 0.05f, 0.12f));
        }
        SphereCollider c = a.AddComponent<SphereCollider>();
        c.center = new Vector3(0, 0.6f, 0);
        c.radius = 0.9f;
        c.isTrigger = true;
        Interactuable it = a.AddComponent<Interactuable>();
        it.tipo = "arbusto";
        it.texto = "Arrancar fibra y bayas";
        arbustos.Add(it);
    }

    string[] flores = { "Vegetacion/anthurium_botany_01", "Vegetacion/shrub_sorrel_01" };
    string[] pastos = { "Vegetacion/fern_02", "Vegetacion/fern_02", "Vegetacion/shrub_sorrel_01" };

    void CrearFlor(Vector3 pos)
    {
        string modelo = flores[Random.Range(0, flores.Length)];
        for (int i = 0; i < 4; i++)
        {
            Vector2 off = Random.insideUnitCircle * 1.5f;
            GameObject f = Modelos.Crear(modelo, cosas, Suelo(pos.x + off.x, pos.z + off.y) - Vector3.up * 0.05f, Random.Range(0.35f, 0.55f), Random.Range(0f, 360f));
            if (f != null)
            {
                Modelos.SinSombras(f);
            }
        }
    }

    void CrearMata(Vector3 pos)
    {
        GameObject g = Modelos.Crear(pastos[Random.Range(0, pastos.Length)], cosas, pos - Vector3.up * 0.05f, Random.Range(0.4f, 0.9f), Random.Range(0f, 360f));
        if (g != null)
        {
            Modelos.SinSombras(g);
        }
    }

    public void CrearRama(Vector3 pos)
    {
        GameObject r = new GameObject("Rama");
        r.transform.SetParent(cosas);
        r.transform.position = pos;
        Modelos.Crear("Naturaleza/log", r.transform, pos, 0.16f, Random.Range(0f, 360f));
        BoxCollider c = r.AddComponent<BoxCollider>();
        c.size = new Vector3(1f, 0.5f, 1f);
        c.isTrigger = true;
        Interactuable it = r.AddComponent<Interactuable>();
        it.tipo = "rama";
        it.texto = "Recoger rama";
    }

    string[] piedras = { "Vegetacion/rock_07", "Vegetacion/rock_09" };

    public void CrearPiedra(Vector3 pos)
    {
        GameObject p = new GameObject("Piedra");
        p.transform.SetParent(cosas);
        p.transform.position = pos;
        Modelos.Crear(piedras[Random.Range(0, piedras.Length)], p.transform, pos - Vector3.up * 0.05f, 0.25f, Random.Range(0f, 360f));
        SphereCollider c = p.AddComponent<SphereCollider>();
        c.radius = 0.45f;
        c.isTrigger = true;
        Interactuable it = p.AddComponent<Interactuable>();
        it.tipo = "piedra";
        it.texto = "Recoger piedra";
    }

    public void CrearCoco(Vector3 pos)
    {
        GameObject g = new GameObject("Coco");
        g.transform.SetParent(cosas);
        g.transform.position = pos + Vector3.up * 0.14f;
        Formas.Pieza(PrimitiveType.Sphere, g.transform, Vector3.zero, new Vector3(0.32f, 0.3f, 0.34f), new Color(0.38f, 0.24f, 0.13f));
        SphereCollider c = g.AddComponent<SphereCollider>();
        c.radius = 0.45f;
        c.isTrigger = true;
        Interactuable it = g.AddComponent<Interactuable>();
        it.tipo = "coco";
        it.texto = "Abrir y comer coco";
    }

    public void CrearCaja(Vector3 pos, string cosa, int cantidad, string texto)
    {
        GameObject g = new GameObject("Caja");
        g.transform.SetParent(cosas);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        bool cofre = cosa == "pieza_radio";
        GameObject prefab = Resources.Load<GameObject>(cofre ? "Modelos/Cofre" : "Modelos/Cofre");
        GameObject m = null;
        if (prefab != null)
        {
            m = Instantiate(prefab, g.transform);
            m.transform.localPosition = Vector3.zero;
            m.transform.localRotation = Quaternion.Euler(Random.Range(-3f, 3f), 0, Random.Range(-4f, 4f));
            float esc = cofre ? 1f : 0.85f;
            m.transform.localScale = Vector3.one * esc;
            Bounds b0 = Modelos.Limites(m);
            m.transform.position = m.transform.position + Vector3.up * (pos.y - b0.min.y - 0.06f);
            Cofre c0 = g.AddComponent<Cofre>();
            foreach (Transform t in m.GetComponentsInChildren<Transform>())
            {
                if (t.name.StartsWith("Tapa"))
                {
                    c0.tapa = t;
                }
            }
        }
        else
        {
            m = Modelos.Crear("Vegetacion/treasure_chest", g.transform, pos - Vector3.up * 0.05f, 0.6f, Random.Range(0f, 360f));
        }
        if (m == null)
        {
            Formas.Pieza(PrimitiveType.Cube, g.transform, new Vector3(0, 0.4f, 0), new Vector3(0.9f, 0.8f, 0.9f), new Color(0.55f, 0.38f, 0.22f));
        }
        Bounds b = Modelos.Limites(g);
        BoxCollider c = g.AddComponent<BoxCollider>();
        c.center = g.transform.InverseTransformPoint(b.center);
        c.size = new Vector3(Mathf.Max(0.6f, b.size.x), Mathf.Max(0.5f, b.size.y), Mathf.Max(0.6f, b.size.z));
        Interactuable it = g.AddComponent<Interactuable>();
        it.tipo = "caja";
        it.texto = texto;
        it.dato = cosa;
        it.numero = cantidad;
    }

    public void CrearDiario(Vector3 pos, int numero, bool botella)
    {
        GameObject g = new GameObject("Diario");
        g.transform.SetParent(cosas);
        g.transform.position = pos + Vector3.up * 0.1f;
        g.transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
        if (botella)
        {
            GameObject b = Formas.Pieza(PrimitiveType.Cylinder, g.transform, Vector3.zero, new Vector3(0.14f, 0.2f, 0.14f), new Color(0.25f, 0.55f, 0.35f));
            b.GetComponent<Renderer>().sharedMaterial = Materiales.Mate(new Color(0.25f, 0.55f, 0.35f), 0.95f);
            b.transform.localRotation = Quaternion.Euler(0, 0, 80);
            Formas.Pieza(PrimitiveType.Cylinder, g.transform, new Vector3(-0.24f, 0.02f, 0), new Vector3(0.06f, 0.05f, 0.06f), new Color(0.6f, 0.45f, 0.3f)).transform.localRotation = Quaternion.Euler(0, 0, 80);
        }
        else
        {
            GameObject libro = Modelos.Crear("Vegetacion/binder_notebook", g.transform, pos + Vector3.up * 0.01f, 0.05f, Random.Range(0f, 360f));
            if (libro != null)
            {
                Bounds bl = Modelos.Limites(libro);
                float mayor = Mathf.Max(bl.size.x, bl.size.z);
                if (mayor > 0.01f)
                {
                    libro.transform.localScale = libro.transform.localScale * (0.32f / mayor);
                }
                bl = Modelos.Limites(libro);
                libro.transform.position = libro.transform.position + Vector3.up * (pos.y + 0.005f - bl.min.y);
            }
            else
            {
                Formas.Pieza(PrimitiveType.Cube, g.transform, Vector3.zero, new Vector3(0.34f, 0.07f, 0.44f), new Color(0.45f, 0.15f, 0.12f));
            }
        }
        GameObject luz = new GameObject("Brillo");
        luz.transform.SetParent(g.transform, false);
        luz.transform.localPosition = new Vector3(0, 0.5f, 0);
        Light l = luz.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 2.5f;
        Grafica.Puntual(l, 12f);
        l.color = new Color(1f, 0.85f, 0.55f);

        SphereCollider c = g.AddComponent<SphereCollider>();
        c.radius = 0.6f;
        c.isTrigger = true;
        Interactuable it = g.AddComponent<Interactuable>();
        it.tipo = "diario";
        it.numero = numero;
        it.texto = botella ? "Leer el mensaje de la botella" : "Leer diario";
    }

    void CrearBarco()
    {
        GameObject prefab = Resources.Load<GameObject>("Cabina/GaviotaCabina");
        Vector3 haciaMar = new Vector3(posBarco.x, 0, posBarco.z).normalized;
        Vector3 proa = Quaternion.Euler(0, 62f, 0) * -haciaMar;
        if (prefab != null)
        {
            GameObject barco = Instantiate(prefab, cosas);
            barco.name = "Barco Gaviota";
            Vector3 lugar = posBarco - haciaMar * 2f;
            float suelo = AlturaReal(lugar.x, lugar.z);
            barco.transform.position = new Vector3(lugar.x, suelo - 0.25f, lugar.z);
            barco.transform.rotation = Quaternion.LookRotation(-proa) * Quaternion.Euler(-7f, 0, 27f);
            Material cascoMat = Resources.Load<Material>("Faro/Mat_red_plaster_weathered");
            Material techoMat = Resources.Load<Material>("Faro/Mat_rusty_painted_metal");
            foreach (MeshRenderer mr in barco.GetComponentsInChildren<MeshRenderer>(true))
            {
                Material[] ms = mr.sharedMaterials;
                bool cambio = false;
                for (int k = 0; k < ms.Length; k++)
                {
                    if (ms[k] == null)
                    {
                        continue;
                    }
                    string mn = ms[k].name.ToLower();
                    if (mn.Contains("pintura") && techoMat != null)
                    {
                        ms[k] = techoMat;
                        cambio = true;
                    }
                }
                if (cambio)
                {
                    mr.sharedMaterials = ms;
                }
            }
            for (int k = 0; k < 7; k++)
            {
                Vector3 lado = Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * Vector3.Cross(Vector3.up, proa);
                Vector3 pr = barco.transform.position + proa * Random.Range(-4f, 4f) + lado * Random.Range(2.2f, 3.4f) * (k % 2 == 0 ? 1f : -1f);
                float alto = Random.Range(0.4f, 0.9f);
                Modelos.Crear(k % 2 == 0 ? "Vegetacion/rock_moss_set_01" : "Vegetacion/rock_09", cosas, Suelo(pr.x, pr.z) - Vector3.up * alto * 0.4f, alto, Random.Range(0f, 360f));
            }
            Transform mastil = null;
            foreach (Transform t in barco.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.StartsWith("Vidrio") && Random.value < 0.7f)
                {
                    t.gameObject.SetActive(false);
                }
                if (n.StartsWith("Charco") || n.StartsWith("Obenque") || n.StartsWith("LuzNav") || n.StartsWith("FarolLlama") || n.StartsWith("Prop_") || n.StartsWith("Pared_") || n.StartsWith("Techo_"))
                {
                    t.gameObject.SetActive(false);
                }
                if (n.StartsWith("Mastil"))
                {
                    mastil = t;
                }
            }
            if (mastil != null)
            {
                Vector3 caida = posBarco + proa * 3f + Vector3.Cross(Vector3.up, proa) * 4.5f;
                mastil.SetParent(cosas, true);
                mastil.position = new Vector3(caida.x, AlturaReal(caida.x, caida.z) + 0.1f, caida.z);
                mastil.rotation = Quaternion.LookRotation(Vector3.up, proa) * Quaternion.Euler(0, 0, 0);
                mastil.rotation = Quaternion.FromToRotation(mastil.up, Quaternion.Euler(0, 30f, 0) * proa) * mastil.rotation;
            }
            foreach (MeshRenderer mr in barco.GetComponentsInChildren<MeshRenderer>())
            {
                if (mr.name.StartsWith("Vidrio") || mr.name.StartsWith("Limpia") || mr.name.StartsWith("Colgante"))
                {
                    continue;
                }
                MeshFilter mf = mr.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    MeshCollider mc = mr.gameObject.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                }
            }
        }

        Material tablaMat = Resources.Load<Material>("Cabina/Mat_weathered_planks");
        for (int i = 0; i < 10; i++)
        {
            Vector2 off = Random.insideUnitCircle * 10f;
            Vector3 p = Suelo(posBarco.x + off.x, posBarco.z + off.y);
            GameObject tabla = Formas.Pieza(PrimitiveType.Cube, cosas, p + Vector3.up * 0.03f, new Vector3(0.22f, 0.05f, Random.Range(0.9f, 2.4f)), colorMadera);
            tabla.transform.rotation = Quaternion.Euler(Random.Range(-6f, 6f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
            if (tablaMat != null)
            {
                tabla.GetComponent<Renderer>().sharedMaterial = tablaMat;
            }
        }
        string[] restos = { "Vegetacion/wooden_crate_02", "Vegetacion/metal_jerrycan", "Vegetacion/lifebuoy", "Vegetacion/ocean_buoy", "Vegetacion/wooden_barrels_01", "Vegetacion/fishermans_hat", "Vegetacion/rubber_boots" };
        float[] altos = { 0.55f, 0.45f, 0.12f, 0.6f, 0.95f, 0.12f, 0.35f };
        for (int i = 0; i < restos.Length; i++)
        {
            Vector3 p = PuntoDePlaya(Random.Range(236f, 262f), Random.Range(0.4f, 1.6f));
            GameObject r = Modelos.Crear(restos[i], cosas, p - Vector3.up * 0.08f, altos[i], Random.Range(0f, 360f));
            if (r != null)
            {
                r.transform.Rotate(Random.Range(-8f, 8f), 0, Random.Range(-12f, 12f));
            }
        }
        CrearCaja(PuntoDePlaya(250f, 1.6f), "pieza_radio", 1, "Abrir cofre del Gaviota");
        CrearDiario(PuntoDePlaya(257f, 1.3f), 0, true);
        CrearCaja(PuntoDePlaya(240f, 1.7f), "fibra", 3, "Abrir caja con cuerdas");
    }

    void CrearCampamento()
    {
        GameObject c = new GameObject("Campamento del farero");
        c.transform.SetParent(cosas);
        c.transform.position = posCampamento;
        c.transform.rotation = Quaternion.Euler(0, 200f, 0);
        GameObject tienda = null;
        if (tienda != null)
        {
            tienda.transform.localRotation = Quaternion.identity;
            foreach (Renderer rt in tienda.GetComponentsInChildren<Renderer>())
            {
                Material[] ms = rt.sharedMaterials;
                for (int q = 0; q < ms.Length; q++)
                {
                    if (ms[q] != null && ms[q].GetColor("_BaseColor").r > 0.6f)
                    {
                        ms[q] = Materiales.Mate(new Color(0.42f, 0.4f, 0.3f), 0.05f);
                    }
                }
                rt.sharedMaterials = ms;
            }
            Modelos.ColisionDeMalla(tienda);
        }
        Vector3 pf = c.transform.TransformPoint(new Vector3(0, 0, 3f));
        Modelos.Crear("Vegetacion/stone_fire_pit", cosas, Suelo(pf.x, pf.z), 0.35f, 0f);
        Vector3 pb = c.transform.TransformPoint(new Vector3(-2.2f, 0, -0.5f));
        Modelos.Crear("Supervivencia/barrel", cosas, Suelo(pb.x, pb.z), 0.9f, 0f);
        Vector3 pr = c.transform.TransformPoint(new Vector3(2.4f, 0, 0.5f));
        Modelos.Crear("Vegetacion/dead_tree_trunk", cosas, Suelo(pr.x, pr.z) - Vector3.up * 0.1f, 0.6f, 30f);
        Vector3 pt = c.transform.TransformPoint(new Vector3(1.6f, 0, 3.2f));
        GameObject tronco = Formas.Pieza(PrimitiveType.Cylinder, cosas, Suelo(pt.x, pt.z) + Vector3.up * 0.2f, new Vector3(0.45f, 0.8f, 0.45f), colorMadera);
        tronco.transform.rotation = c.transform.rotation * Quaternion.Euler(90f, 0, 0);

        Vector3 pc = c.transform.TransformPoint(new Vector3(-1.8f, 0, 1.2f));
        CrearCaja(Suelo(pc.x, pc.z), "pieza_radio", 1, "Abrir la caja del farero");
        Vector3 pd = c.transform.TransformPoint(new Vector3(0.4f, 0, 1.8f));
        CrearDiario(Suelo(pd.x, pd.z), 1, false);
    }

    void CrearManantial()
    {
        GameObject m = new GameObject("Manantial");
        m.transform.SetParent(cosas);
        Vector3 centro = CentroLagoMundo();
        posManantial = centro;
        m.transform.position = centro;

        int lados = 64;
        List<Vector3> v = new List<Vector3>();
        List<Vector2> uv = new List<Vector2>();
        List<int> tri = new List<int>();
        v.Add(new Vector3(0, -0.05f, 0));
        uv.Add(new Vector2(0.5f, 0.5f));
        for (int i = 0; i < lados; i++)
        {
            float a = i / (float)lados * Mathf.PI * 2f;
            float r = (RadioLago(a) + 0.6f) * escala;
            v.Add(new Vector3(Mathf.Cos(a) * r, -0.05f, Mathf.Sin(a) * r));
            uv.Add(new Vector2(Mathf.Cos(a) * r / 12f, Mathf.Sin(a) * r / 12f));
        }
        for (int i = 0; i < lados; i++)
        {
            tri.Add(0);
            tri.Add(1 + (i + 1) % lados);
            tri.Add(1 + i);
        }
        Mesh malla = new Mesh();
        malla.SetVertices(v);
        malla.SetUVs(0, uv);
        malla.SetTriangles(tri, 0);
        malla.RecalculateNormals();
        malla.RecalculateTangents();
        malla.RecalculateBounds();
        GameObject agua = new GameObject("AguaLago");
        agua.transform.SetParent(m.transform, false);
        agua.AddComponent<MeshFilter>().sharedMesh = malla;
        MeshRenderer mr = agua.AddComponent<MeshRenderer>();
        Material mat = Resources.Load<Material>("Cabina/Mat_Rio");
        if (mat == null)
        {
            mat = Materiales.Mate(new Color(0.04f, 0.14f, 0.13f), 0.95f);
        }
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Corriente cor = agua.AddComponent<Corriente>();
        cor.lento = true;

        string[] rocas = { "Vegetacion/rock_moss_set_01", "Vegetacion/rock_moss_set_02", "Vegetacion/rock_09", "Vegetacion/rock_07" };
        for (int i = 0; i < 14; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = (RadioLago(a) + Random.Range(-0.3f, 1.2f)) * escala;
            float x = centro.x + Mathf.Cos(a) * r;
            float z = centro.z + Mathf.Sin(a) * r;
            float alto = Random.Range(0.5f, 1.4f);
            Modelos.Crear(rocas[Random.Range(0, rocas.Length)], m.transform, new Vector3(x, Altura(x, z) - alto * 0.35f, z), alto, Random.Range(0f, 360f));
        }
        string[] plantas = { "Vegetacion/fern_02", "Vegetacion/calathea_orbifolia_01", "Vegetacion/fern_02" };
        for (int i = 0; i < 34; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = (RadioLago(a) + Random.Range(0.4f, 3.5f)) * escala;
            float x = centro.x + Mathf.Cos(a) * r;
            float z = centro.z + Mathf.Sin(a) * r;
            Modelos.Crear(plantas[Random.Range(0, plantas.Length)], m.transform, new Vector3(x, Altura(x, z) - 0.05f, z), Random.Range(0.6f, 1.3f), Random.Range(0f, 360f));
        }
        for (int i = 0; i < 9; i++)
        {
            float a = Random.Range(0f, Mathf.PI * 2f);
            float r = RadioLago(a) * escala * Random.Range(0.15f, 0.75f);
            GameObject hoja = new GameObject("Nenufar");
            hoja.transform.SetParent(m.transform, false);
            hoja.transform.localPosition = new Vector3(Mathf.Cos(a) * r, -0.03f, Mathf.Sin(a) * r);
            hoja.transform.localRotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            Formas.Pieza(PrimitiveType.Cylinder, hoja.transform, Vector3.zero, new Vector3(Random.Range(0.35f, 0.6f), 0.004f, Random.Range(0.35f, 0.6f)), new Color(0.16f, 0.32f, 0.12f));
        }

        float radioInteraccion = 9.5f * escala;
        SphereCollider col = m.AddComponent<SphereCollider>();
        col.radius = radioInteraccion;
        col.isTrigger = true;
        Interactuable it = m.AddComponent<Interactuable>();
        it.tipo = "agua";
        it.texto = "Beber agua dulce";
        Vector3 pd = centro + new Vector3(RadioLago(0f) * escala + 2.5f, 0, 1f);
        CrearDiario(Suelo(pd.x, pd.z), 2, false);
    }

    void CrearFaro()
    {
        GameObject prefab = Resources.Load<GameObject>("Faro/Faro");
        Vector3 haciaCentro = -new Vector3(posFaro.x, 0, posFaro.z).normalized;
        if (prefab == null)
        {
            CrearFaroViejo();
            return;
        }
        GameObject f = Instantiate(prefab, cosas);
        f.name = "Faro";
        float minimo = 999f;
        for (int k = 0; k < 12; k++)
        {
            float ang = k * Mathf.PI / 6f;
            minimo = Mathf.Min(minimo, AlturaReal(posFaro.x + Mathf.Cos(ang) * 3.4f, posFaro.z + Mathf.Sin(ang) * 3.4f));
        }
        f.transform.position = new Vector3(posFaro.x, minimo - 0.15f, posFaro.z);
        f.transform.rotation = Quaternion.LookRotation(haciaCentro);
        faro = f.transform;
        foreach (Transform t in f.GetComponentsInChildren<Transform>())
        {
            if (t.name.StartsWith("Lampara"))
            {
                lamparaFaro = t.gameObject;
            }
        }

        GameObject letrero = Resources.Load<GameObject>("Faro/Letrero");
        Vector3 lugar = posFaro + haciaCentro * 9f + Vector3.Cross(Vector3.up, haciaCentro) * 2.5f;
        if (letrero != null)
        {
            GameObject l = Instantiate(letrero, cosas);
            l.name = "LetreroAlcyone";
            l.transform.position = new Vector3(lugar.x, AlturaReal(lugar.x, lugar.z) - 0.35f, lugar.z);
            l.transform.rotation = Quaternion.LookRotation(haciaCentro) * Quaternion.Euler(0, Random.Range(-12f, 12f), Random.Range(-4f, 4f));
        }
        Vector3 pd = lugar + Vector3.Cross(Vector3.up, haciaCentro) * 1.6f + haciaCentro * 0.6f;
        CrearDiario(Suelo(pd.x, pd.z), 3, false);
        for (int i = 0; i < 6; i++)
        {
            float ang = Random.Range(0f, Mathf.PI * 2f);
            Vector3 p = posFaro + new Vector3(Mathf.Cos(ang), 0, Mathf.Sin(ang)) * Random.Range(4.5f, 8f);
            GameObject r = Modelos.Crear("Vegetacion/rock_moss_set_01", cosas, Suelo(p.x, p.z) - Vector3.up * 0.3f, Random.Range(0.5f, 1.1f), Random.Range(0f, 360f));
            if (r != null)
            {
                r.name = "RocaFaro";
            }
        }
    }

    void CrearFaroViejo()
    {
        GameObject f = new GameObject("Faro");
        f.transform.SetParent(cosas);
        f.transform.position = posFaro + Vector3.down * 0.5f;
        faro = f.transform;
        float y = 0;
        for (int i = 0; i < 4; i++)
        {
            float ancho = 3.2f - i * 0.3f;
            Formas.Pieza(PrimitiveType.Cylinder, f.transform, new Vector3(0, y + 1.5f, 0), new Vector3(ancho, 1.5f, ancho), i % 2 == 0 ? new Color(0.9f, 0.9f, 0.86f) : new Color(0.7f, 0.15f, 0.12f));
            y = y + 3f;
        }
        lamparaFaro = Formas.PiezaBrillante(PrimitiveType.Sphere, f.transform, new Vector3(0, y + 1f, 0), Vector3.one * 1.1f, new Color(0.25f, 0.22f, 0.15f));
        CrearDiario(Suelo(posFaro.x + 3f, posFaro.z - 3f), 3, false);
    }

    public void NuevoDia()
    {
        foreach (Interactuable a in arbustos)
        {
            if (a != null)
            {
                a.numero = 0;
                a.transform.localScale = Vector3.one;
            }
        }
        for (int i = 0; i < 10; i++)
        {
            CrearRama(PuntoAlAzar(0.6f, 14f, 3f));
        }
        for (int i = 0; i < 5; i++)
        {
            CrearPiedra(PuntoAlAzar(0.6f, 18f, 3f));
        }
        for (int i = 0; i < 10 && lugaresPalmas.Count > 0; i++)
        {
            Vector3 p = lugaresPalmas[Random.Range(0, lugaresPalmas.Count)];
            Vector2 off = Random.insideUnitCircle * 2.5f;
            CrearCoco(Suelo(p.x + off.x, p.z + off.y));
        }
    }

    public void Restos()
    {
        for (int i = 0; i < 14; i++)
        {
            CrearRama(PuntoDePlaya(Random.Range(0f, 360f), 1.6f));
        }
        for (int i = 0; i < 8; i++)
        {
            CrearCoco(PuntoDePlaya(Random.Range(0f, 360f), 1.6f));
        }
        CrearCaja(PuntoDePlaya(Random.Range(200f, 300f), 1.6f), "madera", 4, "Abrir caja que trajo la marea");
        CrearCaja(PuntoDePlaya(Random.Range(0f, 90f), 1.6f), "fibra", 4, "Abrir caja que trajo la marea");
    }

    public void EncenderFaro()
    {
        if (lamparaFaro == null)
        {
            return;
        }
        lamparaFaro.GetComponent<Renderer>().sharedMaterial = Materiales.Brillante(new Color(4f, 3.4f, 1.8f));
        Light l = lamparaFaro.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 60f;
        Grafica.Puntual(l, 3000f);
        l.color = new Color(1f, 0.85f, 0.55f);
        GameObject giro = new GameObject("HacesFaro");
        giro.transform.SetParent(lamparaFaro.transform, false);
        giro.AddComponent<Girar>().velocidad = 24f;
        for (int k = 0; k < 2; k++)
        {
            GameObject haz = new GameObject("Haz");
            haz.transform.SetParent(giro.transform, false);
            haz.transform.localRotation = Quaternion.Euler(4f, k * 180f, 0);
            Light s = haz.AddComponent<Light>();
            s.type = LightType.Spot;
            s.spotAngle = 9f;
            s.innerSpotAngle = 3f;
            s.range = 900f;
            s.color = new Color(1f, 0.9f, 0.7f);
            Grafica.Puntual(s, 4000000f);
            UnityEngine.Rendering.HighDefinition.HDAdditionalLightData hd = s.GetComponent<UnityEngine.Rendering.HighDefinition.HDAdditionalLightData>();
            if (hd != null)
            {
                hd.volumetricDimmer = 1.5f;
            }
        }
    }
}
