using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;

public class Exportar
{
    float radio = 275f;
    float escala = 1.45f;
    Vector2[] rio = { new Vector2(-55f, 15f), new Vector2(-80f, 32f), new Vector2(-108f, 38f), new Vector2(-135f, 30f), new Vector2(-160f, 40f), new Vector2(-190f, 48f), new Vector2(-225f, 52f) };
    public static Vector2 centroLago = new Vector2(-55f, 15f);
    float nivelLago = -999f;
    public Vector3 Suelo(float x, float z) { return new Vector3(x, Altura(x, z), z); }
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
    static void Mapa(string nombre, System.Func<float, float, float> f)
    {
        using (BinaryWriter w = new BinaryWriter(File.Create("salida/" + nombre + ".f32")))
            for (int j = 0; j <= 680; j++)
                for (int i = 0; i <= 680; i++)
                    w.Write(f(i - 340f, j - 340f));
    }
    static string P(string n, Vector3 v)
    {
        return "\"" + n + "\": [" + v.x.ToString("R") + ", " + v.y.ToString("R") + ", " + v.z.ToString("R") + "]";
    }
    public static void Todo()
    {
        System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Directory.CreateDirectory("salida");
        Exportar e = new Exportar();
        float k = e.escala;
        Mapa("alturas", e.Altura);
        Mapa("playa", (x, z) => Mathf.PerlinNoise(x * 0.05f, z * 0.05f));
        Mapa("manchas", (x, z) => Mathf.PerlinNoise(x * 0.03f + 7f, z * 0.03f + 3f));
        Mapa("cima", (x, z) => Mathf.PerlinNoise(x * 0.06f, z * 0.06f));
        Mapa("selva", (x, z) => Mathf.PerlinNoise(x * 0.009f + 50f, z * 0.009f + 20f));
        List<string> l = new List<string>();
        l.Add(P("inicio", e.PuntoDePlaya(268f, 1.8f)));
        l.Add(P("barco", e.PuntoDePlaya(245f, 0.5f)));
        l.Add(P("caja", e.PuntoDePlaya(15f, 1.5f)));
        l.Add(P("cofre_gaviota", e.PuntoDePlaya(250f, 1.6f)));
        l.Add(P("diario_0", e.PuntoDePlaya(257f, 1.3f)));
        l.Add(P("caja_cuerdas", e.PuntoDePlaya(240f, 1.7f)));
        l.Add(P("campamento", e.BuscarPlano(22f * k, 30f * k, 22f, 8f)));
        l.Add(P("faro", e.BuscarCima(50f * k, 70f * k)));
        l.Add(P("lago", new Vector3(centroLago.x * k, e.NivelLago(), centroLago.y * k)));
        l.Add(P("selva", e.BuscarPlano(-40f * k, -105f * k, 40f, 6f)));
        l.Add(P("bunker", e.BuscarPlano(15f * k, -70f * k, 30f, 9f)));
        l.Add(P("manglar", e.Suelo(-212f * k, 50f * k)));
        l.Add(P("cueva_1", e.BuscarPlano(-95f * k, -40f * k, 30f, 3f)));
        l.Add(P("cueva_2", e.BuscarPlano(25f * k, 115f * k, 30f, 3f)));
        string radios = "";
        for (int i = 0; i < 64; i++) radios += (i > 0 ? ", " : "") + e.RadioLago(i / 64f * Mathf.PI * 2f).ToString("R");
        l.Add("\"radios_lago\": [" + radios + "]");
        File.WriteAllText("salida/lugares.json", "{\n" + string.Join(",\n", l) + "\n}\n");
        Debug.Log("EXPORTADO");
    }
}
