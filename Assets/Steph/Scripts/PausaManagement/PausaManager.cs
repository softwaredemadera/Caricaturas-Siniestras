using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PausaManager : MonoBehaviour
{
    // UI Elements
    [Header("Pause Menu Panels")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private GameObject restartPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject confirmMainMenuPanel;

    // Referencia al HUD
    [Header("Referencia al canvas InGame")]
    [SerializeField] private GameObject hudInGame;

    // Referencia al Canvas que contiene los efectos de película.
    [Header("Efectos de película")]
    [SerializeField] private GameObject filmEffectsCanvas;

    [Header("Referencia a objeto bateria")]
    [SerializeField] private GameObject bateria;


    [Header("Referencia al objeto Camara")]
    [SerializeField] private Transform pauseCameraModel;
    [SerializeField] private Canvas pauseWorldCanvas;

    [Header("Referencia al movimiento de la cámara")]
    [SerializeField] private PauseCameraAnimation pauseCameraAnimation;

    private Renderer[] pauseCameraRenderers;
    private bool isPaused;

    [Header("Vista del jugador durante la pausa")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float pauseViewPitch = 0f;
    [SerializeField] private float viewTransitionDuration = 0.3f;

    private Quaternion gameplayViewRotation;
    private Coroutine viewTransition;

    // Evita iniciar varias animaciones de regreso a la vez
    private bool isResuming;

    [Header("Referencia a script PanelTransition")]
    [SerializeField] private PanelTransition panelTransition;


    private GameObject[] panels;

    private bool isGameOver;

    // Lista de paneles
    private void Awake()
    {
        panels = new[]
        { pauseMenuPanel,
          restartPanel,
          settingsPanel,
          controlsPanel,
          confirmMainMenuPanel
        };

        pauseCameraRenderers = pauseCameraModel.GetComponentsInChildren<Renderer>(true);
    }

    private void Start()
    {
        // Restablece el tiempo normal
        Time.timeScale = 1f;
        // Juego comienza sin estar pausado
        isPaused = false;

        SetPauseCameraVisible(false);
    }

    private void ShowPanel(GameObject panelToShow)
    {
        panelTransition.ShowPanel(panels, panelToShow, () =>
        {
            if (bateria != null)
                bateria.SetActive(panelToShow == pauseMenuPanel);
        });
    }

    // Methods to show different panels
    
    public void ShowSettingsPanel() => ShowPanel(settingsPanel);
    public void ShowControlsPanel() => ShowPanel(controlsPanel);
    public void ShowRestartPanel() => ShowPanel(restartPanel);
    public void ShowConfirmMainMenuPanel() => ShowPanel(confirmMainMenuPanel);

    public void ConfirmRestart()
    {
        // Tiempo se restaura para evitar inicio en pausa
        Time.timeScale = 1f;
        // Carga la escena inicial
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    // Reinicia la partida desde cero después de completar el juego.
    public void RetryFromVictory()
    {
        // Restablece el tiempo normal del juego.
        Time.timeScale = 1f;

        // Elimina el progreso guardado.
        ProgresoJuego.BorrarProgreso();

        // Vuelve a cargar la introducción de una partida nueva.
        SceneManager.LoadScene("IntroScene");
    }


    // Regresa al menú principal
    public void ReturnToMainMenu()
    {
        // Restablece el tiempo para que el menú no quede pausado
        Time.timeScale = 1f;

        // Carga la escena del main menu
        SceneManager.LoadScene("NewMainMenu");
    }

    public void ReturnToMainMenuWebGL()
    {
        // Restablece el tiempo para que el menú no quede pausado
        Time.timeScale = 1f;

        // Carga la escena del main menu
        SceneManager.LoadScene("MainMenuWebGL");
    }

    // Pause the game
    public void ShowPauseMenu()
    {
        hudInGame.SetActive(false);
        // Oculta los efectos de película durante la pausa
        if (filmEffectsCanvas != null)
            filmEffectsCanvas.SetActive(false);
        SetPauseCameraVisible(true);

        if (pauseCameraAnimation != null)
            pauseCameraAnimation.ShowPauseCamera();

        // Libera el cursor
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowPanel(pauseMenuPanel);

        isPaused = true;

        Quaternion pauseRotation = Quaternion.Euler(pauseViewPitch, 0f, 0f);
        if (pauseCameraAnimation != null)
        {
            pauseRotation = pauseCameraAnimation.GetSafePauseViewRotation(
                cameraPivot,
                pauseRotation);
        }

        AnimateView(pauseRotation);

        // Oculta al instante el jugador cercano
        if (pauseCameraAnimation != null)
            pauseCameraAnimation.HideTouchingProps();

        // Detiene el tiempo
        Time.timeScale = 0f;

    }

    public void BackToPause()
    {
        ShowPanel(pauseMenuPanel);
    }
    public void BackToGame()
    {
        // Evita iniciar varias animaciones si se pulsa más de una vez.
        if (!isPaused || isResuming)
            return;

        isResuming = true;

        AnimateView(gameplayViewRotation);

        // Inicia el movimiento de regreso a la pose cercana
        pauseCameraAnimation.HidePauseCamera(() =>
        {
            // Oculta la cámara y su Canvas cuando ya acabó el movimiento
            SetPauseCameraVisible(false);

            // Cierra el menú de pausa y vuelve a mostrar el HUD del juego
            pauseMenuPanel.SetActive(false);

            hudInGame.SetActive(true);

            // Muestra los efectos de película nuevamente
            if (filmEffectsCanvas != null)
                filmEffectsCanvas.SetActive(true);

            // Devuelve el control del cursor al jugador
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (pauseCameraAnimation != null)
                pauseCameraAnimation.RestoreHiddenProps();

            RestoreGameplayView();

            // Reanuda el tiempo y actualiza el estado de pausa
            Time.timeScale = 1f;
            isPaused = false;
            isResuming = false;
        });
    }

    //Metodo para final de la partida
    public void ShowGameOver()
    {
        isGameOver = true;
        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Muestra u oculta la cámara de pausa y su canvas
    private void SetPauseCameraVisible(bool visible)
    {
        foreach (Renderer visual in pauseCameraRenderers)
        {
            if (visual != null)
                visual.enabled = visible;
        }

        if (pauseWorldCanvas != null)
            pauseWorldCanvas.enabled = visible;
    }

    private void AnimateView(Quaternion targetRotation)
    {
        if (cameraPivot == null)
            return;

        if (viewTransition != null)
            StopCoroutine(viewTransition);

        viewTransition = StartCoroutine(RotateView(targetRotation));
    }

    private IEnumerator RotateView(Quaternion targetRotation)
    {
        Quaternion startRotation = cameraPivot.localRotation;
        float elapsed = 0f;

        while (elapsed < viewTransitionDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = viewTransitionDuration > 0f
                ? Mathf.Clamp01(elapsed / viewTransitionDuration)
                : 1f;

            cameraPivot.localRotation =
                Quaternion.Slerp(startRotation, targetRotation, t);

            yield return null;
        }

        cameraPivot.localRotation = targetRotation;
        viewTransition = null;
    }

    private void RestoreGameplayView()
    {
        if (cameraPivot == null)
            return;

        if (viewTransition != null)
            StopCoroutine(viewTransition);

        cameraPivot.localRotation = gameplayViewRotation;
        viewTransition = null;
    }
    private void Update()
    {
        //Comprueba que no se pueda pausar mientras GameOver esta activo
        if (isGameOver)
            return;

        // Comprueba que haya teclado disponible
        if (Keyboard.current == null)
            return;

        // Continua solo si ESC es presionado
        if (!Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        // Comprueba que los otros paneles no esten activos
        // Evita que ESC se active desde controles o confirmación 
        
        if ((settingsPanel != null && settingsPanel.activeSelf) ||
    (controlsPanel != null && controlsPanel.activeSelf) ||
    (restartPanel != null && restartPanel.activeSelf) ||
    (confirmMainMenuPanel != null && confirmMainMenuPanel.activeSelf))

        {
            return;
        }

        if (isPaused)
        {
            BackToGame();
        }
        else
        {
            ShowPauseMenu();
        }
    }

}
