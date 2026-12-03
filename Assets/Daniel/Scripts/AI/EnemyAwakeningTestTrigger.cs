using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using System.Collections;

namespace AI.Enemy.Testing
{
    public class EnemyAwakeningTestTrigger : MonoBehaviour
    {
        [Header("Objetivo")]
        [SerializeField] private EnemyController targetEnemy;

        [Header("Teclas de Prueba")]
        [SerializeField] private Key awakenKey = Key.U;
        [SerializeField] private Key teleportKey = Key.Y;

        [Header("Eventos Adicionales (Opcional)")]
        [SerializeField] private UnityEvent onAwakenTriggered;
        [SerializeField] private UnityEvent onTeleportTriggered;

        private bool hasTriggeredAwaken;
        private bool hasTriggeredTeleport;

        private void Update()
        {
            if (Keyboard.current == null)
            {
                return;
            }

            if (!hasTriggeredAwaken && Keyboard.current[awakenKey].wasPressedThisFrame)
            {
                ExecuteAwakenTrigger();
            }

            if (!hasTriggeredTeleport && Keyboard.current[teleportKey].wasPressedThisFrame)
            {
                ExecuteTeleportTrigger();
            }

            if (hasTriggeredAwaken && hasTriggeredTeleport)
            {
                enabled = false;
            }
        }

        public void ExecuteAwakenTrigger()
        {
            if (hasTriggeredAwaken)
            {
                return;
            }

            hasTriggeredAwaken = true;

            if (targetEnemy != null)
            {
                targetEnemy.WakeUp();
            }
            else
            {
                Debug.LogWarning("EnemyAwakeningTestTrigger: No hay ningún EnemyController asignado.", this);
            }

            onAwakenTriggered?.Invoke();
        }

        public void ExecuteAwakenTriggerDelayed() //llamado desde el trigger para despertar al enemigo al entrar en la zona
        {
            StartCoroutine(AwakenNextFrame());
        }

        private IEnumerator AwakenNextFrame()
        {
            yield return null;
            ExecuteAwakenTrigger();
        }

        public void ExecuteTeleportTrigger()
        {
            if (hasTriggeredTeleport)
            {
                return;
            }

            hasTriggeredTeleport = true;

            if (targetEnemy != null)
            {
                targetEnemy.TriggerTeleport();
            }
            else
            {
                Debug.LogWarning("EnemyAwakeningTestTrigger: No hay ningún EnemyController asignado.", this);
            }

            onTeleportTriggered?.Invoke();
        }
    }
}