using UnityEngine;

public class ZonaCheckpoint : MonoBehaviour
{
    [Header("Identificador del checkpoint")]
    // Número que identifica este checkpoint dentro del sistema de progreso
    [SerializeField] private int checkpointId = 1;

    // Evita que el mismo checkpoint se active varias veces durante la partida
    private bool activada;

    // Detecta cuando otro objeto entra en el área de activación del checkpoint
    private void OnTriggerEnter(Collider other)
    {
        // Comprueba que el checkpoint no esté activado y que el objeto sea el jugador
        if (activada || !other.CompareTag("Player"))
            return;

        // Marca el checkpoint como activado para evitar activaciones repetidas
        activada = true;

        // Guarda el identificador del checkpoint en el sistema de progreso
        ProgresoJuego.GuardarCheckpoint(checkpointId);

        // Muestra en la consola el checkpoint que se acaba de guardar
        Debug.Log("Checkpoint guardado: " + checkpointId);
    }
}


