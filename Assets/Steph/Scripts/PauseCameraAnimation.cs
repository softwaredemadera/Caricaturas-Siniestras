using System;
using UnityEngine;
using System.Collections;
public class PauseCameraAnimation : MonoBehaviour
{
    [SerializeField] private Transform pauseCameraMotion;

    [Header("Pose cercana a la cámara del jugador")]
    // Desplazamiento local desde la pose de pausa
    [SerializeField] private Vector3 closeOffset = new(0f, 0f, -0.25f);
    // Permite inclinar ligeramente la cámara al acercarla
    [SerializeField] private Vector3 closeRotationOffset = Vector3.zero;

    [Header("Duración")]
    [SerializeField] private float cameraMoveDuration = 0.5f;


    [SerializeField] private Camera playerViewCamera;
    [SerializeField] private LayerMask obstructionMask;
    [SerializeField] private float castRadius = 0.2f;
    [SerializeField] private float surfaceClearance = 0.08f;

    // Poses que se guardan al comenzar la escena
    private Vector3 pausePosition;
    private Quaternion pauseRotation;
    private Vector3 closePosition;
    private Quaternion closeRotation;
    // Referencia para poder detener una transición anterior
    private Coroutine cameraTransition;

    private void Awake()
    {
        // Si no hay un objeto en el Inspector,
        // el script moverá el objeto donde está colocado
        if (pauseCameraMotion == null)
            pauseCameraMotion = transform;

        if (playerViewCamera == null)
            playerViewCamera = Camera.main;

        if (obstructionMask.value == 0)
            obstructionMask = Physics.DefaultRaycastLayers;

        // Conserva como pose pausa la posición en la escena
        pausePosition = pauseCameraMotion.localPosition;
        pauseRotation = pauseCameraMotion.localRotation;

        // Calcula la pose cercana como un desplazamiento respecto a la pose de pausa
        closePosition = pausePosition + closeOffset;
        closeRotation = pauseRotation * Quaternion.Euler(closeRotationOffset);

        // Durante el juego, el modelo se queda en la pose cercana.
        pauseCameraMotion.localPosition = closePosition;
        pauseCameraMotion.localRotation = closeRotation;
    }

    // Al pausar, mueve la cámara desde la pose cercana
    // hasta la pose alejada guardada desde la escena
    public void ShowPauseCamera()
    {
        Vector3 safePosition = GetSafePausePosition();
        AnimateCamera(safePosition, pauseRotation);
    }

    // Al reanudar, devuelve la cámara a la pose cercana
    // onComplete permite ejecutar otra acción al acabar el movimiento
    public void HidePauseCamera(Action onComplete = null)
    {
        AnimateCamera(closePosition, closeRotation, onComplete);
    }

    private void AnimateCamera(Vector3 targetPosition, Quaternion targetRotation, Action onComplete = null)
    {
        // Detiene una animación previa para evitar que dos
        // movimientos intenten controlar el mismo objeto
        if (cameraTransition != null)
            StopCoroutine(cameraTransition);

        // Inicia el movimiento y guarda la referencia a la corrutina
        cameraTransition = StartCoroutine(
            MoveCamera(targetPosition, targetRotation, onComplete));
    }

    private Vector3 GetSafePausePosition()
    {
        Transform parent = pauseCameraMotion.parent;

        Vector3 targetWorldPosition = parent != null
            ? parent.TransformPoint(pausePosition)
            : pausePosition;

        if (playerViewCamera == null)
            return pausePosition;

        Vector3 origin = playerViewCamera.transform.position;
        Vector3 directionToTarget = targetWorldPosition - origin;
        float distance = directionToTarget.magnitude;

        if (distance <= 0.001f)
            return pausePosition;

        Vector3 direction = directionToTarget.normalized;

        // Busca obstáculos entre la vista del jugador y la pose de pausa.
        if (Physics.SphereCast(
            origin,
            castRadius,
            direction,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            // Coloca la cámara un poco antes de la superficie del obstáculo
            float safeDistance = Mathf.Max(0f, hit.distance - surfaceClearance);
            targetWorldPosition = origin + direction * safeDistance;
        }

        // La animación usa posición local, así que convertimos el destino
        return parent != null
            ? parent.InverseTransformPoint(targetWorldPosition)
            : targetWorldPosition;
    }
    private IEnumerator MoveCamera(Vector3 targetPosition, Quaternion targetRotation, Action onComplete)
    {
        // Guarda la pose actual como inicio del movimiento
        Vector3 startPosition = pauseCameraMotion.localPosition;
        Quaternion startRotation = pauseCameraMotion.localRotation;
        float elapsed = 0f;

        // Avanza hasta completar la duración indicada
        while (elapsed < cameraMoveDuration)
        {
            // Usa tiempo real para que la animación funcione
            // aunque Time.timeScale sea 0 durante la pausa
            elapsed += Time.unscaledDeltaTime;

            // Convierte el tiempo transcurrido en un valor de 0 a 1
            float t = cameraMoveDuration > 0f
                ? Mathf.Clamp01(elapsed / cameraMoveDuration)
                : 1f;

            // Interpola la posición y limita cada tramo para que la cámara
            // no atraviese un obstáculo durante la animación.
            Vector3 desiredLocalPosition =
                Vector3.Lerp(startPosition, targetPosition, t);
            Vector3 desiredWorldPosition = pauseCameraMotion.parent != null
                ? pauseCameraMotion.parent.TransformPoint(desiredLocalPosition)
                : desiredLocalPosition;
            Vector3 safeWorldPosition = GetSafeWorldPosition(
                pauseCameraMotion.position,
                desiredWorldPosition);

            pauseCameraMotion.position = safeWorldPosition;

            pauseCameraMotion.localRotation =
                Quaternion.Slerp(startRotation, targetRotation, t);

            // Espera al siguiente fotograma
            yield return null;
        }

        // Fija la pose final para evitar diferencias de redondeo
        Vector3 finalWorldPosition = pauseCameraMotion.parent != null
            ? pauseCameraMotion.parent.TransformPoint(targetPosition)
            : targetPosition;
        pauseCameraMotion.position = GetSafeWorldPosition(
            pauseCameraMotion.position,
            finalWorldPosition);
        pauseCameraMotion.localRotation = targetRotation;
        // Indica que ya no hay una transición activa
        cameraTransition = null;

        // Ejecuta la acción de finalización, si se proporcionó una
        onComplete?.Invoke();

    }

    private Vector3 GetSafeWorldPosition(Vector3 origin, Vector3 desiredPosition)
    {
        Vector3 offset = desiredPosition - origin;
        float distance = offset.magnitude;

        if (distance <= 0.001f)
            return desiredPosition;

        Vector3 direction = offset / distance;

        if (Physics.SphereCast(
            origin,
            castRadius,
            direction,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            return origin + direction * Mathf.Max(0f, hit.distance - surfaceClearance);
        }

        return desiredPosition;
    }

}
