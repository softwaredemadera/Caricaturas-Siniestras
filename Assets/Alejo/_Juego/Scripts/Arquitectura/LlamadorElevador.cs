using UnityEngine;

/// <summary>
/// Zona frente al elevador en cada piso. Avisa al ControlElevador cuando el jugador
/// está en el rellano, para que pueda llamarlo con la tecla E.
/// </summary>
[RequireComponent(typeof(Collider))]
public class LlamadorElevador : MonoBehaviour
{
    public ControlElevador elevador;
    [Tooltip("0 = piso 1")]
    public int piso;
    public string tagJugador = "Player";

    void Reset() { GetComponent<Collider>().isTrigger = true; }

    void OnTriggerEnter(Collider other)
    {
        if (elevador && other.CompareTag(tagJugador)) elevador.JugadorEnRellano(piso, true);
    }

    void OnTriggerExit(Collider other)
    {
        if (elevador && other.CompareTag(tagJugador)) elevador.JugadorEnRellano(piso, false);
    }

    /// <summary>Para botones/UI de los programadores.</summary>
    public void Llamar() { if (elevador) elevador.IrAPiso(piso); }
}
