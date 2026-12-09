using UnityEngine;
using UnityEngine.Video; //permite trabajar con el componente VideoPlayer
using System.IO; // herramientas para trabajar con rutas de archivos

public class CameraStaticVideo : MonoBehaviour
{
    [Header("Referencia al reproductor de video")]
    [SerializeField] private VideoPlayer videoPlayer;

    private void Start()
    {
        // Configura el reproductor para cargar el video desde la carpeta StreamingAssets
        videoPlayer.source = VideoSource.Url;

        // Construye la ruta completa al archivo de video en la carpeta StreamingAssets
        videoPlayer.url = Path.Combine(Application.streamingAssetsPath, "Estatica_Final.mp4");

        // Mantiene el video en reproducción en bucle
        videoPlayer.isLooping = true;

        // Inicia la reproducción del video
        videoPlayer.Play();
    }
}
