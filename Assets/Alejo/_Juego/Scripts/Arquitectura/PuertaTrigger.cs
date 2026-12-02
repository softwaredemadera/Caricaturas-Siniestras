using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Abre la puerta cuando el jugador entra en la zona y la cierra al salir.
/// Versión robusta: no usa triggers del Animator (que quedaban pendientes y desincronizaban
/// la puerta). Reproduce la animación desde el punto exacto donde va, así abre y cierra suave
/// aunque el jugador entre y salga rápido.
/// </summary>
public class PuertaTrigger : MonoBehaviour
{
    public Animator animatorPuerta;
    public float retrasoAlCerrar = 1.0f;
    public string tagJugador = "Player";

    [Header("Estados del Animator (Visagra)")]
    public string estadoAbrir = "animación_puerta";
    public string estadoCerrar = "CerrarPuerta";

    readonly HashSet<Collider> dentro = new HashSet<Collider>();
    bool abierta;
    int hashAbrir, hashCerrar;
    bool usarEstados;

    void Awake()
    {
        if (animatorPuerta == null && transform.parent != null)
            animatorPuerta = transform.parent.GetComponentInChildren<Animator>();
        var c = GetComponent<Collider>();
        if (c) c.isTrigger = true;

        hashAbrir = Animator.StringToHash(estadoAbrir);
        hashCerrar = Animator.StringToHash(estadoCerrar);
        usarEstados = animatorPuerta != null &&
                      animatorPuerta.HasState(0, hashAbrir) && animatorPuerta.HasState(0, hashCerrar);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(tagJugador)) return;
        dentro.Add(other);
        CancelInvoke(nameof(CerrarPuerta));
        if (!abierta) AbrirPuerta();
    }

    void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag(tagJugador)) return;
        dentro.Remove(other);
        if (dentro.Count == 0 && abierta) Invoke(nameof(CerrarPuerta), retrasoAlCerrar);
    }

    void Update()
    {
        // Si el jugador desactiva su collider dentro de la zona (ej. al subir al elevador)
        // no llega OnTriggerExit: limpiamos y cerramos.
        if (dentro.Count == 0) return;
        dentro.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        if (dentro.Count == 0 && abierta && !IsInvoking(nameof(CerrarPuerta)))
            Invoke(nameof(CerrarPuerta), retrasoAlCerrar);
    }

    public void AbrirPuerta()
    {
        abierta = true;
        if (animatorPuerta == null) return;
        if (!usarEstados) { animatorPuerta.ResetTrigger("Cerrar"); animatorPuerta.SetTrigger("Abrir"); return; }

        // Progreso actual (0 = cerrada, 1 = abierta) para continuar desde ahí.
        float p = Progreso();
        animatorPuerta.Play(hashAbrir, 0, p);
    }

    public void CerrarPuerta()
    {
        if (dentro.Count > 0) return;
        abierta = false;
        if (animatorPuerta == null) return;
        if (!usarEstados) { animatorPuerta.ResetTrigger("Abrir"); animatorPuerta.SetTrigger("Cerrar"); return; }

        // El estado de cierre corre la misma animación en reversa (speed -1):
        // arrancarlo en el progreso actual hace que cierre suave en vez de cerrarse de golpe.
        float p = Progreso();
        animatorPuerta.Play(hashCerrar, 0, p);
    }

    float Progreso()
    {
        var st = animatorPuerta.GetCurrentAnimatorStateInfo(0);
        if (st.shortNameHash == hashAbrir) return Mathf.Clamp01(st.normalizedTime);
        if (st.shortNameHash == hashCerrar) return Mathf.Clamp01(st.normalizedTime);
        return 0f; // estado "Cerrada" (reposo)
    }
}
