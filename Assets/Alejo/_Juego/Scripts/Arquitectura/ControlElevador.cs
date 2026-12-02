using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Controla la cabina del elevador: la lleva a cada piso, cierra/abre las puertas
/// y bloquea al jugador (movimiento, colisiones e interacciones) mientras viaja.
///
/// Uso en juego:
///   - En el rellano (frente al elevador): tecla E para llamarlo.
///   - Dentro de la cabina: teclas 1, 2, 3, 4 para elegir piso.
/// Para programadores: llamen a IrAPiso(indice) desde su UI y desactiven "usarTeclado".
/// Consulten ControlElevador.EnViaje o el evento ViajeCambio para bloquear sus propias interacciones.
/// </summary>
[DisallowMultipleComponent]
public class ControlElevador : MonoBehaviour
{
    // ---------- Estado global para otros scripts ----------
    /// <summary>true mientras algún elevador lleva al jugador.</summary>
    public static bool EnViaje { get; private set; }
    /// <summary>Se dispara con true al salir y con false al llegar.</summary>
    public static event Action<bool> ViajeCambio;

    [Header("Pisos (altura Y del suelo de cada piso, de abajo hacia arriba)")]
    public List<float> alturaPisos = new List<float> { -25.25f, -16.75f, -8.75f, 0.25f };
    [Tooltip("Piso donde empieza la cabina (0 = piso 1).")]
    public int pisoInicial = 0;

    [Header("Movimiento")]
    [Tooltip("Metros por segundo.")]
    public float velocidad = 2.2f;
    [Tooltip("Tiempo que tarda la animación de puertas en abrir/cerrar.")]
    public float tiempoPuertas = 1.1f;
    [Tooltip("Espera tras llegar antes de abrir.")]
    public float pausaLlegada = 0.35f;

    [Header("Referencias")]
    public Animator animatorPuertas;
    [Tooltip("Script de sensor que abre las puertas por cercanía (se pausa durante el viaje).")]
    public ControlAscensor sensorPuertas;
    [Tooltip("Una barrera invisible por piso (mismo orden que alturaPisos). Evitan caer al hueco.")]
    public List<Collider> barreras = new List<Collider>();

    [Header("Interior de la cabina (espacio local)")]
    public Bounds interiorLocal = new Bounds(new Vector3(0.156f, 0f, 0f), new Vector3(2.0f, 2.05f, 2.6f));

    [Header("Jugador")]
    public string tagJugador = "Player";
    [Tooltip("Scripts del jugador que se apagan durante el viaje. Si se deja vacío se detectan solos.")]
    public List<Behaviour> scriptsABloquear = new List<Behaviour>();
    [Tooltip("Palabras para detectar scripts de movimiento/entrada/interacción del jugador.")]
    public string[] palabrasClaveScripts = { "Controller", "Movement", "Movimiento", "Input", "Interac", "Mover" };

    [Header("Controles")]
    public bool usarTeclado = true;
    public bool mostrarAyuda = true;

    [Header("Sonido (opcional)")]
    public AudioSource audioMotor;
    public AudioClip sonidoLlegada;

    // ---------- Estado interno ----------
    public int PisoActual { get; private set; }
    public bool EnMovimiento { get; private set; }
    float desplazamientoPivote;       // distancia del pivote de la cabina al suelo del piso
    int rellanoJugador = -1;          // piso del rellano donde está el jugador (-1 = ninguno)
    Animator animJugador;

    struct Pasajero
    {
        public Transform t; public Transform padre;
        public List<Collider> colliders; public List<bool> collidersOn;
        public List<Behaviour> scripts; public List<bool> scriptsOn;
        public Rigidbody rb; public bool rbKin;
        public NavMeshAgent agente;
    }
    readonly List<Pasajero> pasajeros = new List<Pasajero>();

    void Awake()
    {
        pisoInicial = Mathf.Clamp(pisoInicial, 0, Mathf.Max(0, alturaPisos.Count - 1));
        // El piso más cercano a la posición actual define el desplazamiento del pivote.
        PisoActual = PisoMasCercano(transform.position.y);
        desplazamientoPivote = transform.position.y - alturaPisos[PisoActual];
        if (animatorPuertas == null) animatorPuertas = GetComponent<Animator>();
        if (sensorPuertas == null) sensorPuertas = GetComponentInChildren<ControlAscensor>();
        ActualizarBarreras();
    }

    int PisoMasCercano(float yPivote)
    {
        int mejor = pisoInicial; float d = float.MaxValue;
        for (int i = 0; i < alturaPisos.Count; i++)
        {
            float dd = Mathf.Abs(yPivote - (alturaPisos[i] + 1.5f));
            if (dd < d) { d = dd; mejor = i; }
        }
        return mejor;
    }

    // ================= API pública =================

    /// <summary>Lleva la cabina al piso indicado (0 = piso 1).</summary>
    public void IrAPiso(int piso)
    {
        if (EnMovimiento || piso < 0 || piso >= alturaPisos.Count) return;
        if (piso == PisoActual) { AbrirPuertas(); return; }
        StartCoroutine(Viajar(piso));
    }

    public void AbrirPuertas() { if (animatorPuertas) animatorPuertas.SetBool("EstaAbierto", true); }
    public void CerrarPuertas() { if (animatorPuertas) animatorPuertas.SetBool("EstaAbierto", false); }

    /// <summary>Llamado por LlamadorElevador cuando el jugador entra/sale de un rellano.</summary>
    public void JugadorEnRellano(int piso, bool dentro)
    {
        if (dentro) rellanoJugador = piso;
        else if (rellanoJugador == piso) rellanoJugador = -1;
    }

    public bool JugadorDentro()
    {
        var j = BuscarJugador();
        return j != null && DentroDeCabina(j.position);
    }

    // ================= Entrada =================

    void Update()
    {
        if (!usarTeclado || EnMovimiento) return;

        if (JugadorDentro())
        {
            for (int i = 0; i < alturaPisos.Count && i < 9; i++)
                if (TeclaNumero(i + 1)) { IrAPiso(i); return; }
        }
        else if (rellanoJugador >= 0 && TeclaLlamar())
        {
            IrAPiso(rellanoJugador);
        }
    }

    bool TeclaNumero(int n)
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return false;
        Key[] fila = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
        Key[] num = { Key.Numpad1, Key.Numpad2, Key.Numpad3, Key.Numpad4, Key.Numpad5, Key.Numpad6, Key.Numpad7, Key.Numpad8, Key.Numpad9 };
        return k[fila[n - 1]].wasPressedThisFrame || k[num[n - 1]].wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Alpha0 + n) || Input.GetKeyDown(KeyCode.Keypad0 + n);
#endif
    }

    bool TeclaLlamar()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && k.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }

    // ================= Viaje =================

    IEnumerator Viajar(int destino)
    {
        EnMovimiento = true;

        // 1) Cerrar puertas (el sensor de cercanía se pausa para que no las reabra).
        if (sensorPuertas) { sensorPuertas.CancelInvoke(); sensorPuertas.enabled = false; }
        CerrarPuertas();
        yield return new WaitForSeconds(tiempoPuertas);

        // 2) Subir a bordo a quien esté dentro y bloquearlo.
        SubirPasajeros();
        bool llevaJugador = pasajeros.Exists(p => p.agente == null);
        if (llevaJugador) { EnViaje = true; ViajeCambio?.Invoke(true); }

        // 3) Mientras viaja, todas las barreras quedan activas (nadie cae al hueco).
        PisoActual = -1;
        ActualizarBarreras();

        if (audioMotor) audioMotor.Play();
        Vector3 desde = transform.position;
        Vector3 hasta = new Vector3(desde.x, alturaPisos[destino] + desplazamientoPivote, desde.z);
        float duracion = Mathf.Max(0.5f, Mathf.Abs(hasta.y - desde.y) / Mathf.Max(0.1f, velocidad));
        for (float t = 0f; t < 1f; t += Time.deltaTime / duracion)
        {
            transform.position = Vector3.Lerp(desde, hasta, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.position = hasta;
        Physics.SyncTransforms();
        if (audioMotor) audioMotor.Stop();
        if (sonidoLlegada) AudioSource.PlayClipAtPoint(sonidoLlegada, transform.position);

        // 4) Llegada: liberar pasajeros, quitar barrera de este piso y abrir.
        PisoActual = destino;
        ActualizarBarreras();
        yield return new WaitForSeconds(pausaLlegada);
        BajarPasajeros();
        if (llevaJugador) { EnViaje = false; ViajeCambio?.Invoke(false); }

        AbrirPuertas();
        if (sensorPuertas) sensorPuertas.enabled = true;
        EnMovimiento = false;
    }

    void ActualizarBarreras()
    {
        for (int i = 0; i < barreras.Count; i++)
            if (barreras[i]) barreras[i].enabled = (i != PisoActual);
    }

    // ================= Pasajeros =================

    Transform BuscarJugador()
    {
        GameObject go = null;
        try { go = GameObject.FindWithTag(tagJugador); } catch { return null; }
        if (go == null) return null;
        // Usar el objeto que realmente se mueve (CharacterController o Rigidbody).
        var cc = go.GetComponentInParent<CharacterController>();
        if (cc) return cc.transform;
        var rb = go.GetComponentInParent<Rigidbody>();
        return rb ? rb.transform : go.transform;
    }

    bool DentroDeCabina(Vector3 posMundo)
    {
        Vector3 l = transform.InverseTransformPoint(posMundo + Vector3.up * 0.3f);
        return interiorLocal.Contains(l);
    }

    void SubirPasajeros()
    {
        pasajeros.Clear();
        var jugador = BuscarJugador();
        if (jugador && DentroDeCabina(jugador.position))
        {
            var p = new Pasajero { t = jugador, padre = jugador.parent,
                colliders = new List<Collider>(), collidersOn = new List<bool>(),
                scripts = new List<Behaviour>(), scriptsOn = new List<bool>() };

            // Colisiones apagadas: no choca con losas ni activa triggers/interacciones por el camino.
            foreach (var c in jugador.GetComponentsInChildren<Collider>(true))
            { p.colliders.Add(c); p.collidersOn.Add(c.enabled); c.enabled = false; }

            // Scripts de movimiento / entrada / interacción apagados.
            foreach (var b in ScriptsDelJugador(jugador))
            { p.scripts.Add(b); p.scriptsOn.Add(b.enabled); b.enabled = false; }

            p.rb = jugador.GetComponent<Rigidbody>();
            if (p.rb) { p.rbKin = p.rb.isKinematic; p.rb.isKinematic = true; }

            animJugador = jugador.GetComponentInChildren<Animator>();
            PonerAnimacionQuieta();

            jugador.SetParent(transform, true);
            pasajeros.Add(p);
        }

        // Enemigos/NPC con NavMeshAgent dentro de la cabina también viajan.
        foreach (var a in FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None))
        {
            if (!a.isActiveAndEnabled || !DentroDeCabina(a.transform.position)) continue;
            var p = new Pasajero { t = a.transform, padre = a.transform.parent, agente = a };
            a.enabled = false;
            a.transform.SetParent(transform, true);
            pasajeros.Add(p);
        }
    }

    IEnumerable<Behaviour> ScriptsDelJugador(Transform jugador)
    {
        if (scriptsABloquear != null && scriptsABloquear.Count > 0)
        {
            foreach (var b in scriptsABloquear) if (b) yield return b;
            yield break;
        }
        foreach (var mb in jugador.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null || mb == this) continue;
            string n = mb.GetType().Name;
            foreach (var palabra in palabrasClaveScripts)
                if (n.IndexOf(palabra, StringComparison.OrdinalIgnoreCase) >= 0) { yield return mb; break; }
        }
    }

    void PonerAnimacionQuieta()
    {
        if (animJugador == null || animJugador.runtimeAnimatorController == null) return;
        foreach (var prm in animJugador.parameters)
            if (prm.type == AnimatorControllerParameterType.Float &&
                (prm.name == "Speed" || prm.name == "Velocidad"))
                animJugador.SetFloat(prm.name, 0f);
    }

    void BajarPasajeros()
    {
        foreach (var p in pasajeros)
        {
            if (p.t == null) continue;
            p.t.SetParent(p.padre, true);
            if (p.agente)
            {
                p.agente.enabled = true;
                p.agente.Warp(p.t.position);
                continue;
            }
            if (p.rb) p.rb.isKinematic = p.rbKin;
            for (int i = 0; i < p.colliders.Count; i++) if (p.colliders[i]) p.colliders[i].enabled = p.collidersOn[i];
            for (int i = 0; i < p.scripts.Count; i++) if (p.scripts[i]) p.scripts[i].enabled = p.scriptsOn[i];
        }
        pasajeros.Clear();
        Physics.SyncTransforms();
    }

    void OnDisable()
    {
        // Seguridad: nunca dejar al jugador bloqueado si se desactiva el elevador a mitad de viaje.
        if (pasajeros.Count > 0) BajarPasajeros();
        if (EnViaje) { EnViaje = false; ViajeCambio?.Invoke(false); }
        EnMovimiento = false;
    }

    // ================= Ayuda en pantalla =================

    GUIStyle estilo;
    void OnGUI()
    {
        if (!mostrarAyuda) return;
        string texto = null;
        if (EnMovimiento && EnViaje) texto = "Elevador en movimiento...";
        else if (!EnMovimiento && usarTeclado && JugadorDentro())
            texto = "Piso " + (PisoActual + 1) + "   ·   Elige piso: 1 - " + alturaPisos.Count;
        else if (!EnMovimiento && usarTeclado && rellanoJugador >= 0)
            texto = rellanoJugador == PisoActual ? "E: abrir elevador" : "E: llamar elevador";
        if (texto == null) return;

        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.box) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
            estilo.normal.textColor = new Color(0.94f, 0.77f, 0.54f); // #F0C48A de la paleta
        }
        var r = new Rect(Screen.width / 2f - 230, Screen.height - 90, 460, 44);
        GUI.Box(r, texto, estilo);
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.94f, 0.77f, 0.54f, 0.35f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(interiorLocal.center, interiorLocal.size);
        Gizmos.matrix = Matrix4x4.identity;
        Gizmos.color = new Color(0.75f, 0.6f, 0.44f, 1f);
        foreach (var y in alturaPisos)
            Gizmos.DrawLine(new Vector3(transform.position.x - 1.5f, y, transform.position.z),
                            new Vector3(transform.position.x + 1.5f, y, transform.position.z));
    }
#endif
}
