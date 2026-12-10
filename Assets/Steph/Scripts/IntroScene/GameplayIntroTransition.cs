using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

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

    private IEnumerator Start()
    {
        // Mantenemos visible la estática
        staticCanvas.alpha = 1f;

        // Bloqueamos los controles del jugador
        playerController.enabled = false;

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
}


