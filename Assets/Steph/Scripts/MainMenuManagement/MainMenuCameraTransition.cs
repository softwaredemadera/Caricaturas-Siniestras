using UnityEngine;
using System;
using System.Collections;

public class MainMenuCameraTransition : MonoBehaviour
{
    [Header("Referencia a la cámara principal")]
    [SerializeField] private Transform mainCamera;
    [SerializeField] private Transform zoomTarget;

    [Header("Configuración de transición")]
    [SerializeField] private float transitionDuration = 1.5f;
    [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);

    [Header("Botón de Zoom Out")]
    [SerializeField] private GameObject zoomOutButton;

    // Tiempo de espera antes de mostrar el botón
    [SerializeField] private float buttonShowDelay = 0.3f;

    private bool hasZoomed = false;
    private bool isTransitioning = false;

    // Guarda la posición y rotación iniciales de la cámara
    private Vector3 initialPosition;
    private Quaternion initialRotation;

    // Indica si ya se guardó la posición inicial
    private bool initialPositionSaved = false;


    private void Start()
    {
        if (zoomOutButton != null)
            zoomOutButton.SetActive(false);
    }

    // Inicia el acercamiento y permite ejecutar una acción al finalizar
    public void ZoomToDevice(Action onComplete)
    {
        //Si la camara ya está cerca, ejecuta la acción directamente
        if (hasZoomed)
        {
            onComplete?.Invoke();
            return;
        }

        // Evitamos iniciar otra transición si ya estamos en medio de una
        if(isTransitioning)
            return;

        StartCoroutine(ZoomRoutine(onComplete));
    }

    // Inicia el alejamiento de la cámara hasta su posición inicial
    public void ZoomOutToInitialPosition()
    {
        // Comprueba que la cámara haya guardado su posición inicial
        if (!initialPositionSaved || isTransitioning)
            return;

        // Si ya está en la posición inicial, no hace nada
        if (!hasZoomed)
            return;

        StartCoroutine(ZoomOutRoutine());
    }


    // Controla el movimiento gradual de la cámara hacia el dispositivo
    private IEnumerator ZoomRoutine(Action onComplete)
    {
        isTransitioning = true;


        // Guarda la posición y rotación iniciales de la cámara la primera vez
        if (!initialPositionSaved)
        {
            initialPosition = mainCamera.position;
            initialRotation = mainCamera.rotation;
            initialPositionSaved = true;
        }

        // Guarda la posición y rotación actuales para esta transición
        Vector3 startPosition = mainCamera.position;
        Quaternion startRotation = mainCamera.rotation;


        float elapsedTime = 0f;

        // Interpola la posición y rotación durante la transición
        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;

            // Calcula el progreso de la transición entre 0 y 1
            float progress = Mathf.Clamp01(elapsedTime / transitionDuration);
            // Aplica la curva para controlar la velocidad del movimiento
            float curveValue = transitionCurve.Evaluate(progress);

            mainCamera.position = Vector3.Lerp(startPosition, zoomTarget.position, curveValue);
            mainCamera.rotation = Quaternion.Slerp(startRotation, zoomTarget.rotation, curveValue);

            yield return null;
        }

        // Ajusta la cámara a la posición y rotación exactas del objetivo
        mainCamera.position = zoomTarget.position;
        mainCamera.rotation = zoomTarget.rotation;

        // Actualiza el estado de la transción
        hasZoomed = true;
        isTransitioning = false;

        // Muestra el botón después del tiempo de espera configurado
        StartCoroutine(ShowZoomOutButton());

        // Ejecuta la acción proporcionada al finalizar la transición
        onComplete?.Invoke();
    }

    // Controla el alejamiento gradual de la cámara hasta su posición inicial
    private IEnumerator ZoomOutRoutine()
    {
        isTransitioning = true;

        // Guarda la posición y rotación actuales de la cámara
        Vector3 startPosition = mainCamera.position;
        Quaternion startRotation = mainCamera.rotation;

        float elapsedTime = 0f;

        // Interpola la posición y rotación durante la transición
        while (elapsedTime < transitionDuration)
        {
            elapsedTime += Time.deltaTime;

            // Calcula el progreso de la transición entre 0 y 1
            float progress = Mathf.Clamp01(elapsedTime / transitionDuration);

            // Aplica la misma curva utilizada para el acercamiento
            float curveValue = transitionCurve.Evaluate(progress);

            mainCamera.position = Vector3.Lerp(startPosition, initialPosition, curveValue);
            mainCamera.rotation = Quaternion.Slerp(startRotation, initialRotation, curveValue);

            yield return null;
        }

        // Ajusta la cámara a su posición y rotación iniciales exactas
        mainCamera.position = initialPosition;
        mainCamera.rotation = initialRotation;

        // Actualiza el estado de la transición
        hasZoomed = false;
        isTransitioning = false;

        // Oculta el botón al regresar a la posición inicial
        if (zoomOutButton != null)
            zoomOutButton.SetActive(false);
    }

    // Espera un tiempo antes de mostrar el botón de Zoom Out
    private IEnumerator ShowZoomOutButton()
    {
        yield return new WaitForSeconds(buttonShowDelay);

        if (zoomOutButton != null && hasZoomed)
            zoomOutButton.SetActive(true);
    }
}
