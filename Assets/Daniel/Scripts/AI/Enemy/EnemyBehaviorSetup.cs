using AI.Enemy.States;
using AI.FSM;

namespace AI.Enemy
{
    public class EnemyBehaviorSetup
    {
        public DormantState Dormant { get; private set; }
        public AwakeningState Awakening { get; private set; }
        public TeleportState Teleport { get; private set; }
        public IdleState Idle { get; private set; }
        public PatrolState Patrol { get; private set; }
        public FollowState Follow { get; private set; }
        public AttackState Attack { get; private set; }
        public ReachedState Reached { get; private set; }

        public StateMachine Build(EnemyContext context)
        {
            StateMachine stateMachine = new StateMachine();

            Dormant = new DormantState(context);
            Awakening = new AwakeningState(context);
            Teleport = new TeleportState(context);
            Idle = new IdleState(context);
            Patrol = new PatrolState(context);
            Follow = new FollowState(context);
            Attack = new AttackState(context);
            Reached = new ReachedState(context);

            // Transición global de Teletransporte (desde cualquier estado -> Teleport -> Idle)
            stateMachine.AddAnyTransition(
                Teleport,
                () => Teleport.IsTeleportRequested
            );
            stateMachine.AddTransition(
                Teleport,
                Idle,
                () => Teleport.IsTeleportFinished
            );

            // Transición única de inicio (Dormant -> Awakening -> Idle)
            stateMachine.AddTransition(
                Dormant,
                Awakening,
                () => Dormant.IsAwakeningTriggered
            );
            stateMachine.AddTransition(
                Awakening,
                Idle,
                () => Awakening.IsAwakeningFinished
            );

            // Transiciones desde Idle
            stateMachine.AddTransition(
                Idle,
                Follow,
                () => context.IsTargetWithinRange(context.Config.detectionRange)
            );
            stateMachine.AddTransition(
                Idle,
                Patrol,
                () => Idle.IsIdleComplete && context.HasPatrolPoints()
            );

            // Transiciones desde Patrol
            stateMachine.AddTransition(
                Patrol,
                Follow,
                () => context.IsTargetWithinRange(context.Config.detectionRange)
            );
            stateMachine.AddTransition(
                Patrol,
                Idle,
                () => Patrol.HasReachedWaypoint
            );

            // Transiciones desde Follow
            stateMachine.AddTransition(
                Follow,
                Attack,
                context.CanAttackTarget
            );
            stateMachine.AddTransition(
                Follow,
                Idle,
                () => !context.IsTargetWithinRange(context.Config.loseTargetRange)
            );

            // Transiciones desde Attack (acertado -> Reached | fallido -> Follow o Idle)
            stateMachine.AddTransition(
                Attack,
                Reached,
                () => Attack.IsAttackFinished && Attack.DidHitTarget
            );
            stateMachine.AddTransition(
                Attack,
                Follow,
                () => Attack.IsAttackFinished
                    && !Attack.DidHitTarget
                    && context.IsTargetWithinRange(context.Config.detectionRange)
            );
            stateMachine.AddTransition(
                Attack,
                Idle,
                () => Attack.IsAttackFinished
                    && !Attack.DidHitTarget
                    && !context.IsTargetWithinRange(context.Config.detectionRange)
            );

            // Transiciones desde Reached (prioridad: perseguir > patrullar > reposo)
            stateMachine.AddTransition(
                Reached,
                Follow,
                () => Reached.IsRecoveryComplete
                    && context.IsTargetWithinRange(context.Config.detectionRange)
            );
            stateMachine.AddTransition(
                Reached,
                Patrol,
                () => Reached.IsRecoveryComplete
                    && !context.IsTargetWithinRange(context.Config.detectionRange)
                    && context.HasPatrolPoints()
            );
            stateMachine.AddTransition(
                Reached,
                Idle,
                () => Reached.IsRecoveryComplete
                    && !context.IsTargetWithinRange(context.Config.detectionRange)
                    && !context.HasPatrolPoints()
            );

            return stateMachine;
        }
    }
}