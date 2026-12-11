using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.Events;

public class GameplayIntroTransition : MonoBehaviour
{
    [Header("Reproductor de estática inicial")]
    [SerializeField] private VideoPlayer videoPlayer;

    [Header("Sonido de estática")]
    [SerializeField] private AudioSource staticAudio;
    [SerializeField] private float targetVolume = 0.35f;

    [Header("Pantalla de transición")]
    [SerializeField] private CanvasGroup staticCanvas;
    [SerializeField] private float fadeDuration = 2.5f;

    [Header("Jugador")]
    [SerializeField] private PlayerController playerController;

    [Header("Transición de regreso al mundo")]
    public UnityEvent onStaticCovered;

    private bool transitionRunning;

    private void Awake()
    {
        SetCursorLocked(true);
    }
    private IEnumerator Start()
    {
        
        // Mantenemos visible la estática
        staticCanvas.alpha = 1f;

        // Bloqueamos los controles del jugador
        playerController.enabled = false;
        SetCursorLocked(true);

        // Configuramos el reproductor.
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = true;
        videoPlayer.source = VideoSource.Url;

        videoPlayer.url = Path.Combine(
            Application.streamingAssetsPath,
            "Estatica_Final.mp4"
        );

        // Esperamos a que el video esté preparado
        videoPlayer.Prepare();

        while (!videoPlayer.isPrepared)
        {
            yield return null;
        }

        // Comenzamos la reproducción
        videoPlayer.Play();
        // Iniciamos el sonido de estática
        staticAudio.volume = targetVolume;
        staticAudio.Play();

        // Damos un instante para mostrar los primeros fotogramas
        yield return null;

        // Desvanecemos la estática
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / fadeDuration);

            staticCanvas.alpha = 1f - progress;
            staticAudio.volume = targetVolume * (1f - progress);

            yield return null;
        }

        // Finalizamos la transición
        staticCanvas.alpha = 0f;
        staticAudio.volume = 0f;

        videoPlayer.Stop();
        staticAudio.Stop();

        // Permitimos controlar al personaje
        playerController.enabled = true;
    }


    public void PlayReturnTransition()
    {
        if (transitionRunning) return;
        StartCoroutine(ReturnTransition());
    }

    private IEnumerator ReturnTransition()
    {
        transitionRunning = true;

        // La estática comienza invisible
        staticCanvas.alpha = 0f;

        // Preparamos nuevamente el video
        videoPlayer.Prepare();

        while (!videoPlayer.isPrepared)
        {
            yield return null;
        }

        // Reproducimos estática y sonido
        videoPlayer.Play();
        staticAudio.volume = 0f;
        staticAudio.Play();

        // PRIMER FUNDIDO: aparece la estática
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / fadeDuration);

            staticCanvas.alpha = progress;
            staticAudio.volume = targetVolume * progress;

            yield return null;
        }

        staticCanvas.alpha = 1f;
        staticAudio.volume = targetVolume;

        // La pantalla está completamente cubierta.
        // Aquí cambiamos al mundo normal.
        onStaticCovered?.Invoke();

        // SEGUNDO FUNDIDO: desaparece la estática
        elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(elapsed / fadeDuration);

            staticCanvas.alpha = 1f - progress;
            staticAudio.volume = targetVolume * (1f - progress);

            yield return null;
        }

        // Finalizamos
        staticCanvas.alpha = 0f;
        staticAudio.volume = 0f;

        videoPlayer.Stop();
        staticAudio.Stop();

        transitionRunning = false;
    }


    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}


