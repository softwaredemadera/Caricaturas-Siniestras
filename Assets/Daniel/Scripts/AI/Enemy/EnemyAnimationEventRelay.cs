using UnityEngine;

namespace AI.Enemy
{
    public class EnemyAnimationEventRelay : MonoBehaviour
    {
        private EnemyController controller;

        private void Awake()
        {
            controller = GetComponentInParent<EnemyController>();
        }

        public void OnWalkFootstep()
        {
            controller?.OnWalkFootstep();
        }

        public void OnRunFootstep()
        {
            controller?.OnRunFootstep();
        }

        public void OnAwakeningStarted()
        {
            controller?.OnAwakeningStarted();
        }

        public void OnAwakeningFinished()
        {
            controller?.OnAwakeningFinished();
        }

        public void OnTeleportFinished()
        {
            controller?.OnTeleportFinished();
        }

        public void OnAttackHit()
        {
            controller?.OnAttackHit();
        }

        public void OnAttackFinished()
        {
            controller?.OnAttackFinished();
        }

        public void OnReachedStarted()
        {
            controller?.OnReachedStarted();
        }

        public void OnReachedFinished()
        {
            controller?.OnReachedFinished();
        }
    }
}