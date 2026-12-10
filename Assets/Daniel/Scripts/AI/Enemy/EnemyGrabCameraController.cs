using Unity.Cinemachine;
using UnityEngine;

namespace AI.Enemy
{
    public class EnemyGrabCameraController : MonoBehaviour
    {
        [Header("Referencias de Cámara (Cinemachine 3.1)")]
        [Tooltip("La CinemachineCamera emparentada al hueso de la mano del enemigo.")]
        [SerializeField] private CinemachineCamera grabCamera;

        [Header("Objeto a Alternar en Reached")]
        [Tooltip("GameObject que se desactivará al entrar en Reached y se reactivará al salir.")]
        [SerializeField] private GameObject objectToDisableOnReached;

        [Header("Configuración de Prioridad")]
        [Tooltip("Prioridad que tomará la cámara durante el estado Reached.")]
        [SerializeField] private int activePriority = 50;

        [Tooltip("Prioridad base cuando el enemigo no está agarrando al jugador.")]
        [SerializeField] private int inactivePriority = 0;

        private void Awake()
        {
            if (grabCamera == null)
            {
                Debug.LogWarning($"[{name}] EnemyGrabCameraController: No se ha asignado la Grab Camera.", this);
            }

            if (objectToDisableOnReached != null && !objectToDisableOnReached.activeSelf)
            {
                objectToDisableOnReached.SetActive(true);
            }

            // Garantizamos que la cámara inicie siempre en prioridad inactiva
            SetCameraPriority(inactivePriority);
        }

        private void OnDisable()
        {
            // Seguro crítico: si el enemigo se desactiva o destruye durante el agarre,
            // devolvemos el control de cámara y reactivamos el objeto si aplica.
            DeactivateGrabCamera();
        }

        public void ActivateGrabCamera()
        {
            SetCameraPriority(activePriority);
            SetTargetObjectActive(false);
        }

        public void DeactivateGrabCamera()
        {
            SetCameraPriority(inactivePriority);
            SetTargetObjectActive(true);
        }

        private void SetCameraPriority(int newPriority)
        {
            if (grabCamera == null)
            {
                return;
            }

            // En Cinemachine 3.1 la prioridad se asigna a través de Priority.Value
            grabCamera.Priority.Value = newPriority;
        }

        private void SetTargetObjectActive(bool isActive)
        {
            if (objectToDisableOnReached == null)
            {
                return;
            }

            if (objectToDisableOnReached.activeSelf != isActive)
            {
                objectToDisableOnReached.SetActive(isActive);
            }
        }
    }
}
