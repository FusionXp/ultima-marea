using UnityEngine;

public class Cofre : MonoBehaviour
{
    public Transform tapa;
    public float angulo = -105f;
    float abierto = 0f;
    bool abriendo = false;
    Quaternion inicio;

    void Start()
    {
        if (tapa != null)
        {
            inicio = tapa.localRotation;
        }
    }

    public void Abrir()
    {
        if (!abriendo)
        {
            Sonidos.instancia.CofreAbrir();
        }
        abriendo = true;
    }

    public void Cerrar()
    {
        if (abriendo)
        {
            Sonidos.instancia.CofreCerrar();
        }
        abriendo = false;
    }

    void Update()
    {
        float objetivo = abriendo ? 1f : 0f;
        abierto = Mathf.MoveTowards(abierto, objetivo, Time.deltaTime * (abriendo ? 1.4f : 2.5f));
        if (tapa != null)
        {
            float k = Mathf.SmoothStep(0f, 1f, abierto);
            tapa.localRotation = inicio * Quaternion.Euler(angulo * k, 0, 0);
        }
    }
}
