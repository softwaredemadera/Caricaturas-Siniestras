using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class MenuManager : MonoBehaviour
{
    // UI Elements
    [Header("Main Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private GameObject creditsPanel2;
    [SerializeField] private GameObject creditsPanel3;


    [Header("Referencia a script PanelTransition")]
    [SerializeField] private PanelTransition panelTransition;

    [Header("Referencia a objeto bateria")]
    [SerializeField] private GameObject bateria;

    [Header("Botón de salir")]
    [SerializeField] private GameObject botonSalir;

    [Header("Botón Continuar")]
    [SerializeField] private GameObject botonContinuar;

    [Header("Transición de cámara")]
    [SerializeField] private MainMenuCameraTransition cameraTransition;

    [Header("Elementos de UI que se ocultan al iniciar el juego")]
    [SerializeField] private GameObject menuCanvas;

    [Header("Interaccion del menu")]
    [SerializeField] private CanvasGroup menuCanvasGroup;

    private GameObject[] panels;

    // Lista de paneles
    private void Awake()
    {
        // Inicializa el arreglo con todos los paneles del menú
        panels = new[]
        {
            mainMenuPanel, settingsPanel, controlsPanel, creditsPanel, creditsPanel2, creditsPanel3
        };
    }

    private void Start()
    {
        // Oculta el botón de salir únicamente en una compilación WebGL.
#if UNITY_WEBGL && !UNITY_EDITOR
    if (botonSalir != null)
        botonSalir.SetActive(false);
#endif

        // Muestra Continuar únicamente si existe progreso guardado
        if (botonContinuar != null)
            botonContinuar.SetActive(ProgresoJuego.TieneProgreso);

        // Menu principal inicia activo
        ShowMainMenu();
    }

    // Gestiona la transición entre los diferentes paneles
    private void ShowPanel(GameObject panelToShow)
    {
        panelTransition.ShowPanel(panels, panelToShow, () =>
        {
            // Muestra la batería únicamente en el menú principal
            if (bateria != null)
                bateria.SetActive(panelToShow == mainMenuPanel);
        });
    }

    // Metodos públicos para mostrar los paneles
    // Main menu no necesita acercamiento
    public void ShowMainMenu()
    {
        // Habilita la interacción del main menu
        SetMenuRaycasts(true);
        ShowPanel(mainMenuPanel);
    } 

    // Los paneles secundarions se muestran después del acercamiento de la cámara
    public void ShowSettingsPanel()
    {
        EventSystem.current.SetSelectedGameObject(null);
        SetMenuRaycasts(false);
        cameraTransition.ZoomToDevice(() =>
        {
            ShowPanel(settingsPanel);
        });
    }

    // Llama la función ZoomToDevice del script MainMenuCameraTransition y luego muestra el panel de controles
    public void ShowControlsPanel()

    {
        EventSystem.current.SetSelectedGameObject(null);
        SetMenuRaycasts(false);
        cameraTransition.ZoomToDevice(() =>
        {
            ShowPanel(controlsPanel);
        }); 
    }
    public void ShowCreditsPanel()
    {
        EventSystem.current.SetSelectedGameObject(null);
        SetMenuRaycasts(false);
        cameraTransition.ZoomToDevice(() =>
        {
            ShowPanel(creditsPanel);
        });
    }

    // Segundo panel creditos
    public void ShowCreditsPanel2() => ShowPanel(creditsPanel2);
    public void ShowCreditsPanel3() => ShowPanel(creditsPanel3);

    // Inicia una partida nueva desde el principio
    public void StartGame()
    {
        ProgresoJuego.BorrarProgreso();
        LoadGameWithTransition();
    }

    // Continúa la partida desde el último checkpoint guardado
    public void ContinueGame()
    {
        EventSystem.current.SetSelectedGameObject(null);
        SetMenuRaycasts(false);

        cameraTransition.ZoomToDevice(() =>
        {
            if (menuCanvas != null)
                menuCanvas.SetActive(false);

            // Carga directamente la escena principal del gameplay.
            SceneManager.LoadScene("Gameplay");
        });
    }


    // Transición compartida para ambos botones
    private void LoadGameWithTransition()
    {
        EventSystem.current.SetSelectedGameObject(null);
        SetMenuRaycasts(false);

        cameraTransition.ZoomToDevice(() =>
        {
            if (menuCanvas != null)
                menuCanvas.SetActive(false);

            SceneManager.LoadScene("IntroScene");
        });
    }


    // Habilita o bloquea los eventos del cursor sobre el menú.
    private void SetMenuRaycasts(bool enabled)
    {
        if (menuCanvasGroup != null)
        {
            menuCanvasGroup.blocksRaycasts = enabled;
        }
    }

    // Cierra el juego en Windows
    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
    Application.Quit();
#endif
    }
}
