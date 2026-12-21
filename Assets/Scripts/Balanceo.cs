using UnityEngine;

public class Balanceo : MonoBehaviour
{
    public float fuerza = 3f;
    public float velocidad = 1f;
    float fase;
    Quaternion inicio;

    void Start()
    {
        fase = Random.Range(0f, 10f);
        inicio = transform.localRotation;
    }

    void Update()
    {
        float t = Time.time * velocidad + fase;
        float extra = 1f;
        if (Mar.instancia != null && Mar.instancia.mareaFuerte)
        {
            extra = 3f;
        }
        transform.localRotation = inicio * Quaternion.Euler(Mathf.Sin(t) * fuerza * extra, 0, Mathf.Cos(t * 0.8f) * fuerza * extra);
    }
}
