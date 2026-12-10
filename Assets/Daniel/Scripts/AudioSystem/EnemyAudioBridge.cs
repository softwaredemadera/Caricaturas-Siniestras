using UnityEngine;

namespace AudioSystem
{
    public class EnemyAudioBridge : MonoBehaviour
    {
        [Header("Sonidos 3D del Monstruo")]
        [Tooltip("Rugido o sonido al despertar (se mueve con el enemigo).")]
        [SerializeField] private SoundEventSO awakeningSound;

        [Tooltip("Sonido espacial al teletransportarse.")]
        [SerializeField] private SoundEventSO teleportSound;

        [Tooltip("Sonido de ataque/swing en la posición del enemigo.")]
        [SerializeField] private SoundEventSO attackSwingSound;

        [Tooltip("Impacto confirmado al golpear/agarrar al jugador.")]
        [SerializeField] private SoundEventSO attackHitSound;

        [Tooltip("Sonido continuo o grito durante el estado Reached (agarre).")]
        [SerializeField] private SoundEventSO reachedGrabSound;

        [Header("Música Dinámica (Opcional)")]
        [Tooltip("Música que suena cuando el enemigo entra en persecución (Follow).")]
        [SerializeField] private SoundEventSO chaseMusic;

        [Tooltip("Música a la que regresa al perder al jugador.")]
        [SerializeField] private SoundEventSO suspenseMusic;

        // Conectar a EnemyController.onReachedEnter o Animation Events
        public void PlayAwakeningSound()
        {
            AudioManager.Instance?.PlayAttached(awakeningSound, transform);
        }

        public void PlayTeleportSound()
        {
            AudioManager.Instance?.PlayAtPosition(teleportSound, transform.position);
        }

        public void PlayAttackSwingSound()
        {
            AudioManager.Instance?.PlayAtPosition(attackSwingSound, transform.position);
        }

        public void PlayAttackHitSound()
        {
            AudioManager.Instance?.PlayAtPosition(attackHitSound, transform.position);
        }

        public void PlayReachedGrabSound()
        {
            AudioManager.Instance?.PlayAttached(reachedGrabSound, transform);
        }

        public void StartChaseMusic()
        {
            if (chaseMusic != null)
            {
                AudioManager.Instance?.SetMusic(chaseMusic);
            }
        }

        public void StopChaseMusic()
        {
            if (suspenseMusic != null)
            {
                AudioManager.Instance?.SetMusic(suspenseMusic);
            }
        }
    }
}