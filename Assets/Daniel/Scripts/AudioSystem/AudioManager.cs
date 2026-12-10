using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Mixer y Grupos")]
        [SerializeField] private AudioMixer mainMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup ambienceGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup uiGroup;
        [SerializeField] private AudioMixerGroup dialogueGroup;

        [Header("Pool de Emisores Espaciales (3D / SFX)")]
        [Min(4)]
        [SerializeField] private int initialPoolSize = 16;

        [Tooltip("Si se agotan los emisores del pool, recicla el sonido más antiguo en reproducción.")]
        [SerializeField] private bool recycleOldestWhenFull = true;

        [Header("Transiciones de Música y Ambiente")]
        [Min(0.05f)]
        [SerializeField] private float defaultMusicFadeDuration = 2.0f;

        [Min(0.05f)]
        [SerializeField] private float defaultAmbienceFadeDuration = 2.5f;

        [Header("Configuración de Diálogos")]
        [SerializeField] private int shortDialogueLimit = 30;
        [SerializeField] private int mediumDialogueLimit = 60;
        [SerializeField] private int longDialogueLimit = 100;
        [SerializeField] private float shortDialoguePitch = 0.85f;
        [SerializeField] private float mediumDialoguePitch = 0.95f;
        [SerializeField] private float longDialoguePitch = 1.1f;
        [SerializeField] private float veryLongDialoguePitch = 1.25f;

        // Canales dedicados internos
        private AudioSource musicChannelA;
        private AudioSource musicChannelB;
        private AudioSource activeMusicChannel;
        private SoundEventSO currentMusicEvent;
        private Coroutine musicFadeCoroutine;

        private AudioSource ambienceChannelA;
        private AudioSource ambienceChannelB;
        private AudioSource activeAmbienceChannel;
        private SoundEventSO currentAmbienceEvent;
        private Coroutine ambienceFadeCoroutine;

        private AudioSource sfx2DSource;
        private AudioSource dialogueSource;

        // Pool de emisores
        private readonly Queue<PooledAudioEmitter> availableEmitters = new Queue<PooledAudioEmitter>();
        private readonly List<PooledAudioEmitter> activeEmitters = new List<PooledAudioEmitter>();

        // Caché del AudioListener para Distance Culling sin búsquedas por frame
        private AudioListener cachedListener;
        private float nextListenerSearchTime;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            BuildInternalChannels();
            BuildEmitterPool();
        }

        private void BuildInternalChannels()
        {
            musicChannelA = CreateDedicatedSource("Music_Channel_A", musicGroup, true);
            musicChannelB = CreateDedicatedSource("Music_Channel_B", musicGroup, true);
            activeMusicChannel = musicChannelA;

            ambienceChannelA = CreateDedicatedSource("Ambience_Channel_A", ambienceGroup, true);
            ambienceChannelB = CreateDedicatedSource("Ambience_Channel_B", ambienceGroup, true);
            activeAmbienceChannel = ambienceChannelA;

            sfx2DSource = CreateDedicatedSource("SFX_2D_Channel", sfxGroup, false);
            dialogueSource = CreateDedicatedSource("Dialogue_Channel", dialogueGroup, true);
        }

        private AudioSource CreateDedicatedSource(string childName, AudioMixerGroup group, bool loop)
        {
            GameObject child = new GameObject(childName);
            child.transform.SetParent(transform, false);

            AudioSource source = child.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = group;
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        private void BuildEmitterPool()
        {
            GameObject poolContainer = new GameObject("Spatial_Emitter_Pool");
            poolContainer.transform.SetParent(transform, false);

            for (int i = 0; i < initialPoolSize; i++)
            {
                GameObject emitterObj = new GameObject($"AudioEmitter_{i:00}");
                emitterObj.transform.SetParent(poolContainer.transform, false);
                emitterObj.SetActive(false);

                PooledAudioEmitter emitter = emitterObj.AddComponent<PooledAudioEmitter>();
                emitter.Initialize(ReturnEmitterToPool);
                availableEmitters.Enqueue(emitter);
            }
        }

        private void ReturnEmitterToPool(PooledAudioEmitter emitter)
        {
            activeEmitters.Remove(emitter);
            if (!availableEmitters.Contains(emitter))
            {
                availableEmitters.Enqueue(emitter);
            }
        }

        private PooledAudioEmitter AcquireEmitter()
        {
            if (availableEmitters.Count > 0)
            {
                PooledAudioEmitter emitter = availableEmitters.Dequeue();
                activeEmitters.Add(emitter);
                return emitter;
            }

            if (recycleOldestWhenFull && activeEmitters.Count > 0)
            {
                PooledAudioEmitter oldest = activeEmitters[0];
                for (int i = 1; i < activeEmitters.Count; i++)
                {
                    if (activeEmitters[i].StartTime < oldest.StartTime)
                    {
                        oldest = activeEmitters[i];
                    }
                }

                oldest.StopImmediately();
                if (availableEmitters.Count > 0)
                {
                    PooledAudioEmitter recycled = availableEmitters.Dequeue();
                    activeEmitters.Add(recycled);
                    return recycled;
                }
            }

            return null;
        }

        private AudioMixerGroup GetMixerGroupForCategory(AudioCategory category)
        {
            switch (category)
            {
                case AudioCategory.Music:
                    return musicGroup;
                case AudioCategory.Ambience:
                    return ambienceGroup;
                case AudioCategory.UI:
                    return uiGroup;
                case AudioCategory.Dialogue:
                    return dialogueGroup;
                case AudioCategory.Player:
                case AudioCategory.Monster:
                case AudioCategory.LevelEvent:
                default:
                    return sfxGroup;
            }
        }

        private bool IsWithinAudibleRange(Vector3 soundPosition, float maxDistance)
        {
            if (cachedListener == null || !cachedListener.isActiveAndEnabled)
            {
                if (Time.unscaledTime >= nextListenerSearchTime)
                {
                    cachedListener = FindFirstObjectByType<AudioListener>();
                    nextListenerSearchTime = Time.unscaledTime + 1.0f;
                }
            }

            if (cachedListener == null)
            {
                return true;
            }

            Vector3 offset = cachedListener.transform.position - soundPosition;
            return offset.sqrMagnitude <= maxDistance * maxDistance;
        }

        // =========================================================================
        // API PÚBLICA: EFECTOS DE SONIDO (2D, 3D ESTÁTICO Y 3D EN MOVIMIENTO)
        // =========================================================================

        public void Play2D(SoundEventSO soundEvent)
        {
            if (soundEvent == null || !soundEvent.CanPlay())
            {
                return;
            }

            AudioClip clip = soundEvent.GetRandomClip();
            if (clip == null)
            {
                return;
            }

            soundEvent.RegisterPlay();

            AudioSource targetSource = sfx2DSource;
            targetSource.outputAudioMixerGroup = GetMixerGroupForCategory(soundEvent.Category);
            targetSource.pitch = soundEvent.GetRandomPitch();
            targetSource.PlayOneShot(clip, soundEvent.Volume);
        }

        public void PlayAtPosition(SoundEventSO soundEvent, Vector3 worldPosition)
        {
            if (soundEvent == null || !soundEvent.CanPlay())
            {
                return;
            }

            if (!soundEvent.Is3D)
            {
                Play2D(soundEvent);
                return;
            }

            if (!IsWithinAudibleRange(worldPosition, soundEvent.MaxDistance))
            {
                return;
            }

            AudioClip clip = soundEvent.GetRandomClip();
            if (clip == null)
            {
                return;
            }

            PooledAudioEmitter emitter = AcquireEmitter();
            if (emitter == null)
            {
                return;
            }

            soundEvent.RegisterPlay();
            emitter.Play(soundEvent, clip, GetMixerGroupForCategory(soundEvent.Category), worldPosition, null);
        }

        public void PlayAttached(SoundEventSO soundEvent, Transform targetTransform)
        {
            if (targetTransform == null)
            {
                return;
            }

            if (soundEvent == null || !soundEvent.CanPlay())
            {
                return;
            }

            if (!soundEvent.Is3D)
            {
                Play2D(soundEvent);
                return;
            }

            if (!IsWithinAudibleRange(targetTransform.position, soundEvent.MaxDistance))
            {
                return;
            }

            AudioClip clip = soundEvent.GetRandomClip();
            if (clip == null)
            {
                return;
            }

            PooledAudioEmitter emitter = AcquireEmitter();
            if (emitter == null)
            {
                return;
            }

            soundEvent.RegisterPlay();
            emitter.Play(soundEvent, clip, GetMixerGroupForCategory(soundEvent.Category), targetTransform.position, targetTransform);
        }

        // =========================================================================
        // API PÚBLICA: MÚSICA Y AMBIENTES (CON CROSSFADE SUAVE)
        // =========================================================================

        public void SetMusic(SoundEventSO musicEvent, float fadeDuration = -1f)
        {
            if (musicEvent == null || !musicEvent.HasValidClips)
            {
                return;
            }

            if (currentMusicEvent == musicEvent && activeMusicChannel.isPlaying)
            {
                return;
            }

            currentMusicEvent = musicEvent;
            float duration = fadeDuration >= 0f ? fadeDuration : defaultMusicFadeDuration;

            AudioSource outgoing = activeMusicChannel;
            AudioSource incoming = (activeMusicChannel == musicChannelA) ? musicChannelB : musicChannelA;
            activeMusicChannel = incoming;

            if (musicFadeCoroutine != null)
            {
                StopCoroutine(musicFadeCoroutine);
            }

            musicFadeCoroutine = StartCoroutine(CrossfadeRoutine(outgoing, incoming, musicEvent, duration, () => musicFadeCoroutine = null));
        }

        public void StopMusic(float fadeDuration = -1f)
        {
            currentMusicEvent = null;
            float duration = fadeDuration >= 0f ? fadeDuration : defaultMusicFadeDuration;

            if (musicFadeCoroutine != null)
            {
                StopCoroutine(musicFadeCoroutine);
            }

            musicFadeCoroutine = StartCoroutine(FadeOutRoutine(activeMusicChannel, duration, () => musicFadeCoroutine = null));
        }

        public void SetAmbience(SoundEventSO ambienceEvent, float fadeDuration = -1f)
        {
            if (ambienceEvent == null || !ambienceEvent.HasValidClips)
            {
                return;
            }

            if (currentAmbienceEvent == ambienceEvent && activeAmbienceChannel.isPlaying)
            {
                return;
            }

            currentAmbienceEvent = ambienceEvent;
            float duration = fadeDuration >= 0f ? fadeDuration : defaultAmbienceFadeDuration;

            AudioSource outgoing = activeAmbienceChannel;
            AudioSource incoming = (activeAmbienceChannel == ambienceChannelA) ? ambienceChannelB : ambienceChannelA;
            activeAmbienceChannel = incoming;

            if (ambienceFadeCoroutine != null)
            {
                StopCoroutine(ambienceFadeCoroutine);
            }

            ambienceFadeCoroutine = StartCoroutine(CrossfadeRoutine(outgoing, incoming, ambienceEvent, duration, () => ambienceFadeCoroutine = null));
        }

        public void StopAmbience(float fadeDuration = -1f)
        {
            currentAmbienceEvent = null;
            float duration = fadeDuration >= 0f ? fadeDuration : defaultAmbienceFadeDuration;

            if (ambienceFadeCoroutine != null)
            {
                StopCoroutine(ambienceFadeCoroutine);
            }

            ambienceFadeCoroutine = StartCoroutine(FadeOutRoutine(activeAmbienceChannel, duration, () => ambienceFadeCoroutine = null));
        }

        private IEnumerator CrossfadeRoutine(
            AudioSource outgoing,
            AudioSource incoming,
            SoundEventSO targetEvent,
            float duration,
            System.Action onComplete)
        {
            AudioClip nextClip = targetEvent.GetRandomClip();
            float targetVolume = targetEvent.Volume;

            incoming.clip = nextClip;
            incoming.pitch = targetEvent.GetRandomPitch();
            incoming.volume = 0f;
            incoming.Play();

            float startOutgoingVolume = outgoing.isPlaying ? outgoing.volume : 0f;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.01f));

                incoming.volume = Mathf.Lerp(0f, targetVolume, t);
                if (outgoing.isPlaying)
                {
                    outgoing.volume = Mathf.Lerp(startOutgoingVolume, 0f, t);
                }

                yield return null;
            }

            incoming.volume = targetVolume;
            outgoing.Stop();
            outgoing.clip = null;
            onComplete?.Invoke();
        }

        private IEnumerator FadeOutRoutine(AudioSource channel, float duration, System.Action onComplete)
        {
            if (!channel.isPlaying)
            {
                onComplete?.Invoke();
                yield break;
            }

            float startVolume = channel.volume;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(duration, 0.01f));
                channel.volume = Mathf.Lerp(startVolume, 0f, t);
                yield return null;
            }

            channel.Stop();
            channel.clip = null;
            onComplete?.Invoke();
        }

        // =========================================================================
        // API PÚBLICA: DIÁLOGOS Y CONTROL DE MIXER
        // =========================================================================

        public void PlayDialogueSound(SoundEventSO dialogueEvent, int characterCount)
        {
            if (dialogueEvent == null || !dialogueEvent.HasValidClips)
            {
                return;
            }

            AudioClip clip = dialogueEvent.GetRandomClip();
            if (clip == null)
            {
                return;
            }

            if (characterCount <= shortDialogueLimit)
                dialogueSource.pitch = shortDialoguePitch;
            else if (characterCount <= mediumDialogueLimit)
                dialogueSource.pitch = mediumDialoguePitch;
            else if (characterCount <= longDialogueLimit)
                dialogueSource.pitch = longDialoguePitch;
            else
                dialogueSource.pitch = veryLongDialoguePitch;

            dialogueSource.volume = dialogueEvent.Volume;
            if (dialogueSource.clip != clip)
            {
                dialogueSource.clip = clip;
            }

            if (!dialogueSource.isPlaying)
            {
                dialogueSource.Play();
            }
        }

        public void StopDialogueSound()
        {
            if (dialogueSource != null && dialogueSource.isPlaying)
            {
                dialogueSource.Stop();
            }
        }

        public void SetMixerVolume(string exposedParameterName, float normalizedVolume)
        {
            if (mainMixer == null)
            {
                return;
            }

            float clamped = Mathf.Clamp(normalizedVolume, 0.0001f, 1f);
            float dB = Mathf.Log10(clamped) * 20f;
            mainMixer.SetFloat(exposedParameterName, dB);
        }
    }
}