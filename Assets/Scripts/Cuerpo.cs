using UnityEngine;

public class Cuerpo : MonoBehaviour
{
    public float velocidad = 0f;
    public bool visible = true;
    public bool cabezaVisible = false;
    public float mirarAbajo = 0f;
    GameObject cabeza;

    Transform torso;
    Transform piernaIzq;
    Transform piernaDer;
    float paso = 0f;

    CuerpoReal real;

    public CuerpoReal Real()
    {
        return real;
    }

    void Start()
    {
        GameObject modelo = Resources.Load<GameObject>("Personaje/Nico/NicoListo");
        if (modelo == null)
        {
            modelo = Resources.Load<GameObject>("Personaje/RemyListo");
        }
        if (modelo == null)
        {
            modelo = Resources.Load<GameObject>("Personaje/Remy");
        }
        RuntimeAnimatorController ctrl = Resources.Load<RuntimeAnimatorController>("Personaje/Jugador");
        if (modelo != null && ctrl != null)
        {
            GameObject g = Instantiate(modelo, transform);
            g.name = "CuerpoReal";
            g.transform.localPosition = new Vector3(0, -0.02f, -0.2f);
            g.transform.localRotation = Quaternion.identity;
            Bounds bb = Modelos.Limites(g);
            if (bb.size.y > 0.1f)
            {
                g.transform.localScale = g.transform.localScale * (1.74f / bb.size.y);
            }
            Animator a = g.GetComponent<Animator>();
            if (a == null)
            {
                a = g.AddComponent<Animator>();
            }
            a.runtimeAnimatorController = ctrl;
            a.applyRootMotion = false;
            Transform hueso = a.GetBoneTransform(HumanBodyBones.Head);
            if (hueso != null)
            {
                float alto = transform.InverseTransformPoint(hueso.position).y + 0.02f;
                if (alto > 0.5f)
                {
                    g.transform.localScale = g.transform.localScale * (1.52f / alto);
                }
            }
            g.transform.localPosition = new Vector3(0, -0.02f, -0.1f);
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            real = g.AddComponent<CuerpoReal>();
            real.brazos = GetComponentInChildren<Brazos>();
            if (real.brazos != null)
            {
                real.camara = real.brazos.transform;
            }
            if (real.brazos != null)
            {
                real.brazos.OcultarMallas();
            }
            return;
        }
        Color camisa = new Color(0.22f, 0.36f, 0.5f);
        Color pantalon = new Color(0.55f, 0.48f, 0.36f);
        Color zapato = new Color(0.25f, 0.18f, 0.12f);
        Color piel = new Color(0.87f, 0.66f, 0.5f);

        torso = new GameObject("Torso").transform;
        torso.SetParent(transform, false);
        torso.localPosition = new Vector3(0, 1.17f, -0.2f);
        Formas.Pieza(PrimitiveType.Capsule, torso, Vector3.zero, new Vector3(0.44f, 0.3f, 0.26f), camisa);
        Formas.Pieza(PrimitiveType.Cube, torso, new Vector3(0, -0.24f, 0), new Vector3(0.4f, 0.07f, 0.25f), new Color(0.3f, 0.22f, 0.15f));

        cabeza = new GameObject("Cabeza");
        cabeza.transform.SetParent(transform, false);
        cabeza.transform.localPosition = new Vector3(0, 1.62f, -0.12f);
        Formas.Pieza(PrimitiveType.Sphere, cabeza.transform, Vector3.zero, new Vector3(0.24f, 0.28f, 0.25f), piel);
        Formas.Pieza(PrimitiveType.Sphere, cabeza.transform, new Vector3(0, 0.07f, -0.02f), new Vector3(0.26f, 0.2f, 0.27f), new Color(0.2f, 0.13f, 0.08f));
        Formas.Pieza(PrimitiveType.Cylinder, cabeza.transform, new Vector3(0, -0.17f, 0), new Vector3(0.12f, 0.06f, 0.12f), piel);

        piernaIzq = Pierna("PiernaIzq", -0.11f, pantalon, zapato);
        piernaDer = Pierna("PiernaDer", 0.11f, pantalon, zapato);
    }

    Transform Pierna(string nombre, float x, Color pantalon, Color zapato)
    {
        Transform p = new GameObject(nombre).transform;
        p.SetParent(transform, false);
        p.localPosition = new Vector3(x, 0.92f, -0.17f);
        Formas.Pieza(PrimitiveType.Capsule, p, new Vector3(0, -0.44f, 0), new Vector3(0.16f, 0.45f, 0.16f), pantalon);
        Formas.Pieza(PrimitiveType.Cube, p, new Vector3(0, -0.88f, 0.05f), new Vector3(0.13f, 0.09f, 0.27f), zapato);
        return p;
    }

    void Update()
    {
        if (real != null)
        {
            real.gameObject.SetActive(visible || cabezaVisible);
            real.velocidad = velocidad;
            real.cabezaVisible = cabezaVisible;
            if (!real.poseCine)
            {
                real.transform.localRotation = Quaternion.identity;
            }
            if (!cabezaVisible)
            {
                float atras = Mathf.Clamp01(mirarAbajo / 70f) * 0.16f;
                real.transform.localPosition = new Vector3(0, -0.02f, -0.1f - atras);
            }
            return;
        }
        if (torso == null)
        {
            return;
        }
        torso.gameObject.SetActive(visible);
        piernaIzq.gameObject.SetActive(visible);
        piernaDer.gameObject.SetActive(visible);
        cabeza.SetActive(cabezaVisible);

        paso = paso + Time.deltaTime * velocidad * 1.9f;
        float amplitud = Mathf.Clamp01(velocidad / 4f) * 32f;
        piernaIzq.localRotation = Quaternion.Slerp(piernaIzq.localRotation, Quaternion.Euler(Mathf.Sin(paso) * amplitud, 0, 0), Time.deltaTime * 12f);
        piernaDer.localRotation = Quaternion.Slerp(piernaDer.localRotation, Quaternion.Euler(-Mathf.Sin(paso) * amplitud, 0, 0), Time.deltaTime * 12f);
        torso.localRotation = Quaternion.Euler(Mathf.Clamp01(velocidad / 7f) * 6f, Mathf.Sin(paso) * 3f * Mathf.Clamp01(velocidad / 4f), 0);
    }
}
