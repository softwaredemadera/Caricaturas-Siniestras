using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using Unity.Jobs.LowLevel.Unsafe;
using Unity.VisualScripting;

// Exige que el objeto que tenga este script también tenga un RectTransform.
[RequireComponent(typeof(RectTransform))]
public class FilmSerpentineEffect : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private RectTransform markContainer;

    [Header("Frecuencia")]
    [SerializeField] private Vector2 intervalRange = new (4f, 10f);
    [SerializeField] private int maxMarks = 2;

    [Header("Tamaño")]
    [SerializeField] private Vector2 widthRange = new (20f, 30f);
    [SerializeField] private Vector2 heightRange = new (60f, 100f);

    [Header("Movimiento")]
    [SerializeField] private Vector2 speedRange = new (15f, 45f);
    [SerializeField] private float maxWiggle = 12f;

    [Header("Duración y apariencia")]
    [SerializeField] private Vector2 lifetimeRange = new (0.8f, 2f);
    [SerializeField] private float maxAlpha = 0.4f;

    private readonly List<GameObject> activeMarks = new();

    private float nextSpawnTime;

    private void Awake()
    {
        if (markContainer == null)
            markContainer = GetComponent<RectTransform>();

        ScheduleNextMark();
    }

    private void Update()
    {
        if (Time.time < nextSpawnTime || activeMarks.Count >= maxMarks)
            return;

        CreateMark();
        ScheduleNextMark();
    }

    private void ScheduleNextMark()
    {
        nextSpawnTime = Time.time + Random.Range(intervalRange.x, intervalRange.y);
    }

    private void CreateMark()
    {
        GameObject markObject = new(
            "FilmSerpentineMark",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));

        markObject.transform.SetParent(markContainer, false);

        RectTransform rect = markObject.GetComponent<RectTransform>();
        Image image = markObject.GetComponent<Image>();

        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);

        float width = Random.Range(widthRange.x, widthRange.y);
        float height = Random.Range(heightRange.x, heightRange.y);

        rect.sizeDelta = new Vector2(width, height);

        // Posición aleatoria, dejando la marca completa dentro del contenedor
        rect.anchoredPosition = new Vector2(
            Random.Range(-markContainer.rect.width * 0.5f + width * 0.5f,
                          markContainer.rect.width * 0.5f - width * 0.5f),
            Random.Range(-markContainer.rect.height * 0.5f + height * 0.5f,
                          markContainer.rect.height * 0.5f - height * 0.5f)
        );

        float rotation = Random.Range(0f, 360f);

        rect.localRotation = Quaternion.Euler(0f, 0f, rotation);

        Texture2D texture = CreateSerpentineTexture();

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0, 0, texture.width,
            texture.height),
            new Vector2(0.5f, 0.5f), 100f);

        image.sprite = sprite;
        image.preserveAspect = false;
        image.raycastTarget = false;
        image.type = Image.Type.Filled;
        image.fillMethod = Image.FillMethod.Vertical;
        image.fillOrigin = 0;
        image.fillAmount = 0f;


        Color[] colors =
        {
            new(0.941f, 0.769f, 0.541f),
            new(0.745f, 0.604f, 0.439f),
            new(0.306f, 0.239f, 0.192f),
            new(0.075f, 0.063f, 0.055f)
        };

        Color selectedColor = colors[Random.Range(0, colors.Length)];

        image.color = new Color(
            selectedColor.r,
            selectedColor.g,
            selectedColor.b,
            1f);

        activeMarks.Add(markObject);
        float lifetime = Random.Range(lifetimeRange.x, lifetimeRange.y);

        float speed = Random.Range(speedRange.x, speedRange.y);

        StartCoroutine(AnimateMark(
            markObject, rect, image, sprite, texture, lifetime, speed));
    }

    private Texture2D CreateSerpentineTexture()
    {
        int textureWidth = 128;
        int textureHeight = 256;

        Texture2D texture = new(
            textureWidth,
            textureHeight,
            TextureFormat.RGBA32,
            false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        float seed = Random.Range(0f, 1000f);

        // Curvatura principal de cada marca.
        float amplitude = Random.Range(18f, 28f);
        float frequency = Random.Range(0.8f, 1.3f);
        float phase = Random.Range(0f, Mathf.PI * 2f);

        // Grosor irregular
        float baseThickness = Random.Range(4f, 6f);

        for (int y = 0; y < textureHeight; y++)
        {
            float ny = y / (float)(textureHeight - 1);

            // Variación orgánica de la trayectoria
            float irregularity = Mathf.PerlinNoise(
                seed,
                y * 0.035f
            ) * 5f;

            float centerX =
                textureWidth * 0.5f +
                Mathf.Sin(ny * frequency * Mathf.PI * 2f + phase)
                * amplitude +
                irregularity - 2.5f;

            // Los extremos se vuelven más finos.
            float taper = Mathf.Sin(ny * Mathf.PI);

            float thickness = baseThickness * Mathf.Lerp(
                0.2f,
                1f,
                taper);

            for (int x = 0; x < textureWidth; x++)
            {
                float distance = Mathf.Abs(x - centerX);

                float noise = Mathf.PerlinNoise(x * 0.08f + seed, y * 0.06f + seed);

                float irregularThickness = 8f * Mathf.Lerp(0.7f, 1.3f, noise);

                //float edge = distance <= irregularThickness ? 1f : 0f;
                float edge = Mathf.Clamp01((irregularThickness + 2f - distance) / 2f);

                texture.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
            }
        }

        texture.Apply();

        return texture;
    }


    private System.Collections.IEnumerator AnimateMark(
        GameObject markObject,
        RectTransform rect,
        Image image,
        Sprite sprite,
        Texture2D texture,
        float lifetime,
        float speed)
    {
        float elapsed = 0f;

        Vector2 initialPosition = rect.anchoredPosition;

        // Guardamos desde qué lado aparecerá la marca.
        int appearOrigin = image.fillOrigin;

        // oscilación diferente en cada marca
        float phase = Random.Range(0f, Mathf.PI * 2f);
        float wiggleSpeed = Random.Range(2f, 5f);

        float direction = Random.value < 0.5f ? -1f : 1f;

        Color color = image.color;

        float targetAlpha = Random.Range(maxAlpha * 0.5f, maxAlpha);

        while (elapsed < lifetime)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / lifetime);

            // Duración de la aparición y desaparición.
            float sweepDuration = lifetime * 0.25f;
            float disappearStart = lifetime * 0.75f;

            // Aparición: de izquierda a derecha o de derecha a izquierda.
            if (elapsed < sweepDuration)
            {
                image.fillOrigin = appearOrigin;
                image.fillAmount = Mathf.Clamp01(elapsed / sweepDuration);
            }
            // Permanencia visible.
            else if (elapsed < disappearStart)
            {
                image.fillOrigin = appearOrigin;
                image.fillAmount = 1f;
            }
            // Desaparición: comienza desde el mismo lado de aparición.
            else
            {
                image.fillOrigin = appearOrigin == 0 ? 1 : 0;

                float disappearProgress = (elapsed - disappearStart) /
                                          (lifetime - disappearStart);

                image.fillAmount = 1f - Mathf.Clamp01(disappearProgress);
            }

            color.a = targetAlpha;
            image.color = color;


            // Movimiento vertical
            float verticalMovement = speed * elapsed * 0.15f;

            // Oscilación lateral
            float horizontalMovement = Mathf.Sin(elapsed * wiggleSpeed + phase) * maxWiggle;

            rect.anchoredPosition = initialPosition + new Vector2(
                horizontalMovement, direction * verticalMovement);

            yield return null;
        }

        activeMarks.Remove(markObject);

        Destroy(markObject);
        Destroy(sprite);
        Destroy(texture);
    }

    private void OnDisable()
    {
        foreach (GameObject mark in activeMarks)
        {
            if (mark != null)
                Destroy(mark);
        }

        activeMarks.Clear();
    }
}
