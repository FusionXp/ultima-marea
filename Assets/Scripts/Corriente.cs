using UnityEngine;

public class Corriente : MonoBehaviour
{
    Material mat;
    public bool lento = false;

    void Start()
    {
        mat = GetComponent<MeshRenderer>().material;
    }

    void Update()
    {
        if (mat != null)
        {
            mat.SetTextureOffset("_BaseColorMap", lento ? new Vector2(Time.time * 0.01f, Time.time * 0.007f) : new Vector2(Mathf.Sin(Time.time * 0.3f) * 0.05f, -Time.time * 0.35f));
        }
    }
}
