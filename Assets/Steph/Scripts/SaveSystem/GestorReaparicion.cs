using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class GestorReaparicion : MonoBehaviour
{
    [Serializable]
    public class SpawnCheckpoint
    {
        public int checkpointId;
        public Transform punto;
    }

    [Header("Referencias")]
    [SerializeField] private Transform jugador;

    [Header("Spawn inicial")]
    [SerializeField] private Transform spawnInicial;

    [Header("Spawns de checkpoints")]
    [SerializeField] private SpawnCheckpoint[] checkpoints;

    private void Start()
    {
        Reaparecer();
    }
    public void Reaparecer()
    {
        int checkpointId = ProgresoJuego.CheckpointActual;

        Transform destino = spawnInicial;

        foreach (SpawnCheckpoint checkpoint in checkpoints)
        {
            if (checkpoint.checkpointId == checkpointId)
            {
                destino = checkpoint.punto;
                break;
            }
        }

        if (jugador == null || destino == null)
        {
            Debug.LogError("Falta asignar el jugador o el punto de aparición.");
            return;
        }

        CharacterController controller =
            jugador.GetComponent<CharacterController>();

        if (controller != null)
            controller.enabled = false;

        jugador.SetPositionAndRotation(destino.position, destino.rotation);

        PlayerController playerController = jugador.GetComponent<PlayerController>();

       // if (playerController != null)
         //   playerController.ResetMovementState();

        if (controller != null)
            controller.enabled = true;

        Rigidbody rb = jugador.GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        Debug.Log("Jugador reapareció en checkpoint: " + checkpointId);
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Reaparecer();
        }
    }
#endif
}
