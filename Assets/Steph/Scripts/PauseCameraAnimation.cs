using System;
using System.Collections;
using UnityEngine;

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
    [SerializeField] private float viewCheckDistance = 2f;

    [Header("Ocultar props que tocan la cámara en pausa")]
    [SerializeField] private LayerMask protectedStructureMask;
    [SerializeField] private float touchCheckRadius = 0.25f;

    [SerializeField] private Transform playerTransform;
    [SerializeField] private float hidePlayerDistance = 2.5f;
    [SerializeField] private Transform pauseCameraVisual;
    private readonly System.Collections.Generic.List<Renderer> hiddenRenderers = new();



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

    public Quaternion GetSafePauseViewRotation(Transform viewPivot, Quaternion desiredLocalRotation)
    {
        if (viewPivot == null || playerViewCamera == null)
            return desiredLocalRotation;

        Quaternion parentRotation = viewPivot.parent != null
            ? viewPivot.parent.rotation
            : Quaternion.identity;
        Quaternion desiredWorldRotation = parentRotation * desiredLocalRotation;
        Vector3 origin = playerViewCamera.transform.position;
        float checkDistance = Mathf.Max(0.5f, viewCheckDistance);
        float radius = Mathf.Max(0.05f, castRadius);

        float[] angleCandidates = { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f };
        Quaternion bestWorldRotation = desiredWorldRotation;
        float bestDistance = GetViewClearDistance(
            origin,
            desiredWorldRotation * Vector3.forward,
            checkDistance,
            radius);

        foreach (float angle in angleCandidates)
        {
            Quaternion candidateRotation =
                Quaternion.AngleAxis(angle, Vector3.up) * desiredWorldRotation;
            float candidateDistance = GetViewClearDistance(
                origin,
                candidateRotation * Vector3.forward,
                checkDistance,
                radius);

            if (candidateDistance > bestDistance)
            {
                bestDistance = candidateDistance;
                bestWorldRotation = candidateRotation;
            }
        }

        return Quaternion.Inverse(parentRotation) * bestWorldRotation;
    }

    private void AnimateCamera(Vector3 targetPosition, Quaternion targetRotation, Action onComplete = null)
    {
        if (cameraTransition != null)
            StopCoroutine(cameraTransition);

        cameraTransition = StartCoroutine(
            MoveCamera(targetPosition, targetRotation, onComplete));
    }

    private Vector3 GetSafePausePosition()
    {
        Transform parent = pauseCameraMotion.parent;

        Vector3 targetWorldPosition = parent != null
            ? parent.TransformPoint(pausePosition)
            : pausePosition;

        Vector3 safeOrigin = playerViewCamera != null
            ? playerViewCamera.transform.position
            : pauseCameraMotion.position;

        Vector3 toTarget = targetWorldPosition - safeOrigin;
        float distance = toTarget.magnitude;

        if (distance <= 0.001f)
            return pauseCameraMotion.localPosition;

        Vector3 dir = toTarget / distance;
        float radius = Mathf.Max(0.15f, castRadius);
        float clearance = Mathf.Max(0.25f, surfaceClearance);

        if (Physics.SphereCast(
            safeOrigin,
            radius,
            dir,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            float safeDist = Mathf.Max(0.05f, hit.distance - clearance);
            targetWorldPosition = safeOrigin + dir * safeDist;
        }

        // Si el punto final sigue dentro de un collider, lo retrocede un poco hacia safeOrigin
        if (Physics.CheckSphere(targetWorldPosition, radius * 0.8f, obstructionMask, QueryTriggerInteraction.Ignore))
        {
            targetWorldPosition = Vector3.Lerp(safeOrigin, targetWorldPosition, 0.5f);
        }

        return parent != null
            ? parent.InverseTransformPoint(targetWorldPosition)
            : targetWorldPosition;
    }

    public void HideTouchingProps()
    {
        RestoreHiddenProps();

        Transform originTransform = pauseCameraVisual != null
            ? pauseCameraVisual
            : pauseCameraMotion;

        if (originTransform == null)
            return;

        Vector3 checkOrigin = originTransform.position;
        float radius = Mathf.Max(0.1f, touchCheckRadius);

        Collider[] hits = Physics.OverlapSphere(
            checkOrigin,
            radius,
            obstructionMask,
            QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            int layerBit = 1 << hit.gameObject.layer;
            if ((protectedStructureMask.value & layerBit) != 0)
                continue;

            if (hit.transform == pauseCameraMotion || hit.transform.IsChildOf(pauseCameraMotion))
                continue;

            if (playerTransform != null && (hit.transform == playerTransform || hit.transform.IsChildOf(playerTransform)))
                continue;

            foreach (Renderer rend in hit.GetComponentsInChildren<Renderer>(false))
                TryDisableRenderer(rend);

            if (hit.transform.parent != null && hit.transform.parent != playerTransform)
            {
                foreach (Renderer rend in hit.transform.parent.GetComponentsInChildren<Renderer>(false))
                    TryDisableRenderer(rend);
            }
        }

        if (playerTransform != null)
        {
            float distToPlayer = Vector3.Distance(checkOrigin, playerTransform.position);
            if (distToPlayer <= Mathf.Max(0.5f, hidePlayerDistance))
            {
                foreach (Renderer rend in playerTransform.GetComponentsInChildren<Renderer>(false))
                    TryDisableRenderer(rend);
            }
        }
    }


    private void TryDisableRenderer(Renderer rend)
    {
        if (rend == null || !rend.enabled || hiddenRenderers.Contains(rend))
            return;

        int layerBit = 1 << rend.gameObject.layer;
        if ((protectedStructureMask.value & layerBit) != 0)
            return;

        rend.enabled = false;
        hiddenRenderers.Add(rend);
    }

    public void RestoreHiddenProps()
    {
        foreach (Renderer rend in hiddenRenderers)
        {
            if (rend != null)
                rend.enabled = true;
        }

        hiddenRenderers.Clear();
    }


    private IEnumerator MoveCamera(Vector3 targetPosition, Quaternion targetRotation, Action onComplete)
    {
        Vector3 startLocalPosition = pauseCameraMotion.localPosition;
        Vector3 startWorldPosition = pauseCameraMotion.position;
        Quaternion startRotation = pauseCameraMotion.localRotation;
        float elapsed = 0f;

        while (elapsed < cameraMoveDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = cameraMoveDuration > 0f
                ? Mathf.Clamp01(elapsed / cameraMoveDuration)
                : 1f;

            Vector3 desiredLocalPosition =
                Vector3.Lerp(startLocalPosition, targetPosition, t);

            Vector3 desiredWorldPosition = pauseCameraMotion.parent != null
                ? pauseCameraMotion.parent.TransformPoint(desiredLocalPosition)
                : desiredLocalPosition;

            pauseCameraMotion.position = GetSafeWorldPositionFromOrigin(
                startWorldPosition,
                desiredWorldPosition);

            pauseCameraMotion.localRotation =
                Quaternion.Slerp(startRotation, targetRotation, t);

            yield return null;
        }

        Vector3 finalWorldPosition = pauseCameraMotion.parent != null
            ? pauseCameraMotion.parent.TransformPoint(targetPosition)
            : targetPosition;

        pauseCameraMotion.position = GetSafeWorldPositionFromOrigin(
            startWorldPosition,
            finalWorldPosition);
        pauseCameraMotion.localRotation = targetRotation;

        cameraTransition = null;
        onComplete?.Invoke();
    }

    private Vector3 GetSafeWorldPositionFromOrigin(Vector3 origin, Vector3 desiredPosition)
    {
        Vector3 offset = desiredPosition - origin;
        float distance = offset.magnitude;

        if (distance <= 0.001f)
            return desiredPosition;

        Vector3 direction = offset / distance;
        float effectiveRadius = Mathf.Max(0.1f, castRadius);
        float effectiveClearance = Mathf.Max(0.15f, surfaceClearance);

        if (Physics.SphereCast(
            origin,
            effectiveRadius,
            direction,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            float safeDistance = Mathf.Max(0f, hit.distance - effectiveClearance);
            return origin + direction * safeDistance;
        }

        return desiredPosition;
    }

    private float GetViewClearDistance(
        Vector3 origin,
        Vector3 direction,
        float distance,
        float radius)
    {
        if (Physics.SphereCast(
            origin,
            radius,
            direction,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            return hit.distance;
        }

        return distance;
    }
}

