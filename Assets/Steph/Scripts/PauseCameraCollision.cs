using UnityEngine;

public class PauseCameraCollision : MonoBehaviour
{
    [Header("Configuración de colisiones")]
    // Cámara principal del jugador, utilizada como punto de origen
    // para las comprobaciones de obstáculos.
    [SerializeField] private Camera playerViewCamera;

    // Capas que deben detectarse durante las comprobaciones de colisión.
    [SerializeField] private LayerMask obstructionMask;

    // Radio de la esfera utilizada para detectar obstáculos.
    [SerializeField] private float castRadius = 0.3f;

    // Distancia de seguridad que se mantiene respecto a una superficie detectada.
    [SerializeField] private float surfaceClearance = 0.1f;

    // Distancia máxima utilizada para comprobar si una dirección de vista está despejada.
    [SerializeField] private float viewCheckDistance = 2f;

    // Calcula una posición segura para la cámara de pausa,
    // evitando que atraviese paredes u otros obstáculos.
    public Vector3 GetSafePausePosition(
        Transform cameraMotion,
        Vector3 pausePosition)
    {
        // Obtiene el padre de la cámara para convertir posiciones
        // entre el espacio local y el espacio del mundo.
        Transform parent = cameraMotion.parent;

        // Convierte la posición objetivo a coordenadas del mundo.
        Vector3 targetWorldPosition = parent != null
            ? parent.TransformPoint(pausePosition)
            : pausePosition;

        // Utiliza la cámara del jugador como origen de la comprobación.
        // Si no está asignada, utiliza la posición actual de la cámara de pausa.
        Vector3 safeOrigin = playerViewCamera != null
            ? playerViewCamera.transform.position
            : cameraMotion.position;

        // Calcula la dirección y distancia entre el origen y la posición objetivo.
        Vector3 toTarget = targetWorldPosition - safeOrigin;
        float distance = toTarget.magnitude;

        // Si ambas posiciones prácticamente coinciden,
        // conserva la posición local actual de la cámara.
        if (distance <= 0.001f)
            return cameraMotion.localPosition;

        // Normaliza la dirección para obtener un vector de magnitud 1.
        Vector3 dir = toTarget / distance;

        // Establece valores mínimos para el radio y la distancia de seguridad.
        float radius = Mathf.Max(0.15f, castRadius);
        float clearance = Mathf.Max(0.25f, surfaceClearance);

        // Lanza una esfera desde el origen hacia la posición objetivo
        // para detectar si existe algún obstáculo en el recorrido.
        if (Physics.SphereCast(
            safeOrigin,
            radius,
            dir,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            // Si encuentra un obstáculo, calcula una posición anterior
            // al punto de impacto para evitar que la cámara lo atraviese.
            float safeDist = Mathf.Max(0.05f, hit.distance - clearance);
            targetWorldPosition = safeOrigin + dir * safeDist;
        }

        // Comprueba si la posición calculada todavía se encuentra
        // dentro de algún obstáculo.
        if (Physics.CheckSphere(
            targetWorldPosition,
            radius * 0.8f,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            // Si detecta una superposición, acerca la posición a la mitad
            // de la distancia entre el origen y el destino.
            targetWorldPosition = Vector3.Lerp(
                safeOrigin,
                targetWorldPosition,
                0.5f);
        }

        // Convierte la posición segura nuevamente a coordenadas locales
        // si la cámara tiene un objeto padre.
        return parent != null
            ? parent.InverseTransformPoint(targetWorldPosition)
            : targetWorldPosition;
    }

    // Calcula una rotación alternativa para la cámara de pausa
    // cuando la dirección de vista deseada está bloqueada por obstáculos.
    public Quaternion GetSafePauseViewRotation(
        Transform viewPivot,
        Quaternion desiredLocalRotation)
    {
        // Si falta el punto de referencia o la cámara del jugador,
        // conserva la rotación solicitada.
        if (viewPivot == null || playerViewCamera == null)
            return desiredLocalRotation;

        // Obtiene la rotación del padre para convertir
        // la rotación deseada de local a mundo.
        Quaternion parentRotation = viewPivot.parent != null
            ? viewPivot.parent.rotation
            : Quaternion.identity;

        Quaternion desiredWorldRotation =
            parentRotation * desiredLocalRotation;

        // Define el origen de las comprobaciones desde la cámara del jugador.
        Vector3 origin = playerViewCamera.transform.position;

        // Establece valores mínimos para la distancia y el radio de detección.
        float checkDistance = Mathf.Max(0.5f, viewCheckDistance);
        float radius = Mathf.Max(0.05f, castRadius);

        // Ángulos alternativos que se probarán alrededor del eje vertical.
        float[] angleCandidates =
        {
            0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f
        };

        // Inicialmente considera como mejor opción la rotación deseada.
        Quaternion bestWorldRotation = desiredWorldRotation;

        // Comprueba qué distancia está despejada en la dirección inicial.
        float bestDistance = GetViewClearDistance(
            origin,
            desiredWorldRotation * Vector3.forward,
            checkDistance,
            radius);

        // Evalúa las rotaciones alternativas para encontrar
        // la dirección que tenga mayor distancia libre de obstáculos.
        foreach (float angle in angleCandidates)
        {
            // Genera una rotación alternativa alrededor del eje vertical.
            Quaternion candidateRotation =
                Quaternion.AngleAxis(angle, Vector3.up) * desiredWorldRotation;

            // Comprueba cuánto espacio libre existe en esa dirección.
            float candidateDistance = GetViewClearDistance(
                origin,
                candidateRotation * Vector3.forward,
                checkDistance,
                radius);

            // Si encuentra una dirección más despejada,
            // actualiza la mejor distancia y la rotación seleccionada.
            if (candidateDistance > bestDistance)
            {
                bestDistance = candidateDistance;
                bestWorldRotation = candidateRotation;
            }
        }

        // Convierte la rotación seleccionada nuevamente a espacio local.
        return Quaternion.Inverse(parentRotation) * bestWorldRotation;
    }

    // Comprueba si existe un obstáculo entre una posición inicial
    // y una posición objetivo durante el movimiento de la cámara.
    public Vector3 GetSafeWorldPositionFromOrigin(
        Vector3 origin,
        Vector3 desiredPosition)
    {
        // Calcula el desplazamiento entre el origen y el destino.
        Vector3 offset = desiredPosition - origin;
        float distance = offset.magnitude;

        // Si no existe un desplazamiento significativo,
        // conserva la posición objetivo.
        if (distance <= 0.001f)
            return desiredPosition;

        // Obtiene la dirección normalizada del desplazamiento.
        Vector3 direction = offset / distance;

        // Establece valores mínimos para el radio y la distancia de seguridad.
        float effectiveRadius = Mathf.Max(0.1f, castRadius);
        float effectiveClearance = Mathf.Max(0.15f, surfaceClearance);

        // Lanza una esfera desde el origen hacia el destino
        // para detectar obstáculos durante el desplazamiento.
        if (Physics.SphereCast(
            origin,
            effectiveRadius,
            direction,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            // Si encuentra un obstáculo, devuelve una posición
            // anterior al punto de impacto para evitar atravesarlo.
            float safeDistance = Mathf.Max(0f, hit.distance - effectiveClearance);
            return origin + direction * safeDistance;
        }

        // Si no encuentra obstáculos, conserva la posición solicitada.
        return desiredPosition;
    }

    // Calcula la distancia libre de obstáculos en una dirección determinada.
    // Se utiliza para comparar las distintas rotaciones de la cámara.
    private float GetViewClearDistance(
        Vector3 origin,
        Vector3 direction,
        float distance,
        float radius)
    {
        // Comprueba si existe algún obstáculo en la dirección indicada.
        if (Physics.SphereCast(
            origin,
            radius,
            direction,
            out RaycastHit hit,
            distance,
            obstructionMask,
            QueryTriggerInteraction.Ignore))
        {
            // Si encuentra un obstáculo, devuelve la distancia hasta el impacto.
            return hit.distance;
        }

        // Si no encuentra obstáculos, devuelve la distancia completa comprobada.
        return distance;
    }
}
