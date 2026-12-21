using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

public class Mar : MonoBehaviour
{
    public static Mar instancia;

    public float nivel = 0f;
    public float nivelObjetivo = 0f;
    public float velocidad = 0.08f;
    public bool mareaFuerte = false;

    WaterSurface agua;
    float viento = 18f;

    void Awake()
    {
        instancia = this;
    }

    public void Crear()
    {
        agua = gameObject.AddComponent<WaterSurface>();
        agua.surfaceType = WaterSurfaceType.OceanSeaLake;
        agua.geometryType = WaterGeometryType.Infinite;
        agua.scriptInteractions = true;
        agua.timeMultiplier = 1f;
        agua.repetitionSize = 500f;
        agua.largeWindSpeed = viento;
        agua.largeChaos = 0.85f;
        agua.largeOrientationValue = 200f;
        agua.largeCurrentSpeedValue = 0.4f;
        agua.largeBand0Multiplier = 0.6f;
        agua.largeBand1Multiplier = 0.8f;
        agua.ripples = true;
        agua.ripplesWindSpeed = 8f;
        agua.ripplesChaos = 0.8f;
        agua.refractionColor = new Color(0.1f, 0.5f, 0.55f);
        agua.scatteringColor = new Color(0.02f, 0.28f, 0.33f);
        agua.absorptionDistance = 6f;
        agua.maxRefractionDistance = 2f;
        agua.startSmoothness = 0.95f;
        agua.endSmoothness = 0.85f;
        agua.foam = true;
        agua.simulationFoamAmount = 0.35f;
        agua.caustics = true;
        agua.causticsIntensity = 0.6f;
        agua.underWater = true;
        agua.volumeDepth = 60f;
        agua.tessellation = true;
        transform.position = new Vector3(0f, nivel, 0f);
    }

    public void VientoYa(float v)
    {
        viento = v;
        if (agua != null)
        {
            agua.largeWindSpeed = v;
        }
    }

    public float AlturaOla(float x, float z)
    {
        if (agua == null)
        {
            return nivel;
        }
        WaterSearchParameters p = new WaterSearchParameters();
        Vector3 punto = new Vector3(x, nivel, z);
        p.startPositionWS = punto;
        p.targetPositionWS = punto;
        p.error = 0.02f;
        p.maxIterations = 6;
        WaterSearchResult r;
        if (agua.ProjectPointOnWaterSurface(p, out r))
        {
            return r.projectedPositionWS.y;
        }
        return nivel;
    }

    void Update()
    {
        nivel = Mathf.MoveTowards(nivel, nivelObjetivo, velocidad * Time.deltaTime);
        transform.position = new Vector3(0f, nivel, 0f);

        float objetivo = mareaFuerte ? 48f : 18f;
        viento = Mathf.MoveTowards(viento, objetivo, Time.deltaTime * 0.8f);
        if (agua != null)
        {
            agua.largeWindSpeed = viento;
            agua.simulationFoamAmount = mareaFuerte ? 0.7f : 0.35f;
        }
    }
}
