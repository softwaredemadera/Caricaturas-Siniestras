
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class FilmScratchesEffect : MonoBehaviour
{
    // Referencia al contenedor UI donde se generarán las rayas.
    [Header("Referencias")]
    [SerializeField] private RectTransform scratchContainer;

    // Cantidad máxima de rayas que pueden estar activas simultáneamente.
    [Header("Cantidad")]
    [SerializeField] private int maxScratches = 4;

    // Rango aleatorio del grosor y la longitud de las rayas, en píxeles UI.
    [Header("Tamaño")]
    [SerializeField] private Vector2 widthRange = new Vector2(1f, 3f);
    [SerializeField] private Vector2 heightRange = new Vector2(100f, 400f);

    // Velocidad de desplazamiento de las rayas que atraviesan la pantalla.
    [Header("Barrido")]
    [Tooltip("Velocidad del barrido en píxeles por segundo.")]
    [SerializeField] private Vector2 speedRange = new Vector2(100f, 500f);

    // Determina la inclinación aleatoria de las rayas respecto a la vertical.
    [Tooltip("Inclinación máxima de las rayas, en grados.")]
    // Inclinación máxima de las rayas normales.
    [SerializeField] private float maxAngle = 3f;

    // Probabilidad de generar una raya más diagonal.
    [Range(0f, 1f)]
    [SerializeField] private float diagonalChance = 0.20f;

    // Rango de inclinación de las rayas diagonales.
    [SerializeField] private Vector2 diagonalAngleRange = new Vector2(6f, 12f);

    // Probabilidad de que una raya atraviese la pantalla.
    // Las rayas restantes tendrán un desplazamiento mínimo.
    [Range(0f, 1f)]
    [SerializeField] private float sweepChance = 0.75f;

    // Tiempo aleatorio entre la aparición de nuevas rayas.
    [Header("Aparición")]
    [SerializeField] private Vector2 intervalRange = new Vector2(0.25f, 1.8f);

    // Duración aleatoria de las rayas que no realizan barridos.
    [SerializeField] private Vector2 lifetimeRange = new Vector2(0.4f, 1.5f);

    // Transparencia máxima que pueden alcanzar las rayas.
    [SerializeField] private float maxAlpha = 0.5f;

    // Colores disponibles para las rayas, siguiendo la paleta de la película.
    [Header("Colores de la paleta")]
    [SerializeField]
    private Color[] scratchColors =
    {
        new Color(0.941f, 0.769f, 0.541f), // #F0C48A
        new Color(0.745f, 0.604f, 0.439f), // #BE9A70
        new Color(0.306f, 0.239f, 0.192f), // #4E3D31
        new Color(0.075f, 0.063f, 0.051f), // #13100D
        new Color(0.216f, 0.161f, 0.125f)  // #372920
    };

    // Lista que almacena todas las rayas que se encuentran activas.
    private readonly List<Scratch> scratches = new List<Scratch>();

    // Momento en el que debe aparecer la siguiente raya.
    private float nextSpawnTime;

    // Clase que almacena los componentes y propiedades individuales de cada raya.
    private class Scratch
    {
        public RectTransform rect;
        public Image image;
        public Sprite sprite;
        public Texture2D texture;

        // Posición inicial y dirección de desplazamiento de la raya.
        public Vector2 initialPosition;
        public Vector2 travelDirection;

        // Velocidad, distancia total y duración del movimiento.
        public float speed;
        public float travelDistance;
        public float lifetime;
        public float elapsed;

        // Transparencia individual de la raya.
        public float baseAlpha;

        public float flickerAmount;
        public float flickerSpeed;
        public float flickerOffset;

        // Desplazamiento horizontal adicional durante la vida de la raya.
        public float horizontalOffset;
    }

    private void Start()
    {
        // Si no se asignó un contenedor desde el Inspector,
        // intenta utilizar el RectTransform del mismo objeto.
        if (scratchContainer == null)
            scratchContainer = GetComponent<RectTransform>();

        // Comprueba que exista un contenedor válido.
        // Si no existe, muestra un error y desactiva el efecto.
        if (scratchContainer == null)
        {
            Debug.LogError("FilmScratchesEffect necesita un RectTransform como contenedor.");
            enabled = false;
            return;
        }

        // Programa la primera aparición utilizando un intervalo aleatorio.
        nextSpawnTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }

    private void Update()
    {
        // Actualiza la posición, transparencia y duración de las rayas activas.
        UpdateScratches();

        // Comprueba si corresponde generar una nueva raya.
        TrySpawnScratch();
    }

    private void UpdateScratches()
    {
        // Recorre las rayas desde el final para poder eliminarlas
        // de la lista sin afectar los índices que todavía faltan por procesar.
        for (int i = scratches.Count - 1; i >= 0; i--)
        {
            Scratch scratch = scratches[i];

            // Acumula el tiempo transcurrido desde la aparición de la raya.
            scratch.elapsed += Time.deltaTime;

            // Calcula el progreso de vida de la raya entre 0 y 1.
            float progress = Mathf.Clamp01(scratch.elapsed / scratch.lifetime);

            // Calcula cuánto se ha desplazado desde su posición inicial.
            // El movimiento se detiene al alcanzar la distancia establecida.
            float distanceMoved = Mathf.Min(
                scratch.speed * scratch.elapsed,
                scratch.travelDistance
            );

            // Actualiza la posición de la raya según su dirección y distancia recorrida.
            scratch.rect.anchoredPosition = scratch.initialPosition + scratch.travelDirection * distanceMoved;

            // Añade un desplazamiento lateral progresivo sin interrumpir la bajada.
            float lateralMovement = Mathf.SmoothStep(0f, 1f, progress);

            Vector2 position = scratch.rect.anchoredPosition;
            position.x += scratch.horizontalOffset * lateralMovement;

            scratch.rect.anchoredPosition = position;

            // Calcula una entrada y salida progresivas de la transparencia.
            float fadeIn = Mathf.Clamp01(progress / 0.15f);
            float fadeOut = Mathf.Clamp01((1f - progress) / 0.2f);

            // Utiliza el menor de los dos valores para evitar
            // que la raya aparezca o desaparezca de manera brusca.
            float envelope = Mathf.Min(fadeIn, fadeOut);

            float flicker = 1f - scratch.flickerAmount *
                Mathf.Abs(Mathf.Sin(
                    scratch.elapsed * scratch.flickerSpeed + scratch.flickerOffset));

            float alpha = envelope * flicker * scratch.baseAlpha;

            // Aplica la transparencia calculada a la imagen de la raya.
            Color color = scratch.image.color;
            color.a = alpha;
            scratch.image.color = color;

            // Cuando termina su tiempo de vida, elimina sus recursos
            // y la retira de la lista de rayas activas.
            if (scratch.elapsed >= scratch.lifetime)
            {
                DestroyScratch(scratch);
                scratches.RemoveAt(i);
            }
        }
    }

    private void TrySpawnScratch()
    {
        // Evita generar rayas antes del momento programado
        // o cuando ya se alcanzó la cantidad máxima permitida.
        if (Time.time < nextSpawnTime || scratches.Count >= maxScratches)
            return;

        // Genera una nueva raya.
        CreateScratch();

        // Programa la siguiente aparición con un intervalo aleatorio.
        nextSpawnTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }

    private void CreateScratch()
    {
        // Genera dimensiones aleatorias para la nueva raya.
        float width = Random.Range(widthRange.x, widthRange.y);
        float height = Random.Range(heightRange.x, heightRange.y);

        // Decide aleatoriamente si la raya atravesará la pantalla
        // o si permanecerá prácticamente en la misma zona.
        bool isSweep = Random.value < sweepChance;

        // Genera una inclinación normal para la mayoría de las rayas.
        float angleDegrees = Random.Range(-maxAngle, maxAngle);

        // Ocasionalmente genera una raya con mayor inclinación.
        if (Random.value < diagonalChance)
        {
            float diagonalAngle = Random.Range(diagonalAngleRange.x,diagonalAngleRange.y);

            // Alterna aleatoriamente la inclinación hacia la izquierda o derecha.
            angleDegrees = Random.value < 0.5f
                ? -diagonalAngle
                : diagonalAngle;
        }

        float angleRadians = angleDegrees * Mathf.Deg2Rad;

        Vector2 direction = new Vector2(
            Mathf.Sin(angleRadians),
            -Mathf.Cos(angleRadians)).normalized;

        // Las rayas de barrido reciben una velocidad aleatoria.
        // Las demás utilizan una velocidad muy baja.
        float speed = isSweep
            ? Random.Range(speedRange.x, speedRange.y)
            : Random.Range(2f, 12f);

        
        // Calcula la distancia necesaria para atravesar la pantalla.
        // Las rayas que no realizan barridos reciben un recorrido mínimo.
        float travelDistance = isSweep
            ? (scratchContainer.rect.height + height) / Mathf.Abs(direction.y)
            : Random.Range(0f, 10f);

        // Calcula cuánto tiempo necesita la raya para recorrer esa distancia.
        float travelTime = travelDistance / Mathf.Max(speed, 1f);

        // Los barridos permanecen activos durante el tiempo necesario
        // para completar su recorrido.
        // Las rayas casi estáticas utilizan una duración aleatoria.
        float lifetime = isSweep
            ? travelTime
            : Random.Range(lifetimeRange.x, lifetimeRange.y);

        // Crea un nuevo objeto UI con los componentes necesarios
        // para representar una raya dentro del Canvas.
        GameObject scratchObject = new GameObject(
            "FilmScratch",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        // Convierte el nuevo objeto en hijo del contenedor del efecto.
        scratchObject.transform.SetParent(scratchContainer, false);

        RectTransform rect = scratchObject.GetComponent<RectTransform>();
        Image image = scratchObject.GetComponent<Image>();

        // Configura los anclajes y el pivote para controlar
        // la posición de la raya mediante coordenadas locales.
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        // Aplica las dimensiones aleatorias de la raya.
        rect.sizeDelta = new Vector2(width, height);

        // Aplica la inclinación visual de la raya.
        rect.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);

        // Selecciona una posición horizontal aleatoria.
        float randomX = Random.Range(0f, scratchContainer.rect.width);

        // Las rayas de barrido comienzan por encima de la pantalla.
        // Las demás aparecen en una posición aleatoria dentro de ella.
        float startY = isSweep
            ? scratchContainer.rect.height + height * 0.5f
            : Random.Range(0f, scratchContainer.rect.height);

        Vector2 initialPosition = new Vector2(randomX, startY);
        rect.anchoredPosition = initialPosition;

        // Genera una textura individual para la raya.
        // Existe un 45 % de probabilidad de que tenga cortes o fragmentos.
        Texture2D texture = CreateScratchTexture(Random.value < 0.45f);

        // Convierte la textura generada en un Sprite que pueda utilizar la Image.
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, texture.width, texture.height),
            new Vector2(0.5f, 0.5f));

        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;

        // Evita que las rayas interfieran con los botones u otros elementos UI.
        image.raycastTarget = false;

        // Selecciona un color de la paleta y calcula una transparencia individual.
        Color scratchColor = ChooseScratchColor();
        float baseAlpha = Random.Range(maxAlpha * 0.45f, maxAlpha);

        // La raya comienza completamente transparente.
        scratchColor.a = 0f;
        image.color = scratchColor;

        // Guarda todas las propiedades de la nueva raya
        // para poder actualizarla durante su tiempo de vida.
        Scratch scratch = new Scratch
        {
            rect = rect,
            image = image,
            sprite = sprite,
            texture = texture,
            initialPosition = initialPosition,
            travelDirection = direction,
            // Cada raya recibe un desplazamiento lateral aleatorio.
            horizontalOffset = Random.Range(-20f, 20f),
            speed = speed,
            travelDistance = travelDistance,
            lifetime = Mathf.Max(lifetime, 0.1f),
            elapsed = 0f,
            baseAlpha = baseAlpha,

            flickerAmount = Random.Range(0.05f, 0.2f),
            flickerSpeed = Random.Range(8f, 20f),
            flickerOffset = Random.Range(0f, 100f),
        };

        // Añade la nueva raya a la lista de elementos activos.
        scratches.Add(scratch);
    }

    private Texture2D CreateScratchTexture(bool broken)
    {
        // Define las dimensiones de la textura que dará forma a la raya.
        const int textureWidth = 16;
        const int textureHeight = 128;

        // Crea una textura RGBA para controlar tanto el color como la transparencia.
        Texture2D texture = new Texture2D(
            textureWidth,
            textureHeight,
            TextureFormat.RGBA32,
            false
        );

        // Suaviza los bordes de la textura y evita que se repita en sus extremos.
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        // Calcula el centro horizontal de la textura.
        float center = (textureWidth - 1) / 2f;

        // Genera una semilla aleatoria para variar la forma de cada raya.
        float seed = Random.Range(0f, 1000f);

        // Recorre todas las filas verticales de la textura.
        for (int y = 0; y < textureHeight; y++)
        {
            // Calcula la posición relativa de la fila dentro de la textura.
            float progress = (float)y / (textureHeight - 1);

            // Reduce el grosor en los extremos para crear puntas.
            float taper = Mathf.Sin(progress * Mathf.PI);
            float width = Mathf.Lerp(0.5f, 2.5f, taper);

            // Genera pequeñas irregularidades en el recorrido horizontal del trazo.
            // Perlin Noise produce variaciones suaves y menos uniformes que el azar puro.
            float irregularity =
                Mathf.PerlinNoise(seed, progress * 12f) * 1.5f - 0.75f;

            // Cuando la raya está fragmentada, genera zonas transparentes
            // utilizando ruido para crear cortes irregulares.
            bool gap = broken &&
                Mathf.PerlinNoise(seed + 50f, progress * 24f) > 0.68f;

            // Recorre los píxeles horizontales de la fila actual.
            for (int x = 0; x < textureWidth; x++)
            {
                // Calcula la distancia de cada píxel respecto al centro del trazo.
                float distance = Mathf.Abs(x - center - irregularity);

                // Determina la transparencia según el grosor del trazo.
                // Los píxeles centrales son más visibles que los bordes.
                float alpha = Mathf.Clamp01(width - distance);

                // Si la fila corresponde a un corte, vuelve el píxel transparente.
                if (gap)
                    alpha = 0f;

                // Guarda el píxel blanco con su nivel de transparencia.
                // El color final se controla posteriormente mediante la Image.
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        // Aplica los cambios realizados en los píxeles de la textura.
        texture.Apply();

        return texture;
    }

    private Color ChooseScratchColor()
    {
        // Si no hay colores configurados, utiliza el blanco como alternativa.
        if (scratchColors == null || scratchColors.Length == 0)
            return Color.white;

        // El 80 % de las veces selecciona uno de los dos tonos más claros.
        // Esto ayuda a que las rayas sean visibles sobre fondos oscuros.
        // El resto de las veces puede utilizar cualquier color de la paleta.
        int colorIndex = Random.value < 0.8f
            ? Random.Range(0, Mathf.Min(2, scratchColors.Length))
            : Random.Range(0, scratchColors.Length);

        return scratchColors[colorIndex];
    }

    private void DestroyScratch(Scratch scratch)
    {
        // Destruye el objeto UI que contiene la raya.
        if (scratch.rect != null)
            Destroy(scratch.rect.gameObject);

        // Libera el Sprite creado específicamente para esa raya.
        if (scratch.sprite != null)
            Destroy(scratch.sprite);

        // Libera la textura utilizada por el Sprite.
        if (scratch.texture != null)
            Destroy(scratch.texture);
    }

    private void OnDestroy()
    {
        // Cuando se destruye este componente, elimina los recursos
        // de todas las rayas que todavía permanecen activas.
        foreach (Scratch scratch in scratches)
            DestroyScratch(scratch);

        // Vacía la lista para evitar conservar referencias a elementos destruidos.
        scratches.Clear();
    }
}

