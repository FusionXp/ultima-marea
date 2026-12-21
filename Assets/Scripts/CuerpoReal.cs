using UnityEngine;

public class CuerpoReal : MonoBehaviour
{
    public Brazos brazos;
    public bool cabezaVisible = false;
    public bool manosActivas = true;
    public float velocidad = 0f;
    public Transform camara;
    public bool poseCine = false;
    public float inclinacion = 0f;
    public float cadera = 0f;
    public float rodilla = 0f;
    public Vector3 caderaPunto;
    public Vector3 adelanteCine = Vector3.forward;

    Animator animador;
    Transform cabeza;
    Transform cuello;
    Mano der;
    Mano izq;
    Renderer[] pelo;
    Transform pelvis;
    Transform musloDer;
    Transform musloIzq;
    Transform piernaDer;
    Transform piernaIzq;
    float empujeAtras = 0f;
    Vector3 baseLocal;
    bool baseLista = false;

    class Mano
    {
        public bool derecha;
        public Transform hombro;
        public Transform codo;
        public Transform hueso;
        public Transform[] dedos = new Transform[12];
        public Transform[] pulgar = new Transform[3];
        public Quaternion[] reposoDedos = new Quaternion[12];
        public Quaternion[] reposoPulgar = new Quaternion[3];
        public Vector3 dedosLocal;
        public Vector3 palmaLocal;
        public float largoPalma;
        public float peso;
    }

    void Awake()
    {
        animador = GetComponent<Animator>();
        cabeza = animador.GetBoneTransform(HumanBodyBones.Head);
        cuello = animador.GetBoneTransform(HumanBodyBones.Neck);
        pelvis = animador.GetBoneTransform(HumanBodyBones.Hips);
        musloDer = animador.GetBoneTransform(HumanBodyBones.RightUpperLeg);
        musloIzq = animador.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
        piernaDer = animador.GetBoneTransform(HumanBodyBones.RightLowerLeg);
        piernaIzq = animador.GetBoneTransform(HumanBodyBones.LeftLowerLeg);
        der = NuevaMano(true);
        izq = NuevaMano(false);

        System.Collections.Generic.List<Renderer> lista = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            string n = r.name.ToLower();
            if (n.Contains("hair") || n.Contains("short0") || n.Contains("eyebrow") || n.Contains("eyelash") || n.Contains("high-poly") || n.Contains("eye"))
            {
                lista.Add(r);
            }
        }
        pelo = lista.ToArray();
    }

    Mano NuevaMano(bool derecha)
    {
        Mano m = new Mano();
        m.derecha = derecha;
        m.hombro = animador.GetBoneTransform(derecha ? HumanBodyBones.RightUpperArm : HumanBodyBones.LeftUpperArm);
        m.codo = animador.GetBoneTransform(derecha ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm);
        m.hueso = animador.GetBoneTransform(derecha ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        int inicio = derecha ? (int)HumanBodyBones.RightIndexProximal : (int)HumanBodyBones.LeftIndexProximal;
        for (int i = 0; i < 12; i++)
        {
            m.dedos[i] = animador.GetBoneTransform((HumanBodyBones)(inicio + i));
            if (m.dedos[i] != null)
            {
                m.reposoDedos[i] = m.dedos[i].localRotation;
            }
        }
        int inicioPulgar = derecha ? (int)HumanBodyBones.RightThumbProximal : (int)HumanBodyBones.LeftThumbProximal;
        for (int i = 0; i < 3; i++)
        {
            m.pulgar[i] = animador.GetBoneTransform((HumanBodyBones)(inicioPulgar + i));
            if (m.pulgar[i] != null)
            {
                m.reposoPulgar[i] = m.pulgar[i].localRotation;
            }
        }
        if (m.hueso != null && m.dedos[0] != null && m.dedos[3] != null && m.dedos[9] != null)
        {
            Vector3 medio = m.dedos[3].position - m.hueso.position;
            Vector3 traves = m.dedos[0].position - m.dedos[9].position;
            Vector3 d = m.hueso.InverseTransformDirection(medio).normalized;
            Vector3 t = m.hueso.InverseTransformDirection(traves);
            t = (t - Vector3.Dot(t, d) * d).normalized;
            Vector3 palma = Vector3.Cross(d, t).normalized;
            if (!derecha)
            {
                palma = -palma;
            }
            m.dedosLocal = d;
            m.palmaLocal = palma;
        }
        return m;
    }

    void Update()
    {
        animador.SetFloat("Velocidad", velocidad, 0.15f, Time.deltaTime);
    }

    float Escala()
    {
        return transform.lossyScale.x;
    }

    bool Agarre(Mano m, out Vector3 punto, out Vector3 dedosDir, out Vector3 palmaDir, out string tipo)
    {
        punto = Vector3.zero;
        dedosDir = Vector3.forward;
        palmaDir = Vector3.down;
        tipo = "palo";
        Transform cam = brazos.transform;
        Transform fijo = m.derecha ? brazos.fijoDer : brazos.fijoIzq;
        Transform objeto = m.derecha ? brazos.objetoDer : brazos.objetoIzq;
        Vector3 eje;
        Vector3 palma;

        if (fijo != null)
        {
            tipo = brazos.tipoFijo;
            punto = fijo.position;
            if (tipo == "suelo")
            {
                palma = -fijo.up;
                Vector3 adelante = fijo.forward;
                adelante = (adelante - Vector3.Dot(adelante, palma) * palma).normalized;
                dedosDir = adelante;
                palmaDir = palma;
                return true;
            }
            Vector3 afuera = fijo.up;
            Vector3 frente = fijo.forward;
            Vector3 tangente = Vector3.Cross(frente, afuera).normalized;
            if (Vector3.Dot(tangente, Vector3.up) > 0f)
            {
                tangente = -tangente;
            }
            float b = brazos.anguloPalma * Mathf.Deg2Rad;
            palma = (frente * Mathf.Cos(b) + tangente * Mathf.Sin(b)).normalized;
            eje = -afuera;
        }
        else
        {
            if (objeto == null)
            {
                return false;
            }
            float agarre = m.derecha ? brazos.agarreDer : brazos.agarreIzq;
            eje = objeto.up;
            punto = objeto.position + eje * agarre;
            palma = m.derecha ? -cam.right : cam.right;
            palma = palma + cam.forward * brazos.palmaAdelante;
        }

        palma = (palma - Vector3.Dot(palma, eje) * eje).normalized;
        if (m.derecha)
        {
            dedosDir = Vector3.Cross(eje, palma).normalized;
        }
        else
        {
            dedosDir = Vector3.Cross(palma, eje).normalized;
        }
        palmaDir = palma;
        return true;
    }

    void BrazoIK(Mano m, Vector3 muñeca, Vector3 polo, float peso)
    {
        Quaternion hombroAntes = m.hombro.rotation;
        Quaternion codoAntes = m.codo.rotation;

        Vector3 s = m.hombro.position;
        float a = Vector3.Distance(s, m.codo.position);
        float b = Vector3.Distance(m.codo.position, m.hueso.position);
        Vector3 dir = muñeca - s;
        float d = Mathf.Clamp(dir.magnitude, Mathf.Abs(a - b) + 0.001f, a + b - 0.001f);
        dir = dir.normalized;
        float cosA = (a * a + d * d - b * b) / (2f * a * d);
        cosA = Mathf.Clamp(cosA, -1f, 1f);
        float largo = a * cosA;
        float alto = a * Mathf.Sqrt(1f - cosA * cosA);
        Vector3 haciaPolo = polo - s;
        haciaPolo = haciaPolo - Vector3.Dot(haciaPolo, dir) * dir;
        if (haciaPolo.sqrMagnitude < 0.0001f)
        {
            haciaPolo = Vector3.down;
        }
        haciaPolo.Normalize();
        Vector3 codoNuevo = s + dir * largo + haciaPolo * alto;

        m.hombro.rotation = Quaternion.FromToRotation(m.codo.position - s, codoNuevo - s) * m.hombro.rotation;
        Vector3 objetivo = s + dir * d;
        m.codo.rotation = Quaternion.FromToRotation(m.hueso.position - m.codo.position, objetivo - m.codo.position) * m.codo.rotation;

        m.hombro.rotation = Quaternion.Slerp(hombroAntes, m.hombro.rotation, peso);
        m.codo.rotation = Quaternion.Slerp(codoAntes, m.codo.rotation, peso);
    }

    void Girar(Mano m, Quaternion deseada, float peso)
    {
        Transform antebrazo = m.hueso.parent;
        Vector3 eje = (m.hueso.position - antebrazo.position).normalized;
        Quaternion diferencia = deseada * Quaternion.Inverse(m.hueso.rotation);
        Vector3 v = new Vector3(diferencia.x, diferencia.y, diferencia.z);
        Vector3 p = Vector3.Dot(v, eje) * eje;
        Quaternion giro = new Quaternion(p.x, p.y, p.z, diferencia.w);
        float largo = Mathf.Sqrt(giro.x * giro.x + giro.y * giro.y + giro.z * giro.z + giro.w * giro.w);
        if (largo > 0.0001f)
        {
            giro = new Quaternion(giro.x / largo, giro.y / largo, giro.z / largo, giro.w / largo);
            antebrazo.rotation = Quaternion.Slerp(Quaternion.identity, giro, 0.5f * peso) * antebrazo.rotation;
        }
        m.hueso.rotation = Quaternion.Slerp(m.hueso.rotation, deseada, peso);
    }

    public static bool diagDedos = false;

    void Cerrar(Mano m, Vector3 palma, float peso, float cierre)
    {
        bool diag = diagDedos;
        for (int i = 0; i < 12; i++)
        {
            if (m.dedos[i] != null)
            {
                m.dedos[i].localRotation = m.reposoDedos[i];
            }
        }
        for (int i = 0; i < 3; i++)
        {
            if (m.pulgar[i] != null)
            {
                m.pulgar[i].localRotation = m.reposoPulgar[i];
            }
        }
        palma = (m.hueso.rotation * m.palmaLocal).normalized;
        float[] angulos = { 82f, 95f, 60f };
        for (int f = 0; f < 4; f++)
        {
            float extra = 1f + f * 0.06f;
            for (int j = 0; j < 3; j++)
            {
                Transform hueso = m.dedos[f * 3 + j];
                if (hueso == null || hueso.childCount == 0)
                {
                    continue;
                }
                Vector3 dir = (hueso.GetChild(0).position - hueso.position).normalized;
                Vector3 eje = Vector3.Cross(dir, palma);
                if (eje.sqrMagnitude < 0.0001f)
                {
                    continue;
                }
                hueso.rotation = Quaternion.AngleAxis(angulos[j] * peso * cierre * extra, eje.normalized) * hueso.rotation;
                if (diag && f == 1)
                {
                    Vector3 despues = (hueso.GetChild(0).position - hueso.position).normalized;
                    Debug.Log("DEDO " + (m.derecha ? "DER" : "IZQ") + " j=" + j + " hijo=" + hueso.GetChild(0).name + " antes=" + dir.ToString("F2") + " despues=" + despues.ToString("F2") + " palma=" + palma.ToString("F2") + " ang=" + (angulos[j] * peso * cierre * extra) + " dot=" + Vector3.Dot(despues, palma).ToString("F2"));
                }
            }
        }
        float[] angulosPulgar = { 25f, 35f, 30f };
        for (int j = 0; j < 3; j++)
        {
            Transform hueso = m.pulgar[j];
            if (hueso == null || hueso.childCount == 0)
            {
                continue;
            }
            Vector3 dir = (hueso.GetChild(0).position - hueso.position).normalized;
            Vector3 eje = Vector3.Cross(dir, palma);
            if (eje.sqrMagnitude < 0.0001f)
            {
                continue;
            }
            hueso.rotation = Quaternion.AngleAxis(angulosPulgar[j] * peso * cierre, eje.normalized) * hueso.rotation;
        }
    }

    void Resolver(Mano m, float peso)
    {
        m.peso = peso;
        if (m.hombro == null || m.codo == null || m.hueso == null || m.dedos[3] == null)
        {
            return;
        }
        bool reposo = !poseCine && Juego.instancia != null && Juego.instancia.estado == Estado.Jugando;
        if (peso < 0.01f && !reposo)
        {
            return;
        }
        float esc = Escala();
        float largoPalma = Vector3.Distance(m.hueso.position, m.dedos[3].position);
        Vector3 lado = m.derecha ? transform.right : -transform.right;

        Vector3 muñeca = m.hombro.position - transform.up * 0.5f * esc + lado * 0.07f * esc + transform.forward * 0.03f * esc;
        Vector3 dedosDir = (-transform.up + transform.forward * 0.12f).normalized;
        Vector3 palmaDir = -lado;
        Vector3 polo = m.hombro.position - transform.forward * 0.35f * esc + lado * 0.15f * esc - transform.up * 0.2f * esc;
        float cierre = 0.45f;
        string tipo = "reposo";

        Vector3 punto;
        Vector3 dedosG;
        Vector3 palmaG;
        string tipoG;
        if (peso >= 0.01f && Agarre(m, out punto, out dedosG, out palmaG, out tipoG))
        {
            float grosor = tipoG == "suelo" ? 0.022f : brazos.grosorMango;
            Vector3 muñecaG = punto - dedosG * largoPalma * brazos.puntoPalma - palmaG * grosor;
            Vector3 poloG = m.hombro.position + lado * 0.35f * esc - transform.up * 0.45f * esc - transform.forward * 0.1f * esc;
            if (tipoG == "suelo")
            {
                poloG = m.hombro.position + lado * 0.45f * esc - transform.up * 0.3f * esc;
            }
            float cierreG = brazos.cierre * brazos.cierrePalo;
            if (tipoG == "suelo")
            {
                cierreG = 0.12f;
            }
            if (tipoG == "palo")
            {
                palmaG = Quaternion.AngleAxis(m.derecha ? brazos.giroPalma : -brazos.giroPalma, dedosG) * palmaG;
            }
            float t = reposo ? peso : 1f;
            muñeca = Vector3.Lerp(muñeca, muñecaG, t);
            dedosDir = Vector3.Slerp(dedosDir, dedosG, t).normalized;
            palmaDir = Vector3.Slerp(palmaDir, palmaG, t).normalized;
            polo = Vector3.Lerp(polo, poloG, t);
            cierre = Mathf.Lerp(cierre, cierreG, t);
            tipo = tipoG;
        }
        else if (!reposo)
        {
            return;
        }
        float pesoIK = reposo ? 1f : peso;

        BrazoIK(m, muñeca, polo, pesoIK);
        palmaDir = (palmaDir - Vector3.Dot(palmaDir, dedosDir) * dedosDir).normalized;
        Quaternion deseada = Quaternion.LookRotation(dedosDir, palmaDir) * Quaternion.Inverse(Quaternion.LookRotation(m.dedosLocal, m.palmaLocal));
        Girar(m, deseada, pesoIK);
        Cerrar(m, palmaDir, pesoIK, cierre);
        if (tipo == "palo" && m.derecha && peso > 0.01f)
        {
            AcomodarHacha(m, peso);
        }
    }

    Transform hachaVisual;

    void AcomodarHacha(Mano m, float peso)
    {
        Transform objeto = brazos.objetoDer;
        if (objeto == null)
        {
            return;
        }
        if (hachaVisual == null || hachaVisual.parent != objeto)
        {
            hachaVisual = objeto.Find("HachaReal");
        }
        if (hachaVisual == null || m.dedos[0] == null || m.dedos[9] == null || m.dedos[3] == null)
        {
            return;
        }
        float esc = Escala();
        Vector3 dedosW = (m.dedos[3].position - m.hueso.position).normalized;
        Vector3 palmaW = m.hueso.rotation * m.palmaLocal;
        Vector3 eje = m.dedos[0].position - m.dedos[9].position;
        eje = (eje - Vector3.Dot(eje, dedosW) * dedosW).normalized;
        if (Vector3.Dot(eje, brazos.transform.up) < 0f)
        {
            eje = -eje;
        }
        Vector3 frente = (dedosW - Vector3.Dot(dedosW, eje) * eje).normalized;
        float largoPalma = Vector3.Distance(m.hueso.position, m.dedos[3].position);
        Vector3 centro = m.hueso.position + dedosW * largoPalma * brazos.puntoPalma + palmaW * brazos.desplazaHacha * esc;
        Quaternion rot = Quaternion.LookRotation(frente, eje) * Quaternion.Euler(brazos.inclinaHacha, brazos.giroHacha, 0);
        Vector3 arriba = rot * Vector3.up;
        Vector3 pos = centro - arriba * brazos.agarreHacha;
        hachaVisual.position = Vector3.Lerp(hachaVisual.position, pos, peso);
        hachaVisual.rotation = Quaternion.Slerp(hachaVisual.rotation, rot, peso);
    }

    public Vector3 PosCabeza()
    {
        return cabeza != null ? cabeza.position : transform.position + Vector3.up * 1.6f;
    }

    void PoseCine()
    {
        Vector3 adelante = adelanteCine;
        adelante.y = 0f;
        adelante.Normalize();
        Vector3 derecha = Vector3.Cross(Vector3.up, adelante).normalized;
        transform.rotation = Quaternion.AngleAxis(-inclinacion, derecha) * Quaternion.LookRotation(adelante, Vector3.up);
        Vector3 eje = transform.right;
        Transform[] muslos = { musloDer, musloIzq };
        Transform[] piernas = { piernaDer, piernaIzq };
        for (int i = 0; i < 2; i++)
        {
            if (muslos[i] != null)
            {
                muslos[i].rotation = Quaternion.AngleAxis(-cadera, eje) * muslos[i].rotation;
            }
            if (piernas[i] != null)
            {
                piernas[i].rotation = Quaternion.AngleAxis(rodilla, eje) * piernas[i].rotation;
            }
        }
        if (pelvis != null)
        {
            transform.position = transform.position + (caderaPunto - pelvis.position);
        }
    }

    void LateUpdate()
    {
        if (poseCine)
        {
            PoseCine();
        }
        else
        {
            AlejarCuello();
        }
        if (brazos != null && manosActivas)
        {
            Resolver(der, brazos.pesoDer);
            Resolver(izq, brazos.pesoIzq);
        }
        if (diagDedos)
        {
            diagDedos = false;
            Transform t = der.dedos[3];
            if (t != null && t.childCount > 0)
            {
                Debug.Log("DEDO final " + (t.GetChild(0).position - t.position).normalized.ToString("F2") + " palmaReal=" + (der.hueso.rotation * der.palmaLocal).normalized.ToString("F2") + " palmaCam=" + (camara != null ? camara.InverseTransformDirection(der.hueso.rotation * der.palmaLocal).ToString("F2") : "-") + " dedosCam=" + (camara != null ? camara.InverseTransformDirection((der.dedos[3].position - der.hueso.position).normalized).ToString("F2") : "-"));
            }
        }
        if (cabeza != null)
        {
            cabeza.localScale = cabezaVisible ? Vector3.one : Vector3.one * 0.001f;
        }
        if (cuello != null)
        {
            cuello.localScale = cabezaVisible ? Vector3.one : Vector3.one * 0.001f;
        }
        foreach (Renderer r in pelo)
        {
            if (r != null)
            {
                r.shadowCastingMode = cabezaVisible ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }
        }
    }

    void AlejarCuello()
    {
        if (!baseLista)
        {
            baseLocal = new Vector3(0f, -0.02f, -0.1f);
            baseLista = true;
        }
        transform.localPosition = baseLocal;
        if (cabezaVisible || camara == null || cuello == null)
        {
            empujeAtras = 0f;
            return;
        }
        float limiteEmpuje = 0.3f;
        if (brazos != null && (brazos.fijoDer != null || brazos.fijoIzq != null || brazos.pesoDer > 0.5f || brazos.pesoIzq > 0.5f))
        {
            limiteEmpuje = 0.12f;
        }
        Vector3 adelante = camara.forward;
        adelante.y = 0f;
        if (adelante.sqrMagnitude < 0.0001f)
        {
            adelante = camara.up;
            adelante.y = 0f;
        }
        adelante.Normalize();
        float delante = Vector3.Dot(cuello.position - camara.position, adelante);
        float limite = -0.13f;
        float falta = delante - limite;
        float objetivo = Mathf.Clamp(falta, 0f, limiteEmpuje);
        empujeAtras = Mathf.Lerp(empujeAtras, objetivo, Mathf.Clamp01(Time.deltaTime * 12f));
        transform.position = transform.position - adelante * empujeAtras;
    }
}
