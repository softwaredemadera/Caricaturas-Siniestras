using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CameraVintageEffects : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Volume globalVolume;
    [SerializeField] private Transform mainCamera;

    [Header("Estática de sobresalto")]
    [SerializeField] private RawImage staticImage;
    [SerializeField, Range(0f, 1f)] private float staticAlpha = 0.25f;
    [SerializeField] private float staticDuration = 0.6f;

    [Header("Cambio de color por miedo")]
    [SerializeField] private float fearSaturation = -15f;
    [SerializeField] private float fearContrast = 12f;
    [SerializeField] private Color fearColorFilter = new (1f, 0.88f, 0.72f);
    [SerializeField] private float colorTransitionDuration = 0.2f;
    private ColorAdjustments colorAdjustments;

    private float originalSaturation;
    private float originalContrast;
    private Color originalColorFilter;

    /*[Header("Sacudida de miedo")]
    [SerializeField] private float shakeDuration = 0.4f;
    [SerializeField] private float shakeIntensity = 0.035f;
    [SerializeField] private float shakeRotation = 1.5f;*/

    /*private float shakeTimer;
    private float shakeSeed;
    private Vector3 shakeOffset;
    private Vector3 shakeRotationOffset;
    private Vector3 previousShakeOffset;
    private Quaternion previousShakeRotation = Quaternion.identity;*/

    private void Awake()
    {
        if (globalVolume == null)
            globalVolume = FindFirstObjectByType<Volume>();

        if (globalVolume == null || globalVolume.profile == null)
        {
            Debug.LogError("No se encontró un Global Volume o Volume Profile asignado.");
            enabled = false;
            return;
        }

        VolumeProfile runtimeProfile = Instantiate(globalVolume.sharedProfile);

        globalVolume.profile = runtimeProfile;

        runtimeProfile.TryGet(out colorAdjustments);

        if (colorAdjustments != null)
        {
            originalSaturation = colorAdjustments.saturation.value;
            originalContrast = colorAdjustments.contrast.value;
            originalColorFilter = colorAdjustments.colorFilter.value;
        }
    }

    public void PlayFearStatic()
    {
        // Activa la estatica
        if (staticImage == null)
            return;

        StartCoroutine(FearStaticRoutine());

        // Activa el cambio de color
        if (colorAdjustments != null)
            StartCoroutine(FearColorRoutine());
    }

    /*public void PlayFearShake()
    {
        shakeTimer = shakeDuration;
        shakeSeed = Random.Range(0f, 1000f);
    }*/


    private IEnumerator FearStaticRoutine()
    {
        if (staticImage == null)
            yield break;

        float elapsed = 0f;

        // Conservamos el color original del Raw Image
        Color originalColor = staticImage.color;

        // Aparición gradual
        while (elapsed < 0.1f)
        {
            elapsed += Time.deltaTime;

            Color currentColor = originalColor;
            currentColor.a = Mathf.Lerp(
                0f,
                staticAlpha,
                elapsed / 0.1f
            );

            staticImage.color = currentColor;

            yield return null;
        }

        // Mantiene la estática visible.
        Color visibleColor = originalColor;
        visibleColor.a = staticAlpha;
        staticImage.color = visibleColor;

        yield return new WaitForSeconds(staticDuration);

        // Desaparición gradual.
        elapsed = 0f;

        while (elapsed < 0.25f)
        {
            elapsed += Time.deltaTime;

            Color currentColor = originalColor;
            currentColor.a = Mathf.Lerp(
                staticAlpha,
                0f,
                elapsed / 0.25f
            );

            staticImage.color = currentColor;

            yield return null;
        }

        // Dejamos el vídeo completamente transparente.
        Color finalColor = originalColor;
        finalColor.a = 0f;
        staticImage.color = finalColor;
    }

    private IEnumerator FearColorRoutine()
    {
        if (colorAdjustments == null)
            yield break;

        float elapsed = 0f;

        // Valores originales.
        float startSaturation = originalSaturation;
        float startContrast = originalContrast;
        Color startFilter = originalColorFilter;

        // Transición hacia el efecto de miedo.
        while (elapsed < colorTransitionDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / colorTransitionDuration);

            colorAdjustments.saturation.value = Mathf.Lerp(
                startSaturation,
                fearSaturation,
                progress
            );

            colorAdjustments.contrast.value = Mathf.Lerp(
                startContrast,
                fearContrast,
                progress
            );

            colorAdjustments.colorFilter.value = Color.Lerp(
                startFilter,
                fearColorFilter,
                progress
            );

            yield return null;
        }

        // Regresa gradualmente a los valores originales.
        elapsed = 0f;

        while (elapsed < colorTransitionDuration)
        {
            elapsed += Time.deltaTime;

            float progress = Mathf.Clamp01(elapsed / colorTransitionDuration);

            colorAdjustments.saturation.value = Mathf.Lerp(
                fearSaturation,
                originalSaturation,
                progress
            );

            colorAdjustments.contrast.value = Mathf.Lerp(
                fearContrast,
                originalContrast,
                progress
            );

            colorAdjustments.colorFilter.value = Color.Lerp(
                fearColorFilter,
                originalColorFilter,
                progress
            );

            yield return null;
        }

        // Garantiza la restauración exacta.
        colorAdjustments.saturation.value = originalSaturation;
        colorAdjustments.contrast.value = originalContrast;
        colorAdjustments.colorFilter.value = originalColorFilter;
    }

    
    /*
    private void LateUpdate()
    {
        if (mainCamera == null)
            return;

        // Retiramos el movimiento aplicado en el fotograma anterior
        mainCamera.localPosition -= previousShakeOffset;
        mainCamera.localRotation *= Quaternion.Inverse(previousShakeRotation);

        previousShakeOffset = Vector3.zero;
        previousShakeRotation = Quaternion.identity;

        if (shakeTimer <= 0f)
            return;

        shakeTimer -= Time.deltaTime;

        // Intensidad que disminuye progresivamente
        float strength = Mathf.Clamp01(shakeTimer / shakeDuration);

        float time = Time.time * 45f;

        // Movimiento irregular
        float x = Mathf.PerlinNoise(shakeSeed, time) * 2f - 1f;
        float y = Mathf.PerlinNoise(shakeSeed + 10f, time) * 2f - 1f;
        float rotation = Mathf.PerlinNoise(shakeSeed + 20f, time) * 2f - 1f;

        // Desplazamiento
        previousShakeOffset = new Vector3(x, y, 0f) * shakeIntensity * strength;

        // Rotación
        previousShakeRotation = Quaternion.Euler(
            y * shakeRotation * strength,
            x * shakeRotation * strength,
            rotation * shakeRotation * strength
        );

        // Aplicamos el sobresalto
        mainCamera.localPosition += previousShakeOffset;
        mainCamera.localRotation *= previousShakeRotation;
    } */

#if UNITY_EDITOR
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            PlayFearStatic();
        }
    }
#endif
}
