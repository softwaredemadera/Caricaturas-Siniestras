using UnityEngine;

public class ZonaCheckpoint : MonoBehaviour
{
    [Header("Identificador del checkpoint")]
    [SerializeField] private int checkpointId = 1;

    private bool activada;

    private void OnTriggerEnter(Collider other)
    {
        if (activada || !other.CompareTag("Player"))
            return;

        activada = true;

        ProgresoJuego.GuardarCheckpoint(checkpointId);

        Debug.Log("Checkpoint guardado: " + checkpointId);
    }
}

