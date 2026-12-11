using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class GestorReaparicion : MonoBehaviour
{
    // Clase que relaciona el identificador de un checkpoint con su punto de aparición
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

    // Al iniciar la escena, coloca al jugador en su último punto de aparición guardado
    private void Start()
    {
        // Descomentar únicamente si se desea borrar el progreso para realizar pruebas
        // ProgresoJuego.BorrarProgreso();
        SetCursorLocked(true);
        Reaparecer();
    }

    private static void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    // Determina dónde debe aparecer el jugador según el progreso guardado
    public void Reaparecer()
    {
        // Obtiene el identificador del último checkpoint guardado
        int checkpointId = ProgresoJuego.CheckpointActual;

        // Por defecto, utiliza el punto de aparición inicial
        Transform destino = spawnInicial;

        // Busca si existe un punto de aparición asociado al checkpoint guardado
        foreach (SpawnCheckpoint checkpoint in checkpoints)
        {
            if (checkpoint.checkpointId == checkpointId)
            {
                destino = checkpoint.punto;
                break;
            }
        }

        // Comprueba que las referencias necesarias estén asignadas
        if (jugador == null || destino == null)
        {
            Debug.LogError("Falta asignar el jugador o el punto de aparición.");
            return;
        }

        // Obtiene el CharacterController del jugador
        jugador.TryGetComponent(out CharacterController controller);

        // Desactiva temporalmente el controlador para permitir cambiar la posición
        if (controller != null)
            controller.enabled = false;

        // Coloca al jugador en la posición y rotación del punto de aparición
        jugador.SetPositionAndRotation(destino.position, destino.rotation);

        // Obtiene el controlador de movimiento del jugador.
        jugador.TryGetComponent(out PlayerController playerController);

        // Reinicia las variables de movimiento y la orientación de la cámara
        if (playerController != null)
            playerController.ResetMovementState();

        // Reactiva el CharacterController después de cambiar la posición
        if (controller != null)
            controller.enabled = true;

        // Obtiene el Rigidbody del jugador, si tiene uno.
        jugador.TryGetComponent(out Rigidbody rb);

        // Reinicia las velocidades físicas para evitar movimientos residuales
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // Muestra en la consola el checkpoint utilizado para reaparecer
        Debug.Log("Jugador reapareció en checkpoint: " + checkpointId);
    }

#if UNITY_EDITOR
    // Permite probar manualmente la reaparición presionando R en el editor de Unity
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Reaparecer();
        }
    }
#endif
}

