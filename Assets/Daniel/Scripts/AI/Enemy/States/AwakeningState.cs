using AI.FSM;

namespace AI.Enemy.States
{
    public class AwakeningState : BaseState
    {
        private readonly EnemyContext context;
        private float elapsedTime;

        public bool IsAwakeningFinished { get; private set; }

        public AwakeningState(EnemyContext context)
        {
            this.context = context;
        }

        public override void Enter()
        {
            elapsedTime = 0f;
            IsAwakeningFinished = false;

            if (context.Agent.isOnNavMesh)
            {
                context.Agent.isStopped = true;
                context.Agent.ResetPath();
            }

            if (context.Animator != null)
            {
                context.Animator.SetFloat(EnemyContext.SpeedHash, 0f);
                context.Animator.SetBool(EnemyContext.IsAwakeningHash, true);
                context.Animator.ResetTrigger(EnemyContext.AwakenHash);
                context.Animator.SetTrigger(EnemyContext.AwakenHash);
            }

            context.Audio?.StopBreathingLoop();
        }

        public override void Tick(float deltaTime)
        {
            if (IsAwakeningFinished)
            {
                return;
            }

            elapsedTime += deltaTime;
            if (elapsedTime >= context.Config.awakeningDuration)
            {
                NotifyAwakeningFinished();
            }
        }

        public override void Exit()
        {
            if (context.Animator != null)
            {
                context.Animator.SetBool(EnemyContext.IsAwakeningHash, false);
                context.Animator.ResetTrigger(EnemyContext.AwakenHash);
            }
        }

        public void NotifyAwakeningFinished()
        {
            IsAwakeningFinished = true;
        }
    }
}