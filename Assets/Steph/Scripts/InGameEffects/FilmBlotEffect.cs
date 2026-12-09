using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

// Exige que el objeto que tenga este script también tenga un RectTransform.
[RequireComponent(typeof(RectTransform))]
public class FilmBlotEffect : MonoBehaviour
{
    [Header("Referencias")]

    // Contenedor donde se generarán las manchas
    [SerializeField] private RectTransform blotContainer;

    [Header("Frecuencia")]

    // Intervalo aleatorio entre la aparición de una mancha y otra
    // X = tiempo mínimo, Y = tiempo máximo
    [SerializeField] private Vector2 intervalRange = new (3f, 8f);

    // Cantidad máxima de manchas que pueden estar activas simultáneamente
    [SerializeField] private int maxBlots = 2;

    [Header("Tamaño y duración")]

    // Tamaño mínimo y máximo que puede tener una mancha
    [SerializeField] private Vector2 sizeRange = new (60f, 180f);

    // Tiempo mínimo y máximo que permanece visible cada mancha
    [SerializeField] private Vector2 lifetimeRange = new (1f, 3f);

    [Header("Aspecto visual")]

    // Opacidad máxima que puede alcanzar una mancha
    // 0 = transparente, 1 = completamente opaca
    [SerializeField] private float maxAlpha = 0.25f;

    // Paleta de colores disponibles para las manchas
    // Cada mancha selecciona uno de estos colores aleatoriamente
    [SerializeField]
    private Color[] blotColors =
    {
        new (0.941f, 0.769f, 0.541f), // #F0C48A
        new (0.745f, 0.604f, 0.439f), // #BE9A70
        new (0.306f, 0.239f, 0.192f)  // #4E3D31
    };

    // Momento en el que corresponde generar la siguiente mancha
    private float nextSpawnTime;

    // Cantidad de manchas que existen actualmente
    private int activeBlots;

    // Listas que guardan los elementos generados para poder limpiarlos
    private readonly List<GameObject> activeObjects = new ();
    private readonly List<Sprite> generatedSprites = new ();
    private readonly List<Texture2D> generatedTextures = new ();

    private void Awake()
    {
        // Si no asignamos un contenedor desde el Inspector,
        // utiliza el RectTransform del propio GameObject
        if (blotContainer == null)
            blotContainer = GetComponent<RectTransform>();

        // Programa el momento de la primera aparición
        ScheduleNextBlot();
    }


    // CONTROL DE APARICIÓN
    private void Update()
    {
        // Espera si todavía no llega el momento de aparición
        // o si ya alcanzamos el máximo de manchas permitidas
        if (Time.time < nextSpawnTime || activeBlots >= maxBlots)
            return;

        // Crea una nueva mancha
        CreateBlot();

        // Programa la siguiente aparición
        ScheduleNextBlot();
    }


    // PROGRAMA LA SIGUIENTE APARICIÓN
    private void ScheduleNextBlot()
    {
        // Calcula un tiempo aleatorio entre los valores configurados
        // Se suma al tiempo actual para determinar cuándo aparecerá otra mancha
        nextSpawnTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }


    // CREACIÓN DE LA MANCHA
    private void CreateBlot()
    {
        // Crea un GameObject nuevo con los componentes necesarios para UI
        GameObject blotObject = new ("FilmBlot",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        // Coloca la mancha dentro del contenedor
        blotObject.transform.SetParent(blotContainer, false);

        // Obtiene las referencias a sus componentes
        RectTransform rect = blotObject.GetComponent<RectTransform>();
        Image image = blotObject.GetComponent<Image>();


        // CONFIGURACIÓN DE POSICIÓN Y TAMAÑO

        // Establece los anclajes en la esquina inferior izquierda
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;

        // Establece el pivote en el centro de la imagen
        rect.pivot = new Vector2(0.5f, 0.5f);

        // Selecciona un tamaño aleatorio y lo aplica al ancho y alto
        float size = Random.Range(sizeRange.x, sizeRange.y);
        rect.sizeDelta = new Vector2(size, size);

        // Elige una posición aleatoria dentro del contenedor
        rect.anchoredPosition = new Vector2(
            Random.Range(0f, blotContainer.rect.width),
            Random.Range(0f, blotContainer.rect.height));

        // Aplica una rotación aleatoria sobre el eje Z
        rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));


        // GENERACIÓN DE TEXTURA Y SPRITE

        // Genera una textura irregular mediante código
        Texture2D texture = CreateBlotTexture();

        // Convierte la textura generada en un Sprite
        // para poder utilizarlo en el componente Image
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width,
            texture.height), new Vector2(0.5f, 0.5f), 100f);

        // Asigna el Sprite a la imagen
        image.sprite = sprite;

        // Mantiene la proporción original de la textura
        image.preserveAspect = true;

        // Evita que la imagen interfiera con los clics de la interfaz
        image.raycastTarget = false;


        // COLOR Y TRANSPARENCIA INICIAL

        // Selecciona un color aleatorio de nuestra paleta
        Color color = blotColors[Random.Range(0, blotColors.Length)];

        // La mancha comienza completamente transparente
        image.color = new Color(color.r, color.g, color.b, 0f);


        // DURACIÓN Y OPACIDAD

        // Determina cuánto tiempo permanecerá activa la mancha
        float lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y);

        // Selecciona una opacidad aleatoria entre la mitad
        // del valor máximo y el máximo configurado
        float targetAlpha = Random.Range(maxAlpha * 0.5f, maxAlpha);


        // REGISTRO DE ELEMENTOS

        // Guarda las referencias para poder destruir los elementos después
        activeObjects.Add(blotObject);
        generatedSprites.Add(sprite);
        generatedTextures.Add(texture);

        // Aumenta el contador de manchas activas
        activeBlots++;

        // Inicia la corrutina encargada de mostrar y ocultar la mancha
        StartCoroutine(FadeBlot(blotObject, sprite, texture, image, lifetime, targetAlpha));
    }


    // GENERACIÓN PROCEDURAL DE LA TEXTURA
    private Texture2D CreateBlotTexture()
    {
        // Resolución de la textura en píxeles: 96 x 96
        int resolution = 96;

        // Crea una textura con canales RGBA para controlar también la transparencia

        Texture2D texture = new (
    resolution, resolution, TextureFormat.RGBA32, false)
        {
            // Suaviza la textura cuando se escala
            filterMode = FilterMode.Bilinear,
            // Evita que la textura se repita fuera de sus límites
            wrapMode = TextureWrapMode.Clamp
        };

        // Semilla aleatoria para variar la forma de cada mancha
        float seed = Random.Range(0f, 1000f);


        // RECORRIDO DE LOS PÍXELES

        // Recorre todas las filas de la textura
        for (int y = 0; y < resolution; y++)
        {
            // Recorre todos los píxeles de cada fila
            for (int x = 0; x < resolution; x++)
            {
                // Convierte las coordenadas de los píxeles
                // en valores normalizados entre -1 y 1
                float nx = (x / (float)(resolution - 1)) * 2f - 1f;
                float ny = (y / (float)(resolution - 1)) * 2f - 1f;

                // Calcula la distancia del píxel respecto al centro
                float distance = Mathf.Sqrt(nx * nx + ny * ny);

                // Calcula el ángulo del píxel respecto al centro
                float angle = Mathf.Atan2(ny, nx);


                // IRREGULARIDAD DEL CONTORNO

                // Combina varias ondas seno para deformar la silueta
                // Las frecuencias y amplitudes diferentes producen
                // variaciones en el contorno de la mancha
                float irregularity = Mathf.Sin(angle * 2f + seed) * 0.16f +
                    Mathf.Sin(angle * 3f - seed) * 0.12f +
                    Mathf.Sin(angle * 5f + seed * 0.5f) * 0.09f +
                    Mathf.Sin(angle * 9f - seed * 0.3f) * 0.045f;

                // Define el límite de la silueta
                // La irregularidad modifica su forma en distintas direcciones
                float boundary = 0.62f + irregularity;


                // TRANSPARENCIA DEL BORDE

                // Convierte la distancia del píxel en un valor entre 0 y 1
                // Esto permite identificar su cercanía al borde de la mancha
                float edgePosition = Mathf.InverseLerp(
                    boundary - 0.12f,
                    boundary + 0.025f,
                    distance);

                // Suaviza la transición de transparencia del borde
                // El interior permanece visible y el exterior desaparece
                float edge = 1f - Mathf.SmoothStep(
                    0f,
                    1f,
                    edgePosition);


                // VARIACIONES INTERNAS

                // Genera ruido de Perlin para introducir variaciones
                // suaves en la transparencia del interior
                float noise = Mathf.PerlinNoise(
                    x * 0.07f + seed,
                    y * 0.07f + seed);

                // Combina el borde con el ruido para obtener
                // una transparencia ligeramente irregular
                float alpha = edge * Mathf.Lerp(0.55f, 1f, noise);

                // Asigna el color blanco y la transparencia calculada al píxel
                // El color definitivo se aplica posteriormente desde Image.color.
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        // Aplica los cambios realizados en los píxeles de la textura
        texture.Apply();

        // Devuelve la textura generada
        return texture;
    }


    // ANIMACIÓN DE APARICIÓN Y DESAPARICIÓN
    private IEnumerator FadeBlot(
        GameObject blotObject,
        Sprite sprite,
        Texture2D texture,
        Image image,
        float lifetime,
        float targetAlpha)
    {
        // Tiempo transcurrido desde el inicio de la animación
        float elapsed = 0f;

        // Guarda el color original de la imagen
        Color color = image.color;

        // Mantiene la animación mientras no se alcance la duración establecida
        while (elapsed < lifetime)
        {
            // Actualiza el tiempo transcurrido
            elapsed += Time.deltaTime;

            // Calcula el progreso de la animación entre 0 y 1.
            float progress = Mathf.Clamp01(elapsed / lifetime);


            // FUNDIDO DE ENTRADA Y SALIDA

            // La mancha aparece durante el primer 20% de su duración
            float fadeIn = Mathf.Clamp01(progress / 0.2f);

            // La mancha desaparece durante el último 30% de su duración
            float fadeOut = Mathf.Clamp01((1f - progress) / 0.3f);

            // Combina ambos fundidos utilizando el valor menor
            float envelope = Mathf.Min(fadeIn, fadeOut);


            // Actualiza la transparencia de la imagen
            color.a = envelope * targetAlpha;
            image.color = color;

            // Espera hasta el siguiente frame.
            yield return null;
        }


        // LIMPIEZA AL TERMINAR LA ANIMACIÓN

        // Reduce el contador de manchas activas
        activeBlots--;

        // Elimina las referencias de las listas
        activeObjects.Remove(blotObject);
        generatedSprites.Remove(sprite);
        generatedTextures.Remove(texture);

        // Destruye los elementos que ya no necesitamos
        Destroy(blotObject);
        Destroy(sprite);
        Destroy(texture);
    }


    // LIMPIEZA AL DESACTIVAR EL EFECTO
    private void OnDisable()
    {
        // Destruye todas las manchas que todavía estén activas
        foreach (GameObject obj in activeObjects)
            if (obj != null) Destroy(obj);

        // Destruye los sprites generados
        foreach (Sprite sprite in generatedSprites)
            if (sprite != null) Destroy(sprite);

        // Destruye las texturas generadas
        foreach (Texture2D texture in generatedTextures)
            if (texture != null) Destroy(texture);

        // Vacía las listas para liberar sus referencias
        activeObjects.Clear();
        generatedSprites.Clear();
        generatedTextures.Clear();

        // Reinicia el contador de manchas activas
        activeBlots = 0;
    }
}