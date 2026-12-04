using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class BrilloSprite : MonoBehaviour
{
    [SerializeField] private Color colorBrillo = Color.yellow;
    [SerializeField] private float velocidad = 3f;

    private SpriteRenderer sprite;
    private Color colorOriginal;

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        colorOriginal = sprite.color;
    }

    void Update()
    {
        float pulso = (Mathf.Sin(Time.time * velocidad) + 1f) / 2f;
        sprite.color = Color.Lerp(colorOriginal, colorBrillo, pulso);
    }

    void OnDisable()
    {
        sprite.color = colorOriginal;
    }
}