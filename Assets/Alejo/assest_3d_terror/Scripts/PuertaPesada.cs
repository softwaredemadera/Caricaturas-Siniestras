using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Puerta de hierro pesada (horno-caldero). Va en el trigger "zona_apertura".
/// Reemplaza al Animator: mueve la bisagra con inercia simple.
///  · Al abrir: se destraba (pausa corta), arranca despacio, toma impulso y frena
///    pasándose un poco del tope antes de asentarse.
///  · Al cerrar: cae con su propio peso, golpea el marco y rebota un poco.
/// No necesita Rigidbody ni Animator. Si la bisagra tiene un Animator, lo apaga.
/// </summary>
[DisallowMultipleComponent]
public class PuertaPesada : MonoBehaviour
{
    [Header("Control")]
    [Tooltip("Si está activo, la puerta solo responde a llamadas manuales.")]
    public bool modoManual = true;
    [Header("Referencias")]
    [Tooltip("Objeto que gira (la Visagra). La puerta va como hija.")]
    public Transform visagra;
    public string tagJugador = "Player";

    [Header("Apertura")]
    [Tooltip("Ángulo abierto en Y (negativo abre hacia afuera, igual que Visagra_2).")]
    public float anguloAbierto = -90f;
    [Tooltip("Pausa al empezar a abrir, como si se destrabara el pestillo.")]
    public float retrasoDestrabe = 0.25f;
    [Tooltip("Qué tanto 'empuja' hacia el ángulo abierto.")]
    public float rigidez = 10f;
    [Tooltip("Freno. Menos = se pasa y oscila más; más = llega suave.")]
    public float amortiguacion = 4.5f;
    [Tooltip("Aceleración máxima (°/s²). Más bajo = se siente más pesada.")]
    public float aceleracionMax = 160f;
    [Tooltip("Velocidad máxima al abrir (°/s).")]
    public float velocidadMax = 60f;

    [Header("Cierre")]
    [Tooltip("Segundos que espera abierta después de que el jugador se aleja.")]
    public float retrasoAlCerrar = 1.2f;
    [Tooltip("'Gravedad' con la que cae al cerrar (°/s²).")]
    public float aceleracionCierre = 120f;
    [Tooltip("Velocidad máxima al cerrar (°/s).")]
    public float velocidadMaxCierre = 75f;
    [Range(0f, 0.6f), Tooltip("Cuánto rebota contra el marco (0 = nada).")]
    public float rebote = 0.25f;

    [Header("Sonido (opcional)")]
    public AudioSource fuenteAudio;
    public AudioClip sonidoAbrir;   // chirrido
    public AudioClip sonidoGolpe;   // golpe metálico al cerrar
    [Tooltip("Velocidad de impacto (°/s) que da volumen máximo al golpe.")]
    public float impactoFuerte = 70f;

    // estado: trabajamos en 'apertura' positiva (0 = cerrada, |anguloAbierto| = abierta)
    float apertura, velocidad, tiempoCerrar = -1f, tiempoDestrabe;
    bool quiereAbrir, dormida = true;
    Quaternion rotBase;
    readonly HashSet<Collider> dentro = new HashSet<Collider>();

    float Max => Mathf.Abs(anguloAbierto);
    float Signo => anguloAbierto < 0f ? -1f : 1f;

    void Reset()
    {
        var t = transform.parent ? transform.parent.Find("Visagra") : null;
        if (t) visagra = t;
        var c = GetComponent<Collider>(); if (c) c.isTrigger = true;
    }

    void Awake()
    {
        if (!visagra && transform.parent) visagra = transform.parent.Find("Visagra");
        if (!visagra) { Debug.LogWarning("[PuertaPesada] Falta asignar la Visagra en " + name); enabled = false; return; }

        // El Animator y el PuertaTrigger viejos pelearían con este script.
        var anim = visagra.GetComponent<Animator>(); if (anim) anim.enabled = false;
        var viejo = GetComponent<PuertaTrigger>(); if (viejo) viejo.enabled = false;

        rotBase = visagra.localRotation;
        if (!fuenteAudio && (sonidoAbrir || sonidoGolpe))
        {
            fuenteAudio = visagra.gameObject.AddComponent<AudioSource>();
            fuenteAudio.spatialBlend = 1f; fuenteAudio.playOnAwake = false;
        }
    }

    bool EsJugador(Collider c) =>
        c.CompareTag(tagJugador) || (c.attachedRigidbody && c.attachedRigidbody.CompareTag(tagJugador)) || c.transform.root.CompareTag(tagJugador);

    void OnTriggerEnter(Collider c)
    {
        if (modoManual) return;

        if (EsJugador(c))
        {
            dentro.Add(c);
            Abrir();
        }
    }

    void OnTriggerExit(Collider c)
    {
        if (modoManual) return;

        if (!dentro.Remove(c)) return;

        if (dentro.Count == 0)
            tiempoCerrar = Time.time + retrasoAlCerrar;
    }

    public void Alternar()
    {
        if (quiereAbrir)
            Cerrar();
        else
            Abrir();
    }

    public void Abrir()
    {
        tiempoCerrar = -1f;
        if (quiereAbrir) return;
        quiereAbrir = true; dormida = false;
        // si está cerrada se destraba primero; si venía cerrándose, la "atrapa" al momento
        tiempoDestrabe = apertura < 1f ? Time.time + retrasoDestrabe : Time.time;
        if (sonidoAbrir && fuenteAudio) fuenteAudio.PlayOneShot(sonidoAbrir);
    }

    public void Cerrar() { quiereAbrir = false; dormida = false; }

    void Update()
    {
        dentro.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        if (!modoManual)
        {
            if (quiereAbrir && dentro.Count == 0 && tiempoCerrar < 0f)
                tiempoCerrar = Time.time + retrasoAlCerrar;

            if (tiempoCerrar > 0f && Time.time >= tiempoCerrar)
            {
                tiempoCerrar = -1f;
                Cerrar();
            }
        }
        if (dormida) return;

        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        float acc;
        if (quiereAbrir)
        {
            if (Time.time < tiempoDestrabe) { acc = 0f; velocidad = 0f; }
            else acc = Mathf.Clamp(rigidez * (Max - apertura) - amortiguacion * velocidad, -aceleracionMax, aceleracionMax);
            velocidad = Mathf.Clamp(velocidad + acc * dt, -velocidadMaxCierre, velocidadMax);
        }
        else
        {
            acc = -aceleracionCierre - amortiguacion * 0.3f * velocidad;
            velocidad = Mathf.Clamp(velocidad + acc * dt, -velocidadMaxCierre, velocidadMax);
        }
        apertura += velocidad * dt;

        // Choque contra el marco
        if (apertura <= 0f)
        {
            float impacto = -velocidad;
            apertura = 0f;
            if (impacto > 10f)
            {
                velocidad = impacto * rebote;
                if (sonidoGolpe && fuenteAudio) fuenteAudio.PlayOneShot(sonidoGolpe, Mathf.Clamp01(impacto / impactoFuerte));
            }
            else { velocidad = 0f; if (!quiereAbrir) dormida = true; }
        }
        // Tope de apertura (un poco blando)
        if (apertura > Max + 4f) { apertura = Max + 4f; velocidad = -velocidad * 0.2f; }
        // Quieta y abierta: se duerme
        if (quiereAbrir && Mathf.Abs(Max - apertura) < 0.05f && Mathf.Abs(velocidad) < 0.2f) { apertura = Max; velocidad = 0f; dormida = true; }

        visagra.localRotation = rotBase * Quaternion.Euler(0f, Signo * apertura, 0f);
    }

    void OnDisable() { dentro.Clear(); }
}
