using UnityEngine;

/// Parpadeo suave de velas / fuego de horno. Barato: un Perlin por frame, sin asignaciones.
[RequireComponent(typeof(Light))]
public class ParpadeoLuz : MonoBehaviour
{
    public bool fuego = false;
    [Range(0f, 1f)] public float amplitud = 0.25f;
    public float velocidad = 3.5f;

    Light luz;
    float baseIntensidad, semilla;

    void Awake()
    {
        luz = GetComponent<Light>();
        baseIntensidad = luz.intensity;
        semilla = Random.value * 100f;
        if (fuego) { amplitud = Mathf.Max(amplitud, 0.35f); velocidad = Mathf.Max(velocidad, 6f); }
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(semilla, Time.time * velocidad);
        luz.intensity = baseIntensidad * (1f - amplitud + n * amplitud * 2f);
    }
}
