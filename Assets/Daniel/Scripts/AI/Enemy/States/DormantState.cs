using AI.FSM;

namespace AI.Enemy.States
{
    public class DormantState : BaseState
    {
        private readonly EnemyContext context;

        public bool IsAwakeningTriggered { get; private set; }

        public DormantState(EnemyContext context)
        {
            this.context = context;
        }

        public override void Enter()
        {
            IsAwakeningTriggered = false;

            if (context.Agent.isOnNavMesh)
            {
                context.Agent.isStopped = true;
                context.Agent.ResetPath();
            }

            if (context.Animator != null)
            {
                context.Animator.SetFloat(EnemyContext.SpeedHash, 0f);
                context.Animator.SetBool(EnemyContext.IsDormantHash, true);
            }
        }

        public override void Exit()
        {
            if (context.Animator != null)
            {
                context.Animator.SetBool(EnemyContext.IsDormantHash, false);
            }
        }

        public void TriggerAwakening()
        {
            IsAwakeningTriggered = true;
        }
    }
}