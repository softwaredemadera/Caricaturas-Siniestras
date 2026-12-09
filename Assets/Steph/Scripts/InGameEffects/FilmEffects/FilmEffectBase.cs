using UnityEngine;

public abstract class FilmEffectBase : MonoBehaviour
{
    // Configuración que cada efecto proporcionará a la clase base
    protected abstract Vector2 SpawnIntervalRange { get; }
    protected abstract int MaxActiveEffects { get; }
    protected abstract int ActiveEffectsCount { get; }

    // Cada efecto define cómo crear su propio elemento
    protected abstract void SpawnEffect();

    // Permite ejecutar actualizaciones particulares de cada efecto
    protected virtual void UpdateEffect()
    {
    }

    private float nextEffectSpawnTime;
    private bool schedulerInitialized;

    protected virtual void OnEnable()
    {
        schedulerInitialized = false;
    }

    protected virtual void Update()
    {
        // Primero ejecutamos la lógica particular del efecto
        UpdateEffect();

        // Programamos la primera aparición
        if (!schedulerInitialized)
        {
            ScheduleNextSpawn();
            schedulerInitialized = true;
        }

        // Comprobamos si corresponde crear otro elemento
        if (Time.time >= nextEffectSpawnTime &&
            ActiveEffectsCount < MaxActiveEffects)
        {
            SpawnEffect();
            ScheduleNextSpawn();
        }
    }

    private void ScheduleNextSpawn()
    {
        nextEffectSpawnTime = Time.time +
            Random.Range(SpawnIntervalRange.x, SpawnIntervalRange.y);
    }
}
