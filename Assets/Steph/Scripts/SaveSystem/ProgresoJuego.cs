using UnityEngine;

public static class ProgresoJuego
{
    private const string ClaveCheckpoint = "checkpoint";

    // 0 significa que todavía no hay ningún checkpoint guardado
    public static int CheckpointActual
    {
        get { return PlayerPrefs.GetInt(ClaveCheckpoint, 0); }
    }

    // Comprueba si existe progreso guardado
    public static bool TieneProgreso
    {
        get { return CheckpointActual > 0; }
    }

    // Guarda el nuevo checkpoint
    public static void GuardarCheckpoint(int checkpointId)
    {
        int checkpointGuardado = CheckpointActual;

        // Evita retroceder en el progreso
        if (checkpointId > checkpointGuardado)
        {
            PlayerPrefs.SetInt(ClaveCheckpoint, checkpointId);
            PlayerPrefs.Save();

            Debug.Log("Progreso guardado. Checkpoint: " + checkpointId);
        }
    }

    // Elimina el progreso
    public static void BorrarProgreso()
    {
        PlayerPrefs.DeleteKey(ClaveCheckpoint);
        PlayerPrefs.Save();

        Debug.Log("Progreso reiniciado.");
    }
}
