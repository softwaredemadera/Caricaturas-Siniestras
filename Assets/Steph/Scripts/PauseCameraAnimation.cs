
using System;
using System.Collections;
using UnityEngine;

public class PauseCameraAnimation : MonoBehaviour
{
    [SerializeField] private Transform pauseCameraMotion;

    [Header("Pose cercana a la cámara del jugador")]
    // Desplazamiento local aplicado a la posición original de la cámara de pausa.
    [SerializeField] private Vector3 closeOffset = new(0f, 0f, -0.25f);

    // Ajuste de rotación local para la pose cercana.
    [SerializeField] private Vector3 closeRotationOffset = Vector3.zero;

    [Header("Duración")]
    // Tiempo que tarda la cámara en completar una transición.
    [SerializeField] private float cameraMoveDuration = 0.5f;

    [Header("Componentes auxiliares")]
    // Gestiona las comprobaciones de colisión y calcula posiciones seguras.
    [SerializeField] private PauseCameraCollision collisionHandler;

    // Gestiona la ocultación y restauración de objetos que interfieren con la cámara.
    [SerializeField] private PauseCameraOcclusion occlusionHandler;

    // Poses originales de la cámara, guardadas al iniciar la escena.
    private Vector3 pausePosition;
    private Quaternion pauseRotation;

    // Poses calculadas para acercar la cámara al jugador.
    private Vector3 closePosition;
    private Quaternion closeRotation;

    // Permite controlar y detener una transición de cámara en curso.
    private Coroutine cameraTransition;

    private void Awake()
    {
        // Si no se asigna un objeto desde el Inspector,
        // utiliza el Transform del GameObject donde está este script.
        if (pauseCameraMotion == null)
            pauseCameraMotion = transform;

        // Guarda la posición y rotación iniciales como pose de pausa.
        pausePosition = pauseCameraMotion.localPosition;
        pauseRotation = pauseCameraMotion.localRotation;

        // Calcula la pose cercana aplicando los desplazamientos configurados.
        closePosition = pausePosition + closeOffset;
        closeRotation = pauseRotation * Quaternion.Euler(closeRotationOffset);

        // Coloca la cámara en su pose cercana al comenzar el juego.
        pauseCameraMotion.localPosition = closePosition;
        pauseCameraMotion.localRotation = closeRotation;
    }

    // Calcula una posición segura y anima la cámara hacia su pose de pausa.
    public void ShowPauseCamera()
    {
        Vector3 safePosition =
            collisionHandler.GetSafePausePosition(
                pauseCameraMotion,
                pausePosition);

        AnimateCamera(safePosition, pauseRotation);
    }

    // Anima la cámara de regreso a su pose cercana al reanudar el juego.
    // onComplete permite ejecutar una acción adicional al terminar la transición.
    public void HidePauseCamera(Action onComplete = null)
    {
        AnimateCamera(closePosition, closeRotation, onComplete);
    }

    // Delega al componente de colisiones el cálculo de una rotación segura
    // para evitar obstáculos en la vista de pausa.
    public Quaternion GetSafePauseViewRotation(
        Transform viewPivot,
        Quaternion desiredLocalRotation)
    {
        return collisionHandler.GetSafePauseViewRotation(
            viewPivot,
            desiredLocalRotation);
    }

    // Delega al componente de oclusión la detección y ocultación
    // de objetos que interfieren con la cámara de pausa.
    public void HideTouchingProps()
    {
        occlusionHandler.HideTouchingProps();
    }

    // Delega al componente de oclusión la restauración
    // de los objetos que fueron ocultados.
    public void RestoreHiddenProps()
    {
        occlusionHandler.RestoreHiddenProps();
    }

    // Inicia una transición de cámara.
    // Si ya existe una transición en curso, la detiene antes de comenzar otra.
    private void AnimateCamera(
        Vector3 targetPosition,
        Quaternion targetRotation,
        Action onComplete = null)
    {
        if (cameraTransition != null)
            StopCoroutine(cameraTransition);

        cameraTransition = StartCoroutine(
            MoveCamera(targetPosition, targetRotation, onComplete));
    }

    // Delega al componente de colisiones la comprobación de una posición segura
    // durante el desplazamiento de la cámara.
    private Vector3 GetSafeWorldPositionFromOrigin(
        Vector3 origin,
        Vector3 desiredPosition)
    {
        return collisionHandler.GetSafeWorldPositionFromOrigin(
            origin,
            desiredPosition);
    }

    // Ejecuta la transición gradual entre la posición y rotación actuales
    // y las posiciones y rotaciones objetivo.
    private IEnumerator MoveCamera(
        Vector3 targetPosition,
        Quaternion targetRotation,
        Action onComplete)
    {
        // Guarda la pose inicial de la transición.
        Vector3 startLocalPosition = pauseCameraMotion.localPosition;
        Vector3 startWorldPosition = pauseCameraMotion.position;
        Quaternion startRotation = pauseCameraMotion.localRotation;

        float elapsed = 0f;

        while (elapsed < cameraMoveDuration)
        {
            // Utiliza tiempo no escalado para que la animación funcione
            // incluso cuando el juego está pausado (Time.timeScale = 0).
            elapsed += Time.unscaledDeltaTime;

            // Calcula el progreso de la transición entre 0 y 1.
            float t = cameraMoveDuration > 0f
                ? Mathf.Clamp01(elapsed / cameraMoveDuration)
                : 1f;

            // Interpola la posición local hacia el destino.
            Vector3 desiredLocalPosition =
                Vector3.Lerp(startLocalPosition, targetPosition, t);

            // Convierte la posición local interpolada a coordenadas del mundo.
            Vector3 desiredWorldPosition = pauseCameraMotion.parent != null
                ? pauseCameraMotion.parent.TransformPoint(desiredLocalPosition)
                : desiredLocalPosition;

            // Comprueba que la nueva posición no atraviese obstáculos.
            pauseCameraMotion.position = GetSafeWorldPositionFromOrigin(
                startWorldPosition,
                desiredWorldPosition);

            // Interpola gradualmente la rotación hacia la orientación objetivo.
            pauseCameraMotion.localRotation =
                Quaternion.Slerp(startRotation, targetRotation, t);

            yield return null;
        }

        // Asegura la posición y rotación finales al terminar la transición.
        Vector3 finalWorldPosition = pauseCameraMotion.parent != null
            ? pauseCameraMotion.parent.TransformPoint(targetPosition)
            : targetPosition;

        pauseCameraMotion.position = GetSafeWorldPositionFromOrigin(
            startWorldPosition,
            finalWorldPosition);

        pauseCameraMotion.localRotation = targetRotation;

        // Indica que la transición terminó y ejecuta la acción opcional.
        cameraTransition = null;
        onComplete?.Invoke();
    }
}


