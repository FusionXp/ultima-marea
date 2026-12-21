using UnityEngine;

public class MostrarDeFrente : MonoBehaviour
{
    public float distancia = 25f;
    Renderer render;

    void Start()
    {
        render = GetComponent<Renderer>();
    }

    void Update()
    {
        Camera cam = Camera.main;
        if (cam == null || render == null)
        {
            return;
        }
        Vector3 hacia = cam.transform.position - transform.position;
        bool deFrente = Vector3.Dot(transform.forward, hacia) < 0;
        render.enabled = deFrente && hacia.magnitude < distancia;
    }
}
