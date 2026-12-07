using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections;
using UnityEngine.InputSystem;

public class CameraVintageEffects : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Volume globalVolume;

    [Header("Interferencia")]
    [SerializeField] private float glitchDuration = 0.25f;
    [SerializeField] private float grainIntensity = 0.8f;
    [SerializeField] private float chromaticIntensity = 0.7f;
    [SerializeField] private float distortionIntensity = -0.25f;

    private FilmGrain filmGrain;
    private ChromaticAberration chromaticAberration;
    private LensDistortion lensDistortion;

    private float originalGrainIntensity;
    private float originalChromaticIntensity;
    private float originalDistortionIntensity;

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

        runtimeProfile.TryGet(out filmGrain);
        runtimeProfile.TryGet(out chromaticAberration);
        runtimeProfile.TryGet(out lensDistortion);

        Debug.Log("Volume utilizado: " + globalVolume.name);

        Debug.Log("Film Grain encontrado: " + (filmGrain != null));
        Debug.Log("Chromatic Aberration encontrado: " + (chromaticAberration != null));
        Debug.Log("Lens Distortion encontrado: " + (lensDistortion != null));

        originalGrainIntensity = filmGrain.intensity.value;
        originalChromaticIntensity = chromaticAberration.intensity.value;
        originalDistortionIntensity = lensDistortion.intensity.value;
    }

    public void PlayGlitch()
    {
        Debug.Log("PlayGlitch fue ejecutado.");
        StartCoroutine(GlitchRoutine());
    }

    private IEnumerator GlitchRoutine()
    {
        Debug.Log("Iniciando interferencia.");
        if (filmGrain == null || chromaticAberration == null || lensDistortion == null)
        {
            yield break;
        }

        filmGrain.active = true;
        chromaticAberration.active = true;
        lensDistortion.active = true;

        filmGrain.intensity.value = grainIntensity;
        chromaticAberration.intensity.value = chromaticIntensity;
        lensDistortion.intensity.value = distortionIntensity;

        Debug.Log("Grain: " + filmGrain.intensity.value);
        Debug.Log("Chromatic: " + chromaticAberration.intensity.value);
        Debug.Log("Distortion: " + lensDistortion.intensity.value);

        yield return new WaitForSeconds(glitchDuration);

        filmGrain.intensity.value = originalGrainIntensity;
        chromaticAberration.intensity.value = originalChromaticIntensity;
        lensDistortion.intensity.value = originalDistortionIntensity;
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            PlayGlitch();
        }
    }
}
