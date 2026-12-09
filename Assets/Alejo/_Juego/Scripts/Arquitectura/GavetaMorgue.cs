using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Una gaveta de la cámara de morgue: su puerta se abre y la bandeja sale (o entra y se cierra).
/// Va en la raíz de cada gaveta, junto a su Animator (controlador Gaveta_Morgue).
///
/// Para usarla:
///   · Con el sistema de interacción del jugador: el Interactable de la gaveta llama a Alternar() (tecla E).
///   · Desde otro script o un UnityEvent: Abrir(), Cerrar() o Alternar().
///
/// Sonidos: arrastra un AudioClip a cada momento. Los momentos los marca la animación (Animation Events),
/// así el sonido cae justo cuando la puerta se mueve o la bandeja corre. También hay un UnityEvent por momento
/// para enganchar cualquier otra cosa (luces, partículas, un susto...).
/// </summary>
[RequireComponent(typeof(Animator))]
[DisallowMultipleComponent]
public class GavetaMorgue : MonoBehaviour
{
    static readonly int ABIERTA = Animator.StringToHash("Abierta");

    [Tooltip("La gaveta empieza abierta (puerta abierta y bandeja afuera).")]
    public bool empiezaAbierta = false;

    [Header("Sonidos (opcional)")]
    public AudioSource fuente;
    public AudioClip sonidoPuertaAbre;
    public AudioClip sonidoBandejaSale;
    public AudioClip sonidoBandejaEntra;
    public AudioClip sonidoPuertaCierra;
    [Range(0f, 1f)] public float volumen = 0.9f;
    [Tooltip("Variación aleatoria del tono para que no suenen todas igual.")]
    [Range(0f, 0.3f)] public float variacionTono = 0.08f;

    [Header("Eventos (opcional)")]
    public UnityEvent alAbrirPuerta;
    public UnityEvent alSacarBandeja;
    public UnityEvent alQuedarAbierta;
    public UnityEvent alMeterBandeja;
    public UnityEvent alCerrarPuerta;
    public UnityEvent alQuedarCerrada;

    Animator anim;

    public bool EstaAbierta => anim != null && anim.GetBool(ABIERTA);

    void Awake()
    {
        anim = GetComponent<Animator>();
        if (!fuente) fuente = GetComponent<AudioSource>();
        // Cada gaveta arranca como dice su casilla 'empiezaAbierta', sin importar el valor guardado en el controlador
        // (que es compartido por las 6: si alguien lo deja marcado, se abririan todas al dar Play).
        anim.SetBool(ABIERTA, empiezaAbierta);
        anim.Play(empiezaAbierta ? "Abierta" : "Cerrada", 0, 0f);
    }

    [ContextMenu("Prueba: abrir esta gaveta")] public void Abrir() { if (Listo()) anim.SetBool(ABIERTA, true); }
    [ContextMenu("Prueba: cerrar esta gaveta")] public void Cerrar() { if (Listo()) anim.SetBool(ABIERTA, false); }
    [ContextMenu("Prueba: abrir o cerrar")] public void Alternar() { if (Listo()) anim.SetBool(ABIERTA, !anim.GetBool(ABIERTA)); }

    bool Listo()
    {
        if (!anim) anim = GetComponent<Animator>();
        if (!Application.isPlaying) { Debug.Log("[GavetaMorgue] Dale Play primero para probar la gaveta."); return false; }
        return anim;
    }

    // ---------------------------------------------------------------- Animation Events (los llaman los clips)
    public void Evento_PuertaAbre() { Sonar(sonidoPuertaAbre); alAbrirPuerta.Invoke(); }
    public void Evento_BandejaSale() { Sonar(sonidoBandejaSale); alSacarBandeja.Invoke(); }
    public void Evento_Abierta() { alQuedarAbierta.Invoke(); }
    public void Evento_BandejaEntra() { Sonar(sonidoBandejaEntra); alMeterBandeja.Invoke(); }
    public void Evento_PuertaCierra() { Sonar(sonidoPuertaCierra); alCerrarPuerta.Invoke(); }
    public void Evento_Cerrada() { alQuedarCerrada.Invoke(); }

    void Sonar(AudioClip clip)
    {
        if (!clip || !fuente) return;
        fuente.pitch = 1f + Random.Range(-variacionTono, variacionTono);
        fuente.PlayOneShot(clip, volumen);
    }
}
