using AI.FSM;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace AI.Enemy
{
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(EnemyAudioController))]
    public class EnemyController : MonoBehaviour
    {
        [Header("Configuración")]
        [SerializeField] private EnemyConfig config;

        [Header("Referencias")]
        [SerializeField] private Animator animator;
        [SerializeField] private EnemyAudioController audioController;
        [SerializeField] private Transform targetOverride;
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private Transform teleportPoint;

        [Header("Eventos de Cinemática (Reached)")]
        [SerializeField] private UnityEvent onReachedEnter;
        [SerializeField] private UnityEvent onReachedExit;

        [Header("Depuración")]
        [SerializeField] private bool showDebugLogs = true;

        private NavMeshAgent agent;
        private EnemyContext context;
        private EnemyBehaviorSetup behaviorSetup;
        private StateMachine stateMachine;
        private bool hasEverAwakened;
        private bool hasEverTeleported;

        public string CurrentStateName => stateMachine?.CurrentState?.GetType().Name ?? "None";

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();

            if (audioController == null)
            {
                audioController = GetComponent<EnemyAudioController>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (config == null)
            {
                Debug.LogError("EnemyController: Falta asignar un EnemyConfig en el Inspector.", this);
                enabled = false;
                return;
            }

            Transform target = ResolveTarget();

            context = new EnemyContext(
                transform,
                agent,
                animator,
                config,
                audioController,
                target,
                patrolPoints,
                teleportPoint
            );
            behaviorSetup = new EnemyBehaviorSetup();
            stateMachine = behaviorSetup.Build(context);

            SubscribeToStateEvents();
        }

        private void Start()
        {
            stateMachine.SetInitialState(behaviorSetup.Dormant);

            if (showDebugLogs)
            {
                Debug.Log($"[{name}] Estado inicial: {CurrentStateName}", this);
            }
        }

        private void Update()
        {
            string previousState = showDebugLogs ? CurrentStateName : null;
            stateMachine.Tick(Time.deltaTime);

            if (showDebugLogs && previousState != CurrentStateName)
            {
                Debug.Log($"[{name}] Transición: {previousState} -> {CurrentStateName}", this);
            }
        }

        private void FixedUpdate()
        {
            stateMachine.FixedTick(Time.fixedDeltaTime);
        }

        private void OnDestroy()
        {
            UnsubscribeFromStateEvents();
        }

        public void WakeUp()
        {
            if (hasEverAwakened)
            {
                return;
            }

            if (stateMachine != null && stateMachine.CurrentState == behaviorSetup.Dormant)
            {
                hasEverAwakened = true;
                behaviorSetup.Dormant.TriggerAwakening();
            }
        }

        public void TriggerTeleport()
        {
            if (hasEverTeleported || stateMachine == null)
            {
                return;
            }

            hasEverTeleported = true;
            hasEverAwakened = true;
            behaviorSetup.Teleport.RequestTeleport();
        }

        // --- Eventos de Animación: Audio de Inicio ---

        public void OnAwakeningStarted()
        {
            audioController?.PlayAwakenStart();
        }

        public void OnReachedStarted()
        {
            audioController?.PlayReachedStart();
        }

        // --- Eventos de Animación: Pasos ---

        public void OnWalkFootstep()
        {
            audioController?.PlayWalkFootstep();
        }

        public void OnRunFootstep()
        {
            audioController?.PlayRunFootstep();
        }

        // --- Eventos de Animación: Flujo de Estados ---

        public void OnAwakeningFinished()
        {
            if (stateMachine != null && stateMachine.CurrentState == behaviorSetup.Awakening)
            {
                behaviorSetup.Awakening.NotifyAwakeningFinished();
            }
        }

        public void OnTeleportFinished()
        {
            if (stateMachine != null && stateMachine.CurrentState == behaviorSetup.Teleport)
            {
                behaviorSetup.Teleport.NotifyTeleportFinished();
            }
        }

        public void OnAttackHit()
        {
            if (stateMachine.CurrentState == behaviorSetup.Attack)
            {
                behaviorSetup.Attack.NotifyAttackHit();
            }
        }

        public void OnAttackFinished()
        {
            if (stateMachine.CurrentState == behaviorSetup.Attack)
            {
                behaviorSetup.Attack.NotifyAttackFinished();
            }
        }

        public void OnReachedFinished()
        {
            if (stateMachine.CurrentState == behaviorSetup.Reached)
            {
                behaviorSetup.Reached.NotifyRecoveryFinished();
            }
        }

        private void SubscribeToStateEvents()
        {
            if (behaviorSetup?.Reached == null)
            {
                return;
            }

            behaviorSetup.Reached.OnEntered += HandleReachedEntered;
            behaviorSetup.Reached.OnExited += HandleReachedExited;
        }

        private void UnsubscribeFromStateEvents()
        {
            if (behaviorSetup?.Reached == null)
            {
                return;
            }

            behaviorSetup.Reached.OnEntered -= HandleReachedEntered;
            behaviorSetup.Reached.OnExited -= HandleReachedExited;
        }

        private void HandleReachedEntered()
        {
            onReachedEnter?.Invoke();
        }

        private void HandleReachedExited()
        {
            onReachedExit?.Invoke();
        }

        private Transform ResolveTarget()
        {
            if (targetOverride != null)
            {
                return targetOverride;
            }

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                return playerObject.transform;
            }

            Debug.LogWarning("EnemyController: No se encontró ningún objeto con el tag 'Player'.", this);
            return null;
        }

        private void OnDrawGizmosSelected()
        {
            if (config != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawWireSphere(transform.position, config.detectionRange);

                Gizmos.color = new Color(1f, 0.5f, 0f);
                Gizmos.DrawWireSphere(transform.position, config.loseTargetRange);

                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, config.attackRange);
            }

            if (teleportPoint != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(teleportPoint.position, 0.4f);
                Gizmos.DrawLine(transform.position, teleportPoint.position);
            }

            if (patrolPoints == null || patrolPoints.Length == 0)
            {
                return;
            }

            Gizmos.color = Color.cyan;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] == null)
                {
                    continue;
                }

                Gizmos.DrawSphere(patrolPoints[i].position, 0.25f);

                Transform nextPoint = patrolPoints[(i + 1) % patrolPoints.Length];
                if (nextPoint != null && patrolPoints.Length > 1)
                {
                    Gizmos.DrawLine(patrolPoints[i].position, nextPoint.position);
                }
            }
        }
    }
}