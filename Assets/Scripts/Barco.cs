using UnityEngine;

public class Barco : MonoBehaviour
{
    public float golpe = 0f;
    public float hundir = 0f;
    float pitch = 0f;
    float roll = 0f;

    void Update()
    {
        if (Mar.instancia == null)
        {
            return;
        }
        Vector3 p = transform.position;
        Vector3 f = transform.forward * 5f;
        Vector3 l = transform.right * 2f;
        float centro = Mar.instancia.AlturaOla(p.x, p.z);
        float proa = Mar.instancia.AlturaOla(p.x + f.x, p.z + f.z);
        float popa = Mar.instancia.AlturaOla(p.x - f.x, p.z - f.z);
        float babor = Mar.instancia.AlturaOla(p.x - l.x, p.z - l.z);
        float estribor = Mar.instancia.AlturaOla(p.x + l.x, p.z + l.z);
        float objetivoPitch = Mathf.Atan2(popa - proa, 10f) * Mathf.Rad2Deg;
        float objetivoRoll = Mathf.Atan2(babor - estribor, 4f) * Mathf.Rad2Deg + golpe;
        pitch = Mathf.Lerp(pitch, objetivoPitch, Time.deltaTime * 2f);
        roll = Mathf.Lerp(roll, objetivoRoll, Time.deltaTime * 2f);
        float y = Mathf.Lerp(p.y, centro - 0.5f - hundir, Time.deltaTime * 3f);
        transform.position = new Vector3(p.x, y, p.z);
        float giro = transform.eulerAngles.y;
        transform.rotation = Quaternion.Euler(pitch, giro, roll);
    }
}
