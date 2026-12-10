using UnityEngine;
using UnityEngine.AI;

namespace AI.Enemy
{
    public class EnemyContext
    {
        public static readonly int SpeedHash = Animator.StringToHash("Speed");
        public static readonly int IsDormantHash = Animator.StringToHash("IsDormant");
        public static readonly int IsAwakeningHash = Animator.StringToHash("IsAwakening");
        public static readonly int AwakenHash = Animator.StringToHash("Awaken");
        public static readonly int IsTeleportingHash = Animator.StringToHash("IsTeleporting");
        public static readonly int TeleportHash = Animator.StringToHash("Teleport");
        public static readonly int AttackHash = Animator.StringToHash("Attack");
        public static readonly int IsAttackingHash = Animator.StringToHash("IsAttacking");
        public static readonly int IsReachedHash = Animator.StringToHash("IsReached");

        public Transform Transform { get; }
        public NavMeshAgent Agent { get; }
        public Animator Animator { get; }
        public EnemyConfig Config { get; }
        public EnemyAudioController Audio { get; }
        public Transform Target { get; set; }
        public Transform[] PatrolPoints { get; }
        public Transform TeleportPoint { get; }

        public int CurrentPatrolIndex { get; set; }
        public float LastAttackTime { get; set; } = float.NegativeInfinity;

        public EnemyContext(
            Transform transform,
            NavMeshAgent agent,
            Animator animator,
            EnemyConfig config,
            EnemyAudioController audio,
            Transform target,
            Transform[] patrolPoints,
            Transform teleportPoint)
        {
            Transform = transform;
            Agent = agent;
            Animator = animator;
            Config = config;
            Audio = audio;
            Target = target;
            PatrolPoints = patrolPoints;
            TeleportPoint = teleportPoint;
        }

        public bool HasValidTarget()
        {
            return Target != null && Target.gameObject.activeInHierarchy;
        }

        public bool HasPatrolPoints()
        {
            return PatrolPoints != null && PatrolPoints.Length > 0;
        }

        public float GetDistanceToTarget()
        {
            if (!HasValidTarget())
            {
                return float.PositiveInfinity;
            }

            return Vector3.Distance(Transform.position, Target.position);
        }

        public bool IsTargetWithinRange(float range)
        {
            if (!HasValidTarget())
            {
                return false;
            }

            Vector3 offset = Target.position - Transform.position;
            return offset.sqrMagnitude <= range * range;
        }

        public bool IsAttackOffCooldown()
        {
            return Time.time >= LastAttackTime + Config.attackCooldown;
        }

        public bool CanAttackTarget()
        {
            return IsTargetWithinRange(Config.attackRange) && IsAttackOffCooldown();
        }
    }
}