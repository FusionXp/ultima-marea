using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public class Reloj : MonoBehaviour
{
    public static Reloj instancia;

    public float hora = 7f;
    public int dia = 1;
    public float duracionDia = 540f;
    public bool corriendo = false;
    public float relampago = 0f;
    public Light sol;
    public Light luna;
    public Transform estrellas;
    public System.Action alNuevoDia;

    int ultimoDia = 1;

    void Awake()
    {
        instancia = this;
    }

    void Update()
    {
        if (corriendo)
        {
            hora = hora + 24f / duracionDia * Time.deltaTime;
            if (hora >= 24f)
            {
                hora = hora - 24f;
                dia++;
            }
        }
        if (hora >= 6f && dia != ultimoDia)
        {
            ultimoDia = dia;
            if (alNuevoDia != null)
            {
                alNuevoDia();
            }
        }
        Aplicar();
    }

    public float Luz01()
    {
        float s = Mathf.Sin((hora - 6f) / 12f * Mathf.PI);
        return Mathf.Clamp01(s * 2.5f + 0.25f);
    }

    public bool EsDeNoche()
    {
        return hora < 5.5f || hora >= 19f;
    }

    public void Aplicar()
    {
        float s = Mathf.Sin((hora - 6f) / 12f * Mathf.PI);
        float luz = Luz01();
        float tarde = Mathf.Clamp01(1f - Mathf.Abs(s) * 4f);

        sol.transform.rotation = Quaternion.Euler((hora / 24f) * 360f - 90f, 160f, 0f);
        sol.enabled = s > -0.25f;
        sol.color = new Color(1f, 0.97f, 0.92f);
        sol.intensity = 110000f;

        luna.transform.rotation = Quaternion.Euler((hora / 24f) * 360f + 90f, 160f, 0f);
        relampago = Mathf.MoveTowards(relampago, 0f, Time.deltaTime * 5f);
        luna.enabled = s < 0.15f || relampago > 0.01f;
        luna.intensity = 0.6f + relampago * relampago * 2500f;
        luna.shadows = sol.enabled ? LightShadows.None : LightShadows.Soft;

        Camera cam = Camera.main;
        if (Grafica.niebla != null)
        {
            float distancia = Mathf.Lerp(320f, 900f, luz);
            distancia = Mathf.Lerp(distancia, 220f, tarde);
            Grafica.niebla.meanFreePath.Override(distancia);
            Color tono = Color.Lerp(new Color(0.75f, 0.82f, 1f), new Color(0.9f, 0.93f, 1f), luz);
            tono = Color.Lerp(tono, new Color(1f, 0.85f, 0.7f), tarde * 0.6f);
            Grafica.niebla.albedo.Override(tono);
        }

        if (estrellas != null)
        {
            estrellas.gameObject.SetActive(luz < 0.4f);
            if (cam != null)
            {
                estrellas.position = cam.transform.position;
            }
        }
    }

    public string Texto()
    {
        int h = Mathf.FloorToInt(hora);
        int m = Mathf.FloorToInt((hora - h) * 60f);
        return "Día " + dia + "   " + h.ToString("00") + ":" + m.ToString("00");
    }
}
