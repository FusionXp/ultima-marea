using System.Collections;
using UnityEngine;

public static class Efectos
{
    public static void Particulas(Vector3 pos, Color color, int cantidad, float velocidad, float tam, float gravedad)
    {
        GameObject g = new GameObject("Particulas");
        g.transform.position = pos;
        ParticleSystem ps = g.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false;
        main.duration = 0.2f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velocidad * 0.5f, velocidad);
        main.startSize = new ParticleSystem.MinMaxCurve(tam * 0.5f, tam);
        main.startColor = color;
        main.gravityModifier = gravedad;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        var emision = ps.emission;
        emision.rateOverTime = 0;
        emision.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)cantidad) });
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Sphere;
        forma.radius = 0.2f;
        var tamVida = ps.sizeOverLifetime;
        tamVida.enabled = true;
        tamVida.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = Materiales.ParticulaAlfa();
        ps.Play();
        Object.Destroy(g, 3f);
    }

    public static void Volar(GameObject g)
    {
        foreach (Collider c in g.GetComponentsInChildren<Collider>())
        {
            Object.Destroy(c);
        }
        Interactuable it = g.GetComponent<Interactuable>();
        if (it != null)
        {
            Object.Destroy(it);
        }
        Juego.instancia.StartCoroutine(VolarA(g));
    }

    static IEnumerator VolarA(GameObject g)
    {
        Vector3 inicio = g.transform.position;
        Vector3 escala = g.transform.localScale;
        float t = 0;
        while (t < 1f && g != null)
        {
            t = t + Time.deltaTime / 0.3f;
            Transform cam = Jugador.instancia.camara.transform;
            Vector3 destino = cam.position + cam.forward * 0.35f - cam.up * 0.25f + cam.right * 0.15f;
            float s = t * t;
            g.transform.position = Vector3.Lerp(inicio, destino, s) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.3f;
            g.transform.localScale = escala * (1f - s * 0.8f);
            yield return null;
        }
        if (g != null)
        {
            Object.Destroy(g);
        }
    }

    public static IEnumerator Aparecer(Transform t, float duracion)
    {
        Vector3 final = t.localScale;
        float k = 0;
        while (k < 1f && t != null)
        {
            k = k + Time.unscaledDeltaTime / duracion;
            float rebote = 1f + Mathf.Sin(k * Mathf.PI) * 0.08f;
            t.localScale = final * Mathf.Min(1f, k) * rebote;
            yield return null;
        }
        if (t != null)
        {
            t.localScale = final;
        }
    }
}
