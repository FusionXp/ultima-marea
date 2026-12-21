using System.Collections.Generic;
using UnityEngine;

public class Fogata : MonoBehaviour
{
    public static List<Fogata> todas = new List<Fogata>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        todas.Clear();
    }

    Light luz;
    float semilla;

    void Start()
    {
        todas.Add(this);
        semilla = Random.Range(0f, 100f);
        GameObject pozo = Modelos.Crear("Vegetacion/stone_fire_pit", transform, transform.position, 0.35f, Random.Range(0f, 360f));
        if (pozo == null)
        {
            Color piedra = new Color(0.4f, 0.38f, 0.36f);
            Mesh malla = Formas.MallaRoca(Random.Range(1, 50));
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f;
                Formas.Roca(transform, new Vector3(Mathf.Cos(a) * 0.7f, 0.05f, Mathf.Sin(a) * 0.7f), 0.25f, malla, piedra);
            }
        }
        for (int i = 0; i < 3; i++)
        {
            GameObject leña = Formas.Pieza(PrimitiveType.Cylinder, transform, new Vector3(0, 0.15f, 0), new Vector3(0.12f, 0.45f, 0.12f), new Color(0.35f, 0.22f, 0.12f));
            leña.transform.localRotation = Quaternion.Euler(70f, i * 120f, 0);
        }
        Formas.PiezaBrillante(PrimitiveType.Sphere, transform, new Vector3(0, 0.12f, 0), new Vector3(0.5f, 0.15f, 0.5f), new Color(1.5f, 0.5f, 0.1f));

        GameObject fuego = new GameObject("Fuego");
        fuego.transform.SetParent(transform, false);
        fuego.transform.localPosition = new Vector3(0, 0.2f, 0);
        ParticleSystem ps = fuego.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.5f, 0.1f), new Color(1f, 0.8f, 0.3f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        var emision = ps.emission;
        emision.rateOverTime = 40f;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 10f;
        forma.radius = 0.25f;
        forma.rotation = new Vector3(-90f, 0, 0);
        var color = ps.colorOverLifetime;
        color.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 0.6f), new GradientColorKey(new Color(0.3f, 0.1f, 0.05f), 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
        color.color = g;
        var tam = ps.sizeOverLifetime;
        tam.enabled = true;
        tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.2f));
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Materiales.Particula(Color.white);
        ps.Play();

        GameObject humo = new GameObject("Humo");
        humo.transform.SetParent(transform, false);
        humo.transform.localPosition = new Vector3(0, 1f, 0);
        ParticleSystem ph = humo.AddComponent<ParticleSystem>();
        ph.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var mh = ph.main;
        mh.startLifetime = new ParticleSystem.MinMaxCurve(3f, 5f);
        mh.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        mh.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        mh.startColor = new Color(0.5f, 0.5f, 0.5f, 0.25f);
        mh.simulationSpace = ParticleSystemSimulationSpace.World;
        var eh = ph.emission;
        eh.rateOverTime = 6f;
        var fh = ph.shape;
        fh.shapeType = ParticleSystemShapeType.Cone;
        fh.angle = 12f;
        fh.radius = 0.2f;
        fh.rotation = new Vector3(-90f, 0, 0);
        var th = ph.sizeOverLifetime;
        th.enabled = true;
        th.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.5f, 1, 2.5f));
        var ch = ph.colorOverLifetime;
        ch.enabled = true;
        Gradient gh = new Gradient();
        gh.SetKeys(new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.6f, 0.2f), new GradientAlphaKey(0f, 1f) });
        ch.color = gh;
        ph.GetComponent<ParticleSystemRenderer>().sharedMaterial = Materiales.ParticulaAlfa();
        ph.Play();

        GameObject l = new GameObject("Luz");
        l.transform.SetParent(transform, false);
        l.transform.localPosition = new Vector3(0, 1f, 0);
        luz = l.AddComponent<Light>();
        luz.type = LightType.Point;
        luz.range = 12f;
        luz.color = new Color(1f, 0.6f, 0.25f);
        luz.shadows = LightShadows.Soft;
        Grafica.Puntual(luz, 200f);

        AudioSource a2 = gameObject.AddComponent<AudioSource>();
        a2.clip = Sonidos.instancia.clipFuego;
        a2.loop = true;
        a2.spatialBlend = 1f;
        a2.maxDistance = 18f;
        a2.rolloffMode = AudioRolloffMode.Linear;
        a2.volume = 0.7f;
        a2.Play();
    }

    void OnDestroy()
    {
        todas.Remove(this);
    }

    void Update()
    {
        luz.intensity = 170f + Mathf.PerlinNoise(Time.time * 6f, semilla) * 120f;
        if (Mar.instancia.nivel > transform.position.y + 0.1f)
        {
            Interfaz.instancia.Aviso("El agua apagó una fogata.");
            Destroy(gameObject);
        }
    }

    public static bool HayFuegoCerca(Vector3 p, float distancia)
    {
        foreach (Fogata f in todas)
        {
            if (f != null && Vector3.Distance(f.transform.position, p) < distancia)
            {
                return true;
            }
        }
        return false;
    }
}
