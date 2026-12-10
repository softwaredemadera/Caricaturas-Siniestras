using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using AI.Enemy;

[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraPivot;

    [Header("Movimiento")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float sprintSpeed = 6.5f;
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float jumpHeight = 1.1f;
    [SerializeField] private float gravity = -20f;

    [Header("Stamina")]
    [SerializeField] private float maxStamina = 100f;
    [Tooltip("Stamina que se gasta por segundo al correr")]
    [SerializeField] private float staminaDrain = 20f;
    [Tooltip("Stamina que se recupera por segundo")]
    [SerializeField] private float staminaRegen = 15f;
    [Tooltip("Segundos sin correr antes de empezar a recuperar")]
    [SerializeField] private float staminaRegenDelay = 1f;
    [Tooltip("Si se agota, porcentaje que debe recuperar para volver a correr")]
    [SerializeField, Range(0f, 1f)] private float recoverThreshold = 0.25f;

    [SerializeField] private Animator animator;

    [Header("Cámara")]
    [SerializeField] private float mouseSensitivity = 0.1f;
    [SerializeField] private float gamepadSensitivity = 120f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;
    [SerializeField] private bool lockCursor = true;

    [SerializeField] private float health = 3f;

    private Coroutine lookCoroutine;
    public bool IsForcedLooking { get; private set; }

    public bool MovementLocked { get; set; }
    private float maxHealth;
    private CharacterController controller;
    private GameManager gameManager;
    private PlayerInput playerInput;


    private Vector3 horizontalVelocity;
    private float verticalVelocity;
    private float pitch;
    private float stamina;
    private float regenTimer;
    private bool exhausted;

    // METODO DE PRUEBA PARA RESPAWN
    public void ResetMovementState()
    {
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        pitch = 0f;

        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.identity;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        gameManager = FindFirstObjectByType<GameManager>();
        maxHealth = health;
        stamina = maxStamina;

        if (cameraPivot == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraPivot = cam.transform;
        }

        playerInput = GetComponent<PlayerInput>();
    }

    private void Start()
    {
        gameManager.SetStamina(stamina, maxStamina);
    }

    private void OnEnable()
    {
        if (lockCursor) SetCursorLocked(true);
    }

    private void OnDisable()
    {

        SetCursorLocked(false);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
            return;

        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame) //daño provisional para probar el efecto
        {
            health -= maxHealth * 0.48f;
            gameManager.SetHealth(health, maxHealth);
        }


        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) // Escape libera el cursor, click izquierdo lo vuelve a bloquear
            SetCursorLocked(false);
        if (lockCursor && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            SetCursorLocked(true);

        if (IsForcedLooking)
        {
            UpdateStamina(false);
            return;
        }
        HandleLook();

        if (MovementLocked)
        {
            horizontalVelocity = Vector3.zero;
            gameManager.Walk(false, 1f);
            animator.SetBool("Walking", false);
            UpdateStamina(false);
            return;
        }

        HandleMovement();
    }

    public void LookAtTarget(Transform target, float duration, float turnSpeed = 4f)
    {
        if (lookCoroutine != null) StopCoroutine(lookCoroutine);
        lookCoroutine = StartCoroutine(LookAtRoutine(target, duration, turnSpeed));
    }

    private IEnumerator LookAtRoutine(Transform target, float duration, float turnSpeed)
    {
        IsForcedLooking = true;
        float elapsed = 0f;

        while (elapsed < duration && target != null)
        {
            Vector3 dir = target.position - cameraPivot.position;
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);

            // Yaw: gira el cuerpo hacia el objeto
            if (flat.sqrMagnitude > 0.001f)
            {
                Quaternion targetYaw = Quaternion.LookRotation(flat);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetYaw, turnSpeed * Time.deltaTime);
            }

            // Pitch: inclina solo la cámara (el signo negativo porque pitch positivo mira hacia abajo)
            float targetPitch = -Mathf.Atan2(dir.y, flat.magnitude) * Mathf.Rad2Deg;
            targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
            pitch = Mathf.Lerp(pitch, targetPitch, turnSpeed * Time.deltaTime);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            elapsed += Time.deltaTime;
            yield return null;
        }

        IsForcedLooking = false;
        lookCoroutine = null;
    }

    private void HandleLook()
    {
        if (DialogueController.IsOpen)
        {
            horizontalVelocity = Vector3.zero;
            gameManager.Walk(false, 1f);
            animator.SetBool("Walking", false);
            return;
        }

        if (Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 look = playerInput.actions["Look"].ReadValue<Vector2>();

        bool usingMouse = playerInput.actions["Look"].activeControl != null &&
                          playerInput.actions["Look"].activeControl.device is Mouse;

        Vector2 delta = usingMouse
            ? look * mouseSensitivity
            : look * gamepadSensitivity * Time.deltaTime;

        // Yaw: gira todo el cuerpo
        transform.Rotate(Vector3.up * delta.x);

        // Pitch: solo la cámara, limitado
        pitch = Mathf.Clamp(pitch - delta.y, minPitch, maxPitch);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        Vector2 input = playerInput.actions["Move"].ReadValue<Vector2>();
        bool isSprinting = !exhausted && input != Vector2.zero && playerInput.actions["Sprint"].IsPressed();
        float targetSpeed = isSprinting ? sprintSpeed : walkSpeed;

        UpdateStamina(isSprinting);

        Vector3 targetVelocity = (transform.right * input.x + transform.forward * input.y) * targetSpeed;

        // Aceleración suave
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * Time.deltaTime * targetSpeed);

        bool isMoving = input != Vector2.zero && controller.isGrounded; //logica para activar el sonido de pasos solo cuando el jugador se mueve y está en el suelo
        float speedSteps = isSprinting ? 2f : 1f;
        gameManager.Walk(isMoving, speedSteps);
        animator.SetBool("Walking", isMoving);

        // Gravedad y salto
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // pega al suelo

        if (controller.isGrounded && playerInput.actions["Jump"].WasPressedThisFrame())
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        verticalVelocity += gravity * Time.deltaTime;

        Vector3 velocity = horizontalVelocity + Vector3.up * verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }

    private void UpdateStamina(bool isSprinting)
    {
        if (isSprinting)
        {
            stamina = Mathf.Max(stamina - staminaDrain * Time.deltaTime, 0f);
            regenTimer = staminaRegenDelay;

            if (stamina <= 0f) exhausted = true;
        }
        else if (regenTimer > 0f)
        {
            regenTimer -= Time.deltaTime;
        }
        else
        {
            stamina = Mathf.Min(stamina + staminaRegen * Time.deltaTime, maxStamina);

            if (stamina >= maxStamina * recoverThreshold) exhausted = false;
        }

        gameManager.SetStamina(stamina, maxStamina);
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void MakeDamage()
    {
        health -= maxHealth * 0.48f;
        gameManager.SetHealth(health, maxHealth);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy"))
        {
            MakeDamage();
        }
    }

}