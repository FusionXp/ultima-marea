using UnityEngine;

public class Necesidades : MonoBehaviour
{
    public static Necesidades instancia;

    public float vida = 100;
    public float hambre = 100;
    public float sed = 100;
    public float calor = 100;
    public float velocidadHambre = 0.1f;
    public float velocidadSed = 0.14f;
    public bool activo = false;
    public bool enRefugio = false;

    float esperaHambre = 0;
    float esperaSed = 0;
    float proximoAviso = 0;

    void Awake()
    {
        instancia = this;
    }

    void Update()
    {
        if (!activo)
        {
            return;
        }
        float dt = Time.deltaTime;

        if (esperaHambre > 0)
        {
            esperaHambre = esperaHambre - dt;
        }
        else
        {
            hambre = hambre - velocidadHambre * dt;
        }

        if (esperaSed > 0)
        {
            esperaSed = esperaSed - dt;
        }
        else
        {
            sed = sed - velocidadSed * dt;
        }

        Vector3 pos = Jugador.instancia.transform.position;
        bool fuego = Fogata.HayFuegoCerca(pos, 7f);
        bool frio = Reloj.instancia.EsDeNoche() || Jugador.instancia.EnAgua();
        if (fuego || enRefugio)
        {
            calor = calor + 6f * dt;
        }
        else if (frio)
        {
            calor = calor - 0.45f * dt;
        }
        else
        {
            calor = calor + 2f * dt;
        }

        hambre = Mathf.Clamp(hambre, 0, 100);
        sed = Mathf.Clamp(sed, 0, 100);
        calor = Mathf.Clamp(calor, 0, 100);

        float daño = 0;
        if (hambre <= 0)
        {
            daño = daño + 0.8f;
        }
        if (sed <= 0)
        {
            daño = daño + 1.2f;
        }
        if (calor <= 0)
        {
            daño = daño + 0.8f;
        }
        if (daño > 0)
        {
            vida = vida - daño * dt;
        }
        else if (hambre > 40 && sed > 40 && calor > 30)
        {
            vida = vida + 0.6f * dt;
        }
        vida = Mathf.Clamp(vida, 0, 100);

        proximoAviso = proximoAviso - dt;
        if (proximoAviso <= 0)
        {
            if (sed < 20)
            {
                Interfaz.instancia.Aviso("Tienes mucha sed. Bebe agua o come cocos.");
                proximoAviso = 30f;
            }
            else if (hambre < 20)
            {
                Interfaz.instancia.Aviso("Tienes hambre. Busca cocos o bayas.");
                proximoAviso = 30f;
            }
            else if (calor < 25)
            {
                Interfaz.instancia.Aviso("Tienes frío. Haz una fogata o ve a tu refugio.");
                proximoAviso = 30f;
            }
        }
    }

    public void Comer(float cantidad)
    {
        hambre = Mathf.Min(100, hambre + cantidad);
        esperaHambre = 20f;
    }

    public void Beber(float cantidad)
    {
        sed = Mathf.Min(100, sed + cantidad);
        esperaSed = 20f;
    }

    public void Dañar(float cantidad)
    {
        vida = vida - cantidad;
    }

    public void Curar(float cantidad)
    {
        vida = Mathf.Min(100, vida + cantidad);
    }
}
