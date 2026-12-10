using UnityEngine;

namespace AI.Enemy
{
    public enum EnemyBreathType
    {
        None,
        Dormant,
        Idle,
        Patrol,
        Follow,
        Attack,
        Reached,
        Teleport
    }

    public class EnemyAudioController : MonoBehaviour
    {
        [Header("AudioSources (En el Objeto Padre)")]
        [SerializeField] private AudioSource footstepsSource;
        [SerializeField] private AudioSource breathLoopSource;
        [SerializeField] private AudioSource effectsSource;

        [Header("Volúmenes (Inspector)")]
        [Range(0f, 1f)][SerializeField] private float footstepsVolume = 0.8f;
        [Range(0f, 1f)][SerializeField] private float breathVolume = 0.6f;
        [Range(0f, 1f)][SerializeField] private float effectsVolume = 0.8f;

        [Header("Variación de Pitch")]
        [Range(0f, 0.25f)][SerializeField] private float footstepPitchJitter = 0.05f;
        [Range(0f, 0.25f)][SerializeField] private float effectPitchJitter = 0.04f;

        [Header("Clips de Pasos (Animation Events)")]
        [SerializeField] private AudioClip[] walkFootstepClips;
        [SerializeField] private AudioClip[] runFootstepClips;

        [Header("Respiración en Loop por Estado")]
        [SerializeField] private AudioClip[] dormantBreathClips;
        [SerializeField] private AudioClip[] idleBreathClips;
        [SerializeField] private AudioClip[] patrolBreathClips;
        [SerializeField] private AudioClip[] followBreathClips;
        [SerializeField] private AudioClip[] attackBreathClips;
        [SerializeField] private AudioClip[] reachedBreathClips;
        [SerializeField] private AudioClip[] teleportBreathClips;

        [Header("Otros Efectos del Enemigo (One-Shot)")]
        [SerializeField] private AudioClip[] awakenStartClips;
        [SerializeField] private AudioClip[] reachedStartClips;
        [SerializeField] private AudioClip[] attackSwingClips;
        [SerializeField] private AudioClip[] attackHitClips;
        [SerializeField] private AudioClip[] teleportClips;

        private int lastWalkIndex = -1;
        private int lastRunIndex = -1;
        private int lastBreathIndex = -1;
        private int lastEffectIndex = -1;
        private EnemyBreathType activeBreathOwner = EnemyBreathType.None;

        private void Awake()
        {
            ApplyVolumes();
            ConfigureLoopSource();
        }

        private void OnDisable()
        {
            StopBreathingLoop();
        }

        private void OnValidate()
        {
            footstepsVolume = Mathf.Clamp01(footstepsVolume);
            breathVolume = Mathf.Clamp01(breathVolume);
            effectsVolume = Mathf.Clamp01(effectsVolume);
            footstepPitchJitter = Mathf.Clamp(footstepPitchJitter, 0f, 0.25f);
            effectPitchJitter = Mathf.Clamp(effectPitchJitter, 0f, 0.25f);

            ApplyVolumes();
            ConfigureLoopSource();
        }

        public void ApplyVolumes()
        {
            if (footstepsSource != null)
            {
                footstepsSource.volume = footstepsVolume;
            }

            if (breathLoopSource != null)
            {
                breathLoopSource.volume = breathVolume;
            }

            if (effectsSource != null)
            {
                effectsSource.volume = effectsVolume;
            }
        }

        private void ConfigureLoopSource()
        {
            if (breathLoopSource != null)
            {
                breathLoopSource.loop = true;
                breathLoopSource.playOnAwake = false;
            }
        }

        // --- PASOS (Animation Events) ---

        public void PlayWalkFootstep()
        {
            PlayOneShotRandom(footstepsSource, walkFootstepClips, footstepsVolume, footstepPitchJitter, ref lastWalkIndex);
        }

        public void PlayRunFootstep()
        {
            PlayOneShotRandom(footstepsSource, runFootstepClips, footstepsVolume, footstepPitchJitter, ref lastRunIndex);
        }

        // --- RESPIRACIÓN EN LOOP CON PROTECCIÓN DE ESTADO ---

        public void StartStateBreathingLoop(EnemyBreathType breathType)
        {
            if (breathLoopSource == null)
            {
                return;
            }

            AudioClip[] clips = GetBreathClips(breathType);
            if (clips == null || clips.Length == 0)
            {
                StopBreathingLoop();
                return;
            }

            int index = PickRandomIndex(clips.Length, ref lastBreathIndex);
            AudioClip chosenClip = clips[index];
            if (chosenClip == null)
            {
                StopBreathingLoop();
                return;
            }

            activeBreathOwner = breathType;
            breathLoopSource.loop = true;
            breathLoopSource.volume = breathVolume;
            breathLoopSource.pitch = effectPitchJitter > 0f ? 1f + Random.Range(-effectPitchJitter, effectPitchJitter) : 1f;

            if (breathLoopSource.clip != chosenClip || !breathLoopSource.isPlaying)
            {
                breathLoopSource.clip = chosenClip;
                breathLoopSource.Play();
            }
        }

        public void StopStateBreathingLoop(EnemyBreathType breathType)
        {
            if (activeBreathOwner == breathType)
            {
                StopBreathingLoop();
            }
        }

        public void StopBreathingLoop()
        {
            activeBreathOwner = EnemyBreathType.None;

            if (breathLoopSource == null)
            {
                return;
            }

            if (breathLoopSource.isPlaying)
            {
                breathLoopSource.Stop();
            }

            breathLoopSource.clip = null;
        }

        // --- EFECTOS PUNTUALES (Incluye inicio de Awakening y Reached vía Animation Event) ---

        public void PlayAwakenStart()
        {
            PlayOneShotRandom(effectsSource, awakenStartClips, effectsVolume, effectPitchJitter, ref lastEffectIndex);
        }

        public void PlayReachedStart()
        {
            PlayOneShotRandom(effectsSource, reachedStartClips, effectsVolume, effectPitchJitter, ref lastEffectIndex);
        }

        public void PlayAttackSwing()
        {
            PlayOneShotRandom(effectsSource, attackSwingClips, effectsVolume, effectPitchJitter, ref lastEffectIndex);
        }

        public void PlayAttackHit()
        {
            PlayOneShotRandom(effectsSource, attackHitClips, effectsVolume, effectPitchJitter, ref lastEffectIndex);
        }

        public void PlayTeleport()
        {
            PlayOneShotRandom(effectsSource, teleportClips, effectsVolume, effectPitchJitter, ref lastEffectIndex);
        }

        private AudioClip[] GetBreathClips(EnemyBreathType breathType)
        {
            switch (breathType)
            {
                case EnemyBreathType.Dormant: return dormantBreathClips;
                case EnemyBreathType.Idle: return idleBreathClips;
                case EnemyBreathType.Patrol: return patrolBreathClips;
                case EnemyBreathType.Follow: return followBreathClips;
                case EnemyBreathType.Attack: return attackBreathClips;
                case EnemyBreathType.Reached: return reachedBreathClips;
                case EnemyBreathType.Teleport: return teleportBreathClips;
                default: return null;
            }
        }

        private static void PlayOneShotRandom(
            AudioSource source,
            AudioClip[] clips,
            float volume,
            float pitchJitter,
            ref int lastIndex)
        {
            if (source == null || clips == null || clips.Length == 0)
            {
                return;
            }

            int index = PickRandomIndex(clips.Length, ref lastIndex);
            AudioClip clip = clips[index];
            if (clip == null)
            {
                return;
            }

            source.volume = volume;
            source.pitch = pitchJitter > 0f ? 1f + Random.Range(-pitchJitter, pitchJitter) : 1f;
            source.PlayOneShot(clip, volume);
        }

        private static int PickRandomIndex(int length, ref int lastIndex)
        {
            if (length <= 1)
            {
                lastIndex = 0;
                return 0;
            }

            int index = Random.Range(0, length);
            if (index == lastIndex)
            {
                index = (index + 1) % length;
            }

            lastIndex = index;
            return index;
        }
    }
}