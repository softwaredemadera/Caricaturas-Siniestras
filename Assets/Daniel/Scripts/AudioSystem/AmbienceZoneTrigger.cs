using UnityEngine;

namespace AudioSystem
{
    [RequireComponent(typeof(Collider))]
    public class AmbienceZoneTrigger : MonoBehaviour
    {
        [Header("Ambiente de esta Zona")]
        [SerializeField] private SoundEventSO zoneAmbience;

        [Tooltip("Tiempo en segundos que tarda la transición suave hacia este ambiente.")]
        [Min(0.1f)]
        [SerializeField] private float fadeDuration = 2.5f;

        [Header("Opciones")]
        [Tooltip("Si está activado, al salir de la zona detiene el ambiente (útil si no hay otra zona contigua).")]
        [SerializeField] private bool stopAmbienceOnExit = false;

        [SerializeField] private Color gizmoColor = new Color(0.2f, 0.7f, 1f, 0.25f);

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<CharacterController>() == null)
            {
                return;
            }

            if (AudioManager.Instance != null && zoneAmbience != null)
            {
                AudioManager.Instance.SetAmbience(zoneAmbience, fadeDuration);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (!stopAmbienceOnExit || other.GetComponent<CharacterController>() == null)
            {
                return;
            }

            AudioManager.Instance?.StopAmbience(fadeDuration);
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = GetComponent<BoxCollider>();
            if (box == null)
            {
                return;
            }

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = gizmoColor;
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
    }
}