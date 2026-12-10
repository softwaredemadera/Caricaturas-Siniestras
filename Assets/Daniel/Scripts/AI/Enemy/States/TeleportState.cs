using AI.FSM;
using UnityEngine;

namespace AI.Enemy.States
{
    public class TeleportState : BaseState
    {
        private readonly EnemyContext context;
        private float elapsedTime;

        public bool IsTeleportRequested { get; private set; }
        public bool IsTeleportFinished { get; private set; }

        public TeleportState(EnemyContext context)
        {
            this.context = context;
        }

        public override void Enter()
        {
            // Consumimos la solicitud inmediatamente para evitar que AddAnyTransition vuelva a dispararse
            IsTeleportRequested = false;
            IsTeleportFinished = false;
            elapsedTime = 0f;

            if (context.Agent.isOnNavMesh)
            {
                context.Agent.isStopped = true;
                context.Agent.ResetPath();
            }

            ExecuteTeleport();

            if (context.Animator != null)
            {
                context.Animator.SetFloat(EnemyContext.SpeedHash, 0f);
                context.Animator.SetBool(EnemyContext.IsTeleportingHash, true);
                context.Animator.ResetTrigger(EnemyContext.TeleportHash);
                context.Animator.SetTrigger(EnemyContext.TeleportHash);
            }

            context.Audio?.StartStateBreathingLoop(EnemyBreathType.Teleport);
            context.Audio?.PlayTeleport();
        }

        public override void Tick(float deltaTime)
        {
            if (IsTeleportFinished)
            {
                return;
            }

            elapsedTime += deltaTime;
            if (elapsedTime >= context.Config.teleportDuration)
            {
                NotifyTeleportFinished();
            }
        }

        public override void Exit()
        {
            if (context.Animator != null)
            {
                context.Animator.SetBool(EnemyContext.IsTeleportingHash, false);
                context.Animator.ResetTrigger(EnemyContext.TeleportHash);
            }

            context.Audio?.StopStateBreathingLoop(EnemyBreathType.Teleport);
        }

        public void RequestTeleport()
        {
            IsTeleportRequested = true;
        }

        public void NotifyTeleportFinished()
        {
            IsTeleportFinished = true;
        }

        private void ExecuteTeleport()
        {
            if (context.TeleportPoint == null)
            {
                Debug.LogWarning($"[{context.Transform.name}] TeleportState: No hay un TeleportPoint asignado.", context.Transform);
                return;
            }

            Vector3 targetPosition = context.TeleportPoint.position;
            Quaternion targetRotation = context.TeleportPoint.rotation;

            if (context.Agent != null && context.Agent.enabled)
            {
                context.Agent.Warp(targetPosition);
            }
            else
            {
                context.Transform.position = targetPosition;
            }

            context.Transform.rotation = targetRotation;
        }
    }
}