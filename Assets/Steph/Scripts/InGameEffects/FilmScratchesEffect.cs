using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class FilmScratchesEffect : MonoBehaviour
{
    [Header("Referencias")]
    // Contenedor donde se crearán y mostrarán las rayas de película.
    [SerializeField] private RectTransform scratchContainer;

    [Header("Cantidad de rayas")]
    // Número máximo de rayas que pueden aparecer simultáneamente.
    [SerializeField] private int maxScratches = 4;

    [Header("Tamaño")]
    // Rango aleatorio del ancho y alto de cada raya (en píxeles).
    [SerializeField] private Vector2 widthRange = new Vector2(1f, 3f);
    [SerializeField] private Vector2 heightRange = new Vector2(100f, 400f);

    [Header("Movimiento")]
    // Velocidad vertical de desplazamiento de las rayas.
    [SerializeField] private Vector2 speedRange = new Vector2(100f, 300f);

    [Header("Aparición")]
    // Tiempo aleatorio entre la aparición de nuevas rayas.
    [SerializeField] private Vector2 intervalRange = new Vector2(0.5f, 2f);

    // Tiempo durante el cual permanece visible cada raya.
    [SerializeField] private Vector2 lifetimeRange = new Vector2(0.5f, 1.5f);

    // Opacidad máxima que pueden alcanzar las rayas.
    [SerializeField] private float maxAlpha = 0.65f;

    // Lista que almacena las rayas activas en pantalla.
    private readonly List<Scratch> scratches = new List<Scratch>();

    // Momento en el que se permitirá crear la siguiente raya.
    private float nextSpawnTime;

    // Clase que almacena los datos individuales de cada raya.
    private class Scratch
    {
        public RectTransform rect;
        public Image image;
        public float speed;
        public float lifetime;
        public float elapsed;
    }

    private void Start()
    {
        // Si no se asignó un contenedor desde el Inspector,
        // utiliza el RectTransform del objeto actual.
        if (scratchContainer == null)
        {
            scratchContainer = GetComponent<RectTransform>();
        }

        // Programa la primera aparición con un intervalo aleatorio.
        nextSpawnTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }

    private void Update()
    {
        // Actualiza el movimiento, la transparencia y la duración de las rayas.
        UpdateScratches();

        // Comprueba si corresponde crear una nueva raya.
        TrySpawnScratches();
    }

    private void UpdateScratches()
    {
        // Recorre la lista en sentido inverso para poder eliminar elementos.
        for (int i = scratches.Count - 1; i >= 0; i--)
        {
            Scratch scratch = scratches[i];

            // Actualiza el tiempo de vida de la raya.
            scratch.elapsed += Time.deltaTime;

            // Desplaza la raya verticalmente hacia abajo.
            scratch.rect.anchoredPosition += Vector2.down * scratch.speed * Time.deltaTime;

            // Calcula el progreso de su tiempo de vida.
            float progress = scratch.elapsed / scratch.lifetime;

            // Modifica la opacidad para que aparezca y desaparezca gradualmente.
            float alpha = Mathf.Sin(progress * Mathf.PI) * maxAlpha;

            Color color = scratch.image.color;
            color.a = alpha;
            scratch.image.color = color;

            // Cuando termina su tiempo de vida, destruye el objeto y lo elimina de la lista.
            if (scratch.elapsed >= scratch.lifetime)
            {
                Destroy(scratch.rect.gameObject);
                scratches.RemoveAt(i);
            }
        }
    }

    private void TrySpawnScratches()
    {
        // Espera hasta el momento programado y comprueba el límite de rayas activas.
        if (Time.time < nextSpawnTime || scratches.Count >= maxScratches)
            return;

        // Crea una nueva raya.
        CreateScratch();

        // Programa la siguiente aparición con un intervalo aleatorio.
        nextSpawnTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }

    private void CreateScratch()
    {
        // Crea un objeto UI con los componentes necesarios para representar una raya.
        GameObject scratchObject = new GameObject(
            "FilmScratch",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image)
        );

        // Lo convierte en hijo del contenedor de efectos.
        scratchObject.transform.SetParent(scratchContainer, false);

        RectTransform rect = scratchObject.GetComponent<RectTransform>();
        Image image = scratchObject.GetComponent<Image>();

        // Asigna dimensiones aleatorias.
        float width = Random.Range(widthRange.x, widthRange.y);
        float height = Random.Range(heightRange.x, heightRange.y);

        rect.sizeDelta = new Vector2(width, height);

        // Calcula una posición aleatoria dentro del contenedor.
        float randomX = Random.Range(0f, scratchContainer.rect.width);
        float randomY = Random.Range(0f, scratchContainer.rect.height);

        // Configura los anclajes y el punto de referencia del elemento UI.
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(randomX, randomY);

        // Establece el color blanco y desactiva la interacción con el puntero.
        image.color = Color.white;
        image.raycastTarget = false;

        // Guarda las propiedades individuales de la raya.
        Scratch scratch = new Scratch
        {
            rect = rect,
            image = image,
            speed = Random.Range(speedRange.x, speedRange.y),
            lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y),
            elapsed = 0f
        };

        // Añade la nueva raya a la lista de elementos activos.
        scratches.Add(scratch);
    }
}
