using UnityEngine;

namespace AudioSystem
{
    [CreateAssetMenu(fileName = "SFX_NewSound", menuName = "Audio System/Sound Event")]
    public class SoundEventSO : ScriptableObject
    {
        [Header("Clasificación")]
        [SerializeField] private AudioCategory category = AudioCategory.LevelEvent;

        [Header("Clips de Audio")]
        [Tooltip("Si asignas varios clips, se elegirá uno aleatorio sin repetir el inmediatamente anterior.")]
        [SerializeField] private AudioClip[] clips;

        [Tooltip("Precarga los datos del clip en RAM al iniciar para evitar tirones en la primera reproducción.")]
        [SerializeField] private bool preloadAudioData = true;

        [Header("Volumen y Pitch")]
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;

        [Range(0.1f, 3f)]
        [SerializeField] private float minPitch = 0.95f;

        [Range(0.1f, 3f)]
        [SerializeField] private float maxPitch = 1.05f;

        [Header("Configuración Espacial")]
        [Tooltip("Activado = Sonido 3D posicional en el mundo. Desactivado = Sonido 2D global (UI, Música, Diálogos).")]
        [SerializeField] private bool is3D = true;

        [Tooltip("Distancia a partir de la cual el volumen comienza a atenuarse (solo 3D).")]
        [Min(0.1f)]
        [SerializeField] private float minDistance = 2f;

        [Tooltip("Distancia máxima audible. Si el jugador está más lejos, el sonido ni siquiera se reproduce (Distance Culling).")]
        [Min(1f)]
        [SerializeField] private float maxDistance = 20f;

        [Header("Control de Concurrencia")]
        [Tooltip("Tiempo mínimo en segundos entre reproducciones consecutivas de este mismo evento.")]
        [Min(0f)]
        [SerializeField] private float cooldown = 0.05f;

        [Tooltip("Prioridad del AudioSource en Unity (0 = máxima prioridad, 256 = mínima prioridad).")]
        [Range(0, 256)]
        [SerializeField] private int priority = 128;

        // Estado interno en tiempo de ejecución (no serializado)
        [System.NonSerialized] private int lastClipIndex = -1;
        [System.NonSerialized] private float lastPlayTime = float.NegativeInfinity;

        public AudioCategory Category => category;
        public bool PreloadAudioData => preloadAudioData;
        public float Volume => volume;
        public bool Is3D => is3D;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public int Priority => priority;

        public bool HasValidClips => clips != null && clips.Length > 0;

        public bool CanPlay()
        {
            if (!HasValidClips)
            {
                return false;
            }

            if (cooldown > 0f && Time.unscaledTime < lastPlayTime + cooldown)
            {
                return false;
            }

            return true;
        }

        public void RegisterPlay()
        {
            lastPlayTime = Time.unscaledTime;
        }

        public AudioClip GetRandomClip()
        {
            if (!HasValidClips)
            {
                return null;
            }

            if (clips.Length == 1)
            {
                lastClipIndex = 0;
                return clips[0];
            }

            // Evita repetir exactamente el mismo clip dos veces seguidas
            int index = Random.Range(0, clips.Length - 1);
            if (index >= lastClipIndex && lastClipIndex >= 0)
            {
                index++;
            }

            lastClipIndex = index;
            return clips[index];
        }

        public float GetRandomPitch()
        {
            if (Mathf.Approximately(minPitch, maxPitch))
            {
                return minPitch;
            }

            return Random.Range(minPitch, maxPitch);
        }

        public void PreloadClips()
        {
            if (!preloadAudioData || !HasValidClips)
            {
                return;
            }

            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && clips[i].loadState == AudioDataLoadState.Unloaded)
                {
                    clips[i].LoadAudioData();
                }
            }
        }
    }
}