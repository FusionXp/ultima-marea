using UnityEngine;

public class CamaraDebug : MonoBehaviour
{
    public Vector3 desfase = new Vector3(0.6f, 0.1f, 0.5f);
    public Vector3 mirar = new Vector3(0f, -0.3f, 0.45f);

    void LateUpdate()
    {
        Camera principal = Camera.main;
        if (principal == null || principal.transform == transform)
        {
            return;
        }
        Transform c = principal.transform;
        transform.position = c.TransformPoint(desfase);
        transform.rotation = Quaternion.LookRotation(c.TransformPoint(mirar) - transform.position, c.up);
    }
}
