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

    private bool hasZoomed = false;
    private bool isTransitioning = false;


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

    // Controla el movimiento gradual de la cámara hacia el dispositivo
    private IEnumerator ZoomRoutine(Action onComplete)
    {
        isTransitioning = true;


        // Guarda la posición y rotación iniciales de la cámara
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

        // Ejecuta la acción proporcionada al finalizar la transición
        onComplete?.Invoke();
    }

}
