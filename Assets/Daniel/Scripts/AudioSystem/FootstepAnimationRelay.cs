using UnityEngine;

namespace AudioSystem
{
    public class FootstepAnimationRelay : MonoBehaviour
    {
        [Header("Eventos de Sonido de Pasos")]
        [Tooltip("Sonido por defecto al caminar o moverse.")]
        [SerializeField] private SoundEventSO walkStepSound;

        [Tooltip("Opcional: Sonido distinto al correr o perseguir (si queda vacío usa Walk Step Sound).")]
        [SerializeField] private SoundEventSO runStepSound;

        [Header("Punto de Emisión")]
        [Tooltip("Opcional: Transform a la altura de los pies. Si está vacío, usa la posición de este objeto.")]
        [SerializeField] private Transform feetOrigin;

        private Vector3 EmissionPosition => feetOrigin != null ? feetOrigin.position : transform.position;

        // Llamar desde el Animation Event de caminar en el frame exacto en que el pie toca el suelo
        public void OnFootstep()
        {
            if (AudioManager.Instance == null || walkStepSound == null)
            {
                return;
            }

            AudioManager.Instance.PlayAtPosition(walkStepSound, EmissionPosition);
        }

        // Llamar desde el Animation Event de correr (opcional)
        public void OnRunFootstep()
        {
            if (AudioManager.Instance == null)
            {
                return;
            }

            SoundEventSO targetSound = runStepSound != null ? runStepSound : walkStepSound;
            if (targetSound != null)
            {
                AudioManager.Instance.PlayAtPosition(targetSound, EmissionPosition);
            }
        }
    }
}