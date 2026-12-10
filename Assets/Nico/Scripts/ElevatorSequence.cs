using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Secuencias del ascensor (comparten cabina, puertas, luces y manejo del jugador):
///  - StartSequence():      intenta subir, se atasca con luces parpadeando y se desploma.
///  - StartFinalSequence(): sube y baja cada vez más rápido, "regresa al mundo" y abre las puertas.
/// Se llaman desde el onInteract de un Interactable.
/// </summary>
public class ElevatorSequence : MonoBehaviour
{
    [Header("Referencias")]
    [Tooltip("La cabina que se mueve. Lo que sea hijo suyo (paredes, luces, puertas) se mueve con ella.")]
    [SerializeField] private Transform cabin;
    [Tooltip("Animator de las puertas (el mismo de ControlAscensor, con el bool EstaAbierto)")]
    [SerializeField] private Animator doorAnimator;
    [Tooltip("Objeto 'sensor' de ControlAscensor. Se apaga durante la secuencia para que no abra las puertas.")]
    [SerializeField] private GameObject doorSensor;
    [Tooltip("Luces de la cabina que parpadean")]
    [SerializeField] private Light[] lights;

    [Header("Tiempos")]
    [SerializeField] private float startDelay = 0.5f;
    [SerializeField] private float doorsCloseTime = 1.2f;
    [SerializeField] private float riseHeight = 3f;
    [SerializeField] private float riseDuration = 3f;
    [Tooltip("Tiempo parado arriba temblando y con luces parpadeando antes de caer")]
    [SerializeField] private float stallDuration = 3.5f;
    [Tooltip("Qué tan rápido cae. Menos = más brusco")]
    [SerializeField] private float dropDuration = 0.8f;
    [SerializeField] private float impactShakeDuration = 0.7f;

    [Header("Caída")]
    [Tooltip("Opcional: objeto vacío colocado donde debe quedar la cabina al caer (solo se usa su altura). Si está vacío se usa 'Fall Distance'.")]
    [SerializeField] private Transform fallTarget;
    [Tooltip("Metros que cae por debajo del punto de partida (si no hay Fall Target)")]
    [SerializeField] private float fallDistance = 6f;

    [Header("Temblor")]
    [SerializeField] private float stallShakeAmount = 0.06f;   // metros
    [SerializeField] private float impactShakeAmount = 0.25f;  // metros
    [SerializeField] private float shakeRoll = 0.5f;           // grados de inclinación máxima
    [SerializeField] private float shakeFrequency = 25f;
    [Tooltip("Cuánto tiembla de lado respecto a lo vertical (0 = solo vertical). Bájalo si la cabina choca con las paredes del hueco.")]
    [Range(0f, 1f)][SerializeField] private float horizontalShake = 0.1f;

    [Header("Luces")]
    [Tooltip("Las luces se apagan durante la caída y se reencienden en el impacto")]
    [SerializeField] private bool lightsOffDuringDrop = true;

    [Header("Final")]
    [SerializeField] private bool openDoorsAtEnd = false;

    [Header("Eventos (conecta sonidos, efectos de cámara, diálogo...)")]
    public UnityEvent onDoorsClosing;
    public UnityEvent onRiseStart;
    public UnityEvent onStallStart;     // empiezan los temblores y el parpadeo
    public UnityEvent onDropStart;
    public UnityEvent onImpact;
    public UnityEvent onFinished;       // ej: disparar el diálogo "¡Esto es una pesadilla!"

    // ------------------------------------------------------------------
    //  SECUENCIA FINAL
    // ------------------------------------------------------------------
    [Header("Secuencia final: sube y baja desesperado")]
    [Tooltip("Opcional: objeto vacío a la altura del piso más alto al que llega (solo se usa su altura). Si está vacío se usa 'Final Height'.")]
    [SerializeField] private Transform finalTopTarget;
    [Tooltip("Metros que sube desde donde esté la cabina (si no hay Final Top Target)")]
    [SerializeField] private float finalHeight = 8f;
    [Tooltip("Cuántas veces sube y baja")]
    [SerializeField] private int finalCycles = 6;
    [Tooltip("Duración de cada trayecto (subida o bajada) al principio...")]
    [SerializeField] private float slowLegDuration = 2f;
    [Tooltip("...y al final. Va acelerando poco a poco entre los dos valores.")]
    [SerializeField] private float fastLegDuration = 0.4f;
    [Tooltip("Tiempo con las puertas abiertas mientras Travis toca los botones, antes de que se cierren")]
    [SerializeField] private float finalButtonsTime = 2f;
    [Tooltip("Tiempo entre 'regresa a su mundo' y que se abran las puertas (ej: lo que dura un fundido)")]
    [SerializeField] private float returnToWorldDelay = 1.2f;
    [SerializeField] private float finalShakeAmount = 0.05f;

    public UnityEvent onFinalStart;      // Travis empieza a tocar los botones (anim. de la mano, sonidos)
    public UnityEvent onFrenzyStart;     // empieza el sube y baja
    public UnityEvent onReturnToWorld;   // cambio de mundo (fundido, luces normales, apagar el Volume de pesadilla)
    public UnityEvent onFinalFinished;   // puertas abiertas y jugador libre: ya puede salir corriendo

    private bool running;
    private bool hasPlayed;
    private bool hasPlayedFinal;
    private bool flickering;
    private float flickerTimer;
    private float shakeSeed;
    private float[] baseIntensity;

    private PlayerController player;
    private CharacterController playerCC;
    private Transform playerTf;
    private Transform originalParent;

    private void Awake()
    {
        shakeSeed = Random.value * 100f;
        baseIntensity = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
            if (lights[i] != null) baseIntensity[i] = lights[i].intensity;
    }

    public void StartSequence()
    {
        if (running || hasPlayed) return;
        StartCoroutine(Sequence());
    }

    public void StartFinalSequence()
    {
        if (running || hasPlayedFinal) return;
        StartCoroutine(FinalSequence());
    }

    private void Update()
    {
        if (!flickering) return;

        flickerTimer -= Time.deltaTime;
        if (flickerTimer > 0f) return;

        flickerTimer = Random.Range(0.03f, 0.18f);
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            bool on = Random.value > 0.4f;
            lights[i].enabled = on;
            lights[i].intensity = baseIntensity[i] * Random.Range(0.3f, 1f);
        }
    }

    // ------------------------------------------------------------------
    //  Jugador: sin movimiento y pegado a la cabina mientras dura la secuencia
    // ------------------------------------------------------------------
    private void GrabPlayer()
    {
        player = FindFirstObjectByType<PlayerController>();
        if (player == null) return;

        playerCC = player.GetComponent<CharacterController>();
        playerTf = player.transform;
        originalParent = playerTf.parent;

        player.MovementLocked = true;
        if (playerCC != null) playerCC.enabled = false; // evita que pelee con el movimiento de la cabina
        playerTf.SetParent(cabin, true);
    }

    private void ReleasePlayer()
    {
        if (player == null) return;

        playerTf.SetParent(originalParent, true);
        if (playerCC != null) playerCC.enabled = true;
        player.MovementLocked = false;
    }

    // ------------------------------------------------------------------
    //  Secuencia 1: intenta subir, se atasca y cae
    // ------------------------------------------------------------------
    private IEnumerator Sequence()
    {
        running = true;
        hasPlayed = true;

        // Posición y rotación de partida (donde esté la cabina ahora mismo)
        Vector3 startPos = cabin.position;
        Quaternion startRot = cabin.rotation;
        Vector3 topPos = startPos + Vector3.up * riseHeight;
        Vector3 bottomPos = fallTarget != null
            ? new Vector3(startPos.x, fallTarget.position.y, startPos.z)
            : startPos + Vector3.down * fallDistance;

        GrabPlayer();
        if (doorSensor != null) doorSensor.SetActive(false);

        //  Cerrar puertas
        yield return new WaitForSeconds(startDelay);
        onDoorsClosing.Invoke();
        if (doorAnimator != null) doorAnimator.SetBool("EstaAbierto", false);
        yield return new WaitForSeconds(doorsCloseTime);

        //  Intenta subir (arranque suave)
        onRiseStart.Invoke();
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / riseDuration;
            float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
            SetCabin(Vector3.Lerp(startPos, topPos, eased), startRot, 0.01f);
            yield return null;
        }

        //  Se atasca: luces parpadeando y temblor que va creciendo
        onStallStart.Invoke();
        flickering = true;
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / stallDuration;
            float shake = Mathf.Lerp(0.2f, 1f, Mathf.Clamp01(t)) * stallShakeAmount;
            SetCabin(topPos, startRot, shake);
            yield return null;
        }

        //  Caída súbita (acelera como en caída libre)
        onDropStart.Invoke();
        if (lightsOffDuringDrop)
        {
            flickering = false;
            SetLights(false);
        }
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / dropDuration;
            float eased = Mathf.Clamp01(t);
            eased *= eased;
            SetCabin(Vector3.Lerp(topPos, bottomPos, eased), startRot, stallShakeAmount * 0.5f);
            yield return null;
        }

        //  Impacto
        flickering = false;
        SetLights(true);
        onImpact.Invoke();

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / impactShakeDuration;
            float decay = 1f - Mathf.Clamp01(t);
            SetCabin(bottomPos, startRot, impactShakeAmount * decay * decay);
            yield return null;
        }

        // Dejar todo en su sitio
        cabin.SetPositionAndRotation(bottomPos, startRot);

        ReleasePlayer();
        if (doorSensor != null) doorSensor.SetActive(true);
        if (openDoorsAtEnd && doorAnimator != null) doorAnimator.SetBool("EstaAbierto", true);

        running = false;
        onFinished.Invoke();
    }

    // ------------------------------------------------------------------
    //  Secuencia 2 (final): sube y baja cada vez más rápido y regresa a su mundo
    // ------------------------------------------------------------------
    private IEnumerator FinalSequence()
    {
        running = true;
        hasPlayedFinal = true;

        Vector3 groundPos = cabin.position;
        Quaternion rot = cabin.rotation;
        Vector3 topPos = finalTopTarget != null
            ? new Vector3(groundPos.x, finalTopTarget.position.y, groundPos.z)
            : groundPos + Vector3.up * finalHeight;

        GrabPlayer();
        if (doorSensor != null) doorSensor.SetActive(false);

        // Travis toca los botones con desespero (con las puertas todavía abiertas)
        yield return new WaitForSeconds(startDelay);
        onFinalStart.Invoke();
        yield return new WaitForSeconds(finalButtonsTime);

        // Se cierran las puertas
        onDoorsClosing.Invoke();
        if (doorAnimator != null) doorAnimator.SetBool("EstaAbierto", false);
        yield return new WaitForSeconds(doorsCloseTime);

        // Sube y baja cada vez más rápido
        onFrenzyStart.Invoke();
        flickering = true;

        int legs = Mathf.Max(2, finalCycles * 2); // siempre par: termina abajo
        for (int i = 0; i < legs; i++)
        {
            float progress = i / (float)(legs - 1);
            float duration = Mathf.Max(0.05f, Mathf.Lerp(slowLegDuration, fastLegDuration, progress));

            bool goingUp = i % 2 == 0;
            Vector3 from = goingUp ? groundPos : topPos;
            Vector3 to = goingUp ? topPos : groundPos;

            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float eased = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
                SetCabin(Vector3.Lerp(from, to, eased), rot, finalShakeAmount);
                yield return null;
            }
        }

        // Regresa a su mundo
        cabin.SetPositionAndRotation(groundPos, rot);
        onReturnToWorld.Invoke();
        yield return new WaitForSeconds(returnToWorldDelay);

        flickering = false;
        SetLights(true);

        ReleasePlayer();
        if (doorSensor != null) doorSensor.SetActive(true);
        if (doorAnimator != null) doorAnimator.SetBool("EstaAbierto", true);

        running = false;
        onFinalFinished.Invoke();
    }

    // Coloca la cabina en 'basePos' y le suma un temblor suave (Perlin) de la intensidad dada
    private void SetCabin(Vector3 basePos, Quaternion baseRot, float shakeAmount)
    {
        float time = Time.time * shakeFrequency;
        float nx = Mathf.PerlinNoise(shakeSeed, time) * 2f - 1f;
        float ny = Mathf.PerlinNoise(shakeSeed + 10f, time) * 2f - 1f;
        float nz = Mathf.PerlinNoise(shakeSeed + 20f, time) * 2f - 1f;

        // Vertical a tope; de lado muy poco para no chocar con las paredes del hueco
        Vector3 offset = new Vector3(nx * horizontalShake, ny, nz * horizontalShake) * shakeAmount;
        float roll = nz * shakeRoll * Mathf.Clamp01(shakeAmount / Mathf.Max(0.0001f, impactShakeAmount) * 2f);

        cabin.SetPositionAndRotation(basePos + offset, baseRot * Quaternion.Euler(0f, 0f, roll));
    }

    private void SetLights(bool on)
    {
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            lights[i].enabled = on;
            lights[i].intensity = baseIntensity[i];
        }
    }
}