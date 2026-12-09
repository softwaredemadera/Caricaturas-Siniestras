using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

// Exige que el objeto que tenga este script también tenga un RectTransform
[RequireComponent(typeof(RectTransform))]
public class FilmSerpentineEffect : MonoBehaviour
{
    // Referencias
    [Header("Referencias")]
    // Contenedor donde se crearán las marcas serpenteantes
    [SerializeField] private RectTransform markContainer;

    // Frecuencia de aparición
    [Header("Frecuencia")]
    // Tiempo mínimo y máximo entre la aparición de nuevas marcas
    [SerializeField] private Vector2 intervalRange = new(4f, 10f);

    // Cantidad máxima de marcas que pueden estar activas simultáneamente
    [SerializeField] private int maxMarks = 2;

    // Tamaño de las marcas
    [Header("Tamaño")]
    // Rango aleatorio del ancho de cada marca
    [SerializeField] private Vector2 widthRange = new(20f, 30f);

    // Rango aleatorio de la altura de cada marca
    [SerializeField] private Vector2 heightRange = new(60f, 100f);

    // Movimiento de las marcas
    [Header("Movimiento")]
    // Velocidad vertical aleatoria de cada marca
    [SerializeField] private Vector2 speedRange = new(15f, 45f);

    // Intensidad máxima de la oscilación lateral
    [SerializeField] private float maxWiggle = 12f;

    // Duración y apariencia
    [Header("Duración y apariencia")]
    // Tiempo mínimo y máximo que permanece activa cada marca
    [SerializeField] private Vector2 lifetimeRange = new(0.8f, 2f);

    // Transparencia máxima que puede alcanzar cada marca
    [SerializeField] private float maxAlpha = 0.4f;

    // Lista de marcas que están activas en pantalla
    private readonly List<GameObject> activeMarks = new();

    // Momento en el que se debe crear la siguiente marca
    private float nextSpawnTime;

    // Se ejecuta al iniciar el objeto
    private void Awake()
    {
        // Si no se asignó un contenedor desde el Inspector,
        // utiliza el RectTransform del propio objeto
        if (markContainer == null)
            markContainer = GetComponent<RectTransform>();

        // Programa el momento de la primera aparición
        ScheduleNextMark();
    }

    // Se ejecuta una vez por cada frame
    private void Update()
    {
        // Evita crear una marca antes del tiempo programado
        // o cuando ya se alcanzó la cantidad máxima permitida
        if (Time.time < nextSpawnTime || activeMarks.Count >= maxMarks)
            return;

        // Crea una nueva marca y programa la siguiente aparición
        CreateMark();
        ScheduleNextMark();
    }

    // Calcula aleatoriamente cuándo aparecerá la siguiente marca
    private void ScheduleNextMark()
    {
        nextSpawnTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }

    // Crea y configura una nueva marca serpenteante
    private void CreateMark()
    {
        // Crea un objeto con los componentes necesarios para mostrar una imagen en la UI
        GameObject markObject = new(
            "FilmSerpentineMark",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        // Coloca la marca dentro del contenedor
        markObject.transform.SetParent(markContainer, false);

        // Obtiene los componentes que permitirán modificar su posición y apariencia
        RectTransform rect = markObject.GetComponent<RectTransform>();
        Image image = markObject.GetComponent<Image>();

        // Configura los puntos de anclaje y el pivote en el centro
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        // Genera un ancho y una altura aleatorios
        float width = Random.Range(widthRange.x, widthRange.y);
        float height = Random.Range(heightRange.x, heightRange.y);

        // Aplica las dimensiones calculadas
        rect.sizeDelta = new Vector2(width, height);

        // Asigna una posición aleatoria dentro del contenedor,
        // evitando que la marca aparezca parcialmente fuera de la pantalla
        rect.anchoredPosition = new Vector2(
            Random.Range(-markContainer.rect.width * 0.5f + width * 0.5f,
                          markContainer.rect.width * 0.5f - width * 0.5f),
            Random.Range(-markContainer.rect.height * 0.5f + height * 0.5f,
                          markContainer.rect.height * 0.5f - height * 0.5f)
        );

        // Asigna una rotación aleatoria para variar la orientación de cada marca
        float rotation = Random.Range(0f, 360f);
        rect.localRotation = Quaternion.Euler(0f, 0f, rotation);

        // Genera una textura procedural con forma de S irregular
        Texture2D texture = CreateSerpentineTexture();

        // Convierte la textura generada en un Sprite para utilizarlo en la UI
        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width,
            texture.height),
            new Vector2(0.5f, 0.5f), 100f);

        // Asigna el Sprite al componente Image
        image.sprite = sprite;

        // Permite que la imagen se adapte al tamaño del RectTransform
        image.preserveAspect = false;

        // Evita que la imagen interfiera con los eventos de interacción de la UI
        image.raycastTarget = false;

        // Configura la imagen para utilizar un relleno progresivo
        image.type = Image.Type.Filled;

        // El barrido se realiza en el eje vertical de la imagen
        image.fillMethod = Image.FillMethod.Vertical;

        // Establece el extremo desde el que comenzará el barrido
        image.fillOrigin = 0;

        // La imagen comienza completamente oculta
        image.fillAmount = 0f;

        // Paleta de colores inspirada en los tonos de una película antigua
        Color[] colors =
        {
            new(0.941f, 0.769f, 0.541f),
            new(0.745f, 0.604f, 0.439f),
            new(0.306f, 0.239f, 0.192f),
            new(0.075f, 0.063f, 0.055f)
        };

        // Selecciona aleatoriamente uno de los colores disponibles
        Color selectedColor = colors[Random.Range(0, colors.Length)];

        // Aplica el color seleccionado y establece la transparencia inicial
        image.color = new Color(
            selectedColor.r,
            selectedColor.g,
            selectedColor.b,
            1f);

        // Registra la nueva marca en la lista de objetos activos
        activeMarks.Add(markObject);

        // Calcula aleatoriamente cuánto tiempo permanecerá activa
        float lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y);

        // Calcula una velocidad de movimiento aleatoria
        float speed = Random.Range(speedRange.x, speedRange.y);

        // Inicia la animación de aparición, movimiento y desaparición
        StartCoroutine(AnimateMark(
            markObject, rect, image, sprite, texture, lifetime, speed));
    }

    // Genera una textura procedural con una trayectoria serpenteante irregular
    private Texture2D CreateSerpentineTexture()
    {
        // Dimensiones de la textura.
        int textureWidth = 128;
        int textureHeight = 256;

        // Crea una textura RGBA con filtrado suave y sin repetición
        Texture2D texture = new(
            textureWidth,
            textureHeight,
            TextureFormat.RGBA32,
            false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        // Semilla aleatoria para generar variaciones diferentes en cada textura
        float seed = Random.Range(0f, 1000f);

        // Controla la amplitud, frecuencia y fase de la curvatura de la S
        float amplitude = Random.Range(18f, 28f);
        float frequency = Random.Range(0.8f, 1.3f);
        float phase = Random.Range(0f, Mathf.PI * 2f);

        // Recorre cada fila vertical de la textura
        for (int y = 0; y < textureHeight; y++)
        {
            // Normaliza la posición vertical entre 0 y 1
            float ny = y / (float)(textureHeight - 1);

            // Genera pequeñas variaciones orgánicas en la trayectoria
            float irregularity = Mathf.PerlinNoise(
                seed,
                y * 0.035f
            ) * 5f;

            // Calcula la posición horizontal del centro de la línea
            // La función seno genera la forma serpenteante
            float centerX =
                textureWidth * 0.5f +
                Mathf.Sin(ny * frequency * Mathf.PI * 2f + phase)
                * amplitude +
                irregularity - 2.5f;

            // Recorre cada píxel horizontal de la fila actual
            for (int x = 0; x < textureWidth; x++)
            {
                // Calcula la distancia entre el píxel y el centro de la línea
                float distance = Mathf.Abs(x - centerX);

                // Genera variaciones aleatorias en los bordes mediante ruido Perlin
                float noise = Mathf.PerlinNoise(x * 0.08f + seed, y * 0.06f + seed);

                // Modifica el grosor para evitar una línea perfectamente uniforme
                float irregularThickness = 8f * Mathf.Lerp(0.7f, 1.3f, noise);

                // Calcula la transparencia del píxel según su distancia al centro
                // Crea bordes suavizados para evitar una apariencia demasiado rígida
                float edge = Mathf.Clamp01((irregularThickness + 2f - distance) / 2f);

                // Asigna el píxel: blanco como color base y edge como transparencia
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
            }
        }

        // Aplica los cambios realizados en los píxeles de la textura
        texture.Apply();

        // Devuelve la textura generada
        return texture;
    }

    // Controla la aparición, el movimiento y la desaparición de cada marca
    private System.Collections.IEnumerator AnimateMark(
        GameObject markObject,
        RectTransform rect,
        Image image,
        Sprite sprite,
        Texture2D texture,
        float lifetime,
        float speed)
    {
        // Tiempo transcurrido desde el inicio de la animación
        float elapsed = 0f;

        // Guarda la posición inicial de la marca
        Vector2 initialPosition = rect.anchoredPosition;

        // Guarda el extremo desde el que comenzará el barrido de aparición
        int appearOrigin = image.fillOrigin;

        // Valores aleatorios para variar la oscilación lateral de cada marca
        float phase = Random.Range(0f, Mathf.PI * 2f);
        float wiggleSpeed = Random.Range(2f, 5f);

        // Determina si la marca se desplazará hacia arriba o hacia abajo
        float direction = Random.value < 0.5f ? -1f : 1f;

        // Guarda el color inicial de la imagen.
        Color color = image.color;

        // Calcula una transparencia final aleatoria dentro del rango permitido
        float targetAlpha = Random.Range(maxAlpha * 0.5f, maxAlpha);

        // Mantiene la animación activa durante el tiempo de vida de la marca
        while (elapsed < lifetime)
        {
            // Actualiza el tiempo transcurrido
            elapsed += Time.deltaTime;

            // Reserva el 25 % del tiempo para la aparición
            float sweepDuration = lifetime * 0.25f;

            // La desaparición comienza cuando se ha cumplido el 75 % del tiempo
            float disappearStart = lifetime * 0.75f;

            // Aparición: el relleno avanza desde el extremo inicial
            if (elapsed < sweepDuration)
            {
                image.fillOrigin = appearOrigin;
                image.fillAmount = Mathf.Clamp01(elapsed / sweepDuration);
            }
            // Permanencia visible: mantiene la imagen completamente revelada
            else if (elapsed < disappearStart)
            {
                image.fillOrigin = appearOrigin;
                image.fillAmount = 1f;
            }
            // Desaparición: invierte el origen para que el barrido comience
            // desde el mismo extremo desde el que apareció la marca
            else
            {
                image.fillOrigin = appearOrigin == 0 ? 1 : 0;

                // Calcula el progreso de la desaparición
                float disappearProgress = (elapsed - disappearStart) /
                                          (lifetime - disappearStart);

                // Reduce progresivamente el relleno hasta ocultar la imagen
                image.fillAmount = 1f - Mathf.Clamp01(disappearProgress);
            }

            // Aplica la transparencia calculada a la imagen
            color.a = targetAlpha;
            image.color = color;

            // Calcula el desplazamiento vertical según la velocidad y el tiempo
            float verticalMovement = speed * elapsed * 0.15f;

            // Genera una oscilación lateral utilizando una función seno
            float horizontalMovement = Mathf.Sin(elapsed * wiggleSpeed + phase) * maxWiggle;

            // Actualiza la posición combinando el desplazamiento vertical y lateral
            rect.anchoredPosition = initialPosition + new Vector2(
                horizontalMovement, direction * verticalMovement);

            // Espera al siguiente frame antes de continuar la animación
            yield return null;
        }

        // Elimina la marca de la lista de objetos activos
        activeMarks.Remove(markObject);

        // Destruye el objeto, su Sprite y la textura generada para liberar memoria
        Destroy(markObject);
        Destroy(sprite);
        Destroy(texture);
    }

    // Se ejecuta cuando el componente se desactiva
    private void OnDisable()
    {
        // Destruye todas las marcas que todavía estén activas
        foreach (GameObject mark in activeMarks)
        {
            if (mark != null)
                Destroy(mark);
        }

        // Limpia la lista de referencias a las marcas
        activeMarks.Clear();
    }
}

