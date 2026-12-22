using System; using System.IO;
static class Mathf { public const float PI=3.14159274f;
 public static float Pow(float a,float b){return (float)Math.Pow(a,b);} public static float Max(float a,float b){return Math.Max(a,b);} public static int Max(int a,int b){return Math.Max(a,b);}
 public static float Min(float a,float b){return Math.Min(a,b);} public static int Min(int a,int b){return Math.Min(a,b);} public static float Abs(float a){return Math.Abs(a);}
 public static float Sin(float a){return (float)Math.Sin(a);} public static float Cos(float a){return (float)Math.Cos(a);} public static float Exp(float a){return (float)Math.Exp(a);}
 public static float Clamp01(float a){return Math.Max(0f,Math.Min(1f,a));} public static float Lerp(float a,float b,float t){return a+(b-a)*Clamp01(t);} public static float Sqrt(float a){return (float)Math.Sqrt(a);}
 public static float Floor(float a){return (float)Math.Floor(a);} public static float Clamp(float a,float b,float c){return Math.Max(b,Math.Min(c,a));} public static float Repeat(float t,float l){return t-(float)Math.Floor(t/l)*l;} public static int RoundToInt(float a){return (int)Math.Round(a);} }
class AudioClip { string n; int fs; public static AudioClip Create(string n,int l,int c,int f,bool s){ return new AudioClip{n=n,fs=f}; }
 public void SetData(float[] d,int o){ using(var w=new BinaryWriter(File.Create(n+".wav"))){ int b=d.Length*2; w.Write(new char[]{'R','I','F','F'}); w.Write(36+b); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(fs); w.Write(fs*2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(b); foreach(var x in d) w.Write((short)(Math.Max(-1f,Math.Min(1f,x))*32767)); } Console.WriteLine(n+" "+(d.Length/(float)fs)+" s"); } }
class Sonidos {
    const int fs = 22050;
    System.Random azar = new System.Random(7);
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

static void Main(){ var s=new Sonidos(); s.CancionDia(); s.CancionNoche(); s.CancionMarea(); s.CancionMenu(); s.CancionFinal(); s.Oleaje(); s.Viento(); s.Grillos(); s.Fuego(); s.Estatica(); s.GolpeSeco(); s.ArbolCae(); s.Fabricado(); s.Crujido(); s.Tragos(); s.Maullido(); s.GenTrueno(); s.GenSusto(); s.GenPagina(); }
}
