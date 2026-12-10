using System.Collections.Generic;
using UnityEngine;

public class PauseCameraOcclusion : MonoBehaviour
{
    [Header("Ocultar props que tocan la cámara en pausa")]

    // Capas de los objetos que se tendrán en cuenta
    // durante la detección de elementos cercanos a la cámara.
    [SerializeField] private LayerMask obstructionMask;

    // Capas de objetos que deben permanecer visibles
    // aunque interfieran con la cámara.
    [SerializeField] private LayerMask protectedStructureMask;

    // Radio de detección alrededor de la cámara de pausa.
    [SerializeField] private float touchCheckRadius = 0.25f;

    // Referencia al jugador para comprobar si está demasiado cerca
    // de la cámara y necesita ocultarse temporalmente.
    [SerializeField] private Transform playerTransform;

    // Distancia máxima a la que se ocultará visualmente al jugador.
    [SerializeField] private float hidePlayerDistance = 2.5f;

    // Transform utilizado como centro de detección de objetos cercanos.
    [SerializeField] private Transform pauseCameraVisual;

    // Transform principal de movimiento de la cámara.
    // Permite excluir la propia cámara de las comprobaciones.
    [SerializeField] private Transform pauseCameraMotion;

    // Lista de los Renderer que fueron desactivados por este componente.
    // Se utiliza para poder restaurarlos posteriormente.
    private readonly List<Renderer> hiddenRenderers = new();


    // Detecta y oculta temporalmente los objetos que interfieren
    // con la cámara cuando se muestra el menú de pausa.
    public void HideTouchingProps()
    {
        // Restaura primero los objetos ocultados anteriormente
        // para evitar acumular referencias o dejar objetos desactivados.
        RestoreHiddenProps();

        // Utiliza la cámara visual como origen de detección.
        // Si no está asignada, utiliza el Transform de movimiento.
        Transform originTransform = pauseCameraVisual != null
            ? pauseCameraVisual
            : pauseCameraMotion;

        // Si no existe un origen válido, termina la comprobación.
        if (originTransform == null)
            return;

        // Obtiene la posición del origen y establece un radio mínimo de detección.
        Vector3 checkOrigin = originTransform.position;
        float radius = Mathf.Max(0.1f, touchCheckRadius);

        // Detecta todos los colliders dentro del área de comprobación,
        // teniendo en cuenta únicamente las capas configuradas.
        Collider[] hits = Physics.OverlapSphere(
            checkOrigin,
            radius,
            obstructionMask,
            QueryTriggerInteraction.Ignore);

        // Recorre los colliders encontrados para determinar
        // cuáles de sus objetos deben ocultarse.
        foreach (Collider hit in hits)
        {
            // Ignora las referencias que no contienen un collider válido.
            if (hit == null)
                continue;

            // Obtiene el valor de la capa del objeto detectado.
            int layerBit = 1 << hit.gameObject.layer;

            // Si pertenece a una capa protegida, conserva su visibilidad.
            if ((protectedStructureMask.value & layerBit) != 0)
                continue;

            // Evita ocultar la propia cámara o alguno de sus objetos hijos.
            if (hit.transform == pauseCameraMotion ||
                hit.transform.IsChildOf(pauseCameraMotion))
                continue;

            // Evita ocultar directamente al jugador durante esta comprobación.
            if (playerTransform != null &&
                (hit.transform == playerTransform ||
                 hit.transform.IsChildOf(playerTransform)))
                continue;

            // Busca los Renderer del objeto detectado y sus hijos inmediatos.
            foreach (Renderer rend in hit.GetComponentsInChildren<Renderer>(false))
                TryDisableRenderer(rend);

            // También comprueba los Renderer del objeto padre,
            // siempre que exista y no sea el objeto raíz del jugador.
            if (hit.transform.parent != null &&
                hit.transform.parent != playerTransform)
            {
                foreach (Renderer rend in hit.transform.parent.GetComponentsInChildren<Renderer>(false))
                    TryDisableRenderer(rend);
            }
        }

        // Comprueba por separado la distancia entre la cámara y el jugador.
        if (playerTransform != null)
        {
            float distToPlayer = Vector3.Distance(
                checkOrigin,
                playerTransform.position);

            // Si el jugador está dentro de la distancia establecida,
            // oculta temporalmente sus elementos visuales.
            if (distToPlayer <= Mathf.Max(0.5f, hidePlayerDistance))
            {
                foreach (Renderer rend in playerTransform.GetComponentsInChildren<Renderer>(false))
                    TryDisableRenderer(rend);
            }
        }
    }


    // Desactiva un Renderer y registra su referencia
    // para poder restaurarlo cuando termine la pausa.
    private void TryDisableRenderer(Renderer rend)
    {
        // Ignora referencias nulas, Renderer que ya están desactivados
        // o elementos que ya fueron registrados.
        if (rend == null || !rend.enabled || hiddenRenderers.Contains(rend))
            return;

        // Comprueba la capa del objeto que contiene el Renderer.
        int layerBit = 1 << rend.gameObject.layer;

        // Evita desactivar elementos que pertenezcan a capas protegidas.
        if ((protectedStructureMask.value & layerBit) != 0)
            return;

        // Desactiva la representación visual del objeto.
        rend.enabled = false;

        // Guarda la referencia para restaurarla posteriormente.
        hiddenRenderers.Add(rend);
    }


    // Reactiva los Renderer que fueron desactivados por este componente.
    public void RestoreHiddenProps()
    {
        // Recorre todos los elementos registrados.
        foreach (Renderer rend in hiddenRenderers)
        {
            // Comprueba que el objeto todavía exista antes de modificarlo.
            if (rend != null)
                rend.enabled = true;
        }

        // Limpia la lista después de restaurar los elementos.
        hiddenRenderers.Clear();
    }
}
