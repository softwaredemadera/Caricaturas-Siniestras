using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using System.IO;

public class IntroController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private VideoPlayer videoPlayer;

    [Header("Pantalla de cobertura")]
    [SerializeField] private CanvasGroup blackoutCanvas;

    [Header("Escena del juego")]
    [SerializeField] private string gameSceneName = "Gameplay";

    private bool introFinished = false;

    private void Start()
    {
        // Mantener la pantalla negra mientras se prepara el video.
        blackoutCanvas.alpha = 1f;
        blackoutCanvas.blocksRaycasts = true;
        blackoutCanvas.interactable = false;

        // Configurar el reproductor.
        videoPlayer.playOnAwake = false;
        videoPlayer.isLooping = false;
        videoPlayer.source = VideoSource.Url;

        videoPlayer.url = Path.Combine(
            Application.streamingAssetsPath,
            "IntroVideo.mp4"
        );

        // Suscribir eventos.
        videoPlayer.prepareCompleted += OnVideoPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;

        // Preparar el video.
        videoPlayer.Prepare();
    }

    private void OnVideoPrepared(VideoPlayer player)
    {
        if (introFinished) return;

        player.Play();

        // Revelar la introducción.
        blackoutCanvas.alpha = 0f;
        blackoutCanvas.blocksRaycasts = false;
    }

    private void OnVideoFinished(VideoPlayer player)
    {
        FinishIntro();
    }

    public void SkipIntro()
    {
        FinishIntro();
    }

    private void FinishIntro()
    {
        if (introFinished) return;

        introFinished = true;

        // Cubrir la pantalla antes de cambiar de escena.
        blackoutCanvas.alpha = 1f;
        blackoutCanvas.blocksRaycasts = true;

        videoPlayer.Stop();

        SceneManager.LoadScene(gameSceneName);
    }

    private void OnDestroy()
    {
        if (videoPlayer == null) return;

        videoPlayer.prepareCompleted -= OnVideoPrepared;
        videoPlayer.loopPointReached -= OnVideoFinished;
    }
}
