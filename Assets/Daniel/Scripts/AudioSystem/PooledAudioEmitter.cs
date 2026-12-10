using System;
using UnityEngine;
using UnityEngine.Audio;

namespace AudioSystem
{
    [RequireComponent(typeof(AudioSource))]
    public class PooledAudioEmitter : MonoBehaviour
    {
        private AudioSource source;
        private Transform followTarget;
        private Action<PooledAudioEmitter> onFinishedCallback;
        private bool isTracking;
        private bool isPlayingActive;

        public SoundEventSO CurrentEvent { get; private set; }
        public float StartTime { get; private set; }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
        }

        public void Initialize(Action<PooledAudioEmitter> returnCallback)
        {
            onFinishedCallback = returnCallback;
        }

        public void Play(
            SoundEventSO soundEvent,
            AudioClip clip,
            AudioMixerGroup mixerGroup,
            Vector3 worldPosition,
            Transform targetToFollow = null)
        {
            CurrentEvent = soundEvent;
            StartTime = Time.unscaledTime;

            if (targetToFollow != null)
            {
                followTarget = targetToFollow;
                isTracking = true;
                transform.position = followTarget.position;
            }
            else
            {
                followTarget = null;
                isTracking = false;
                transform.position = worldPosition;
            }

            source.outputAudioMixerGroup = mixerGroup;
            source.clip = clip;
            source.volume = soundEvent.Volume;
            source.pitch = soundEvent.GetRandomPitch();
            source.priority = soundEvent.Priority;

            if (soundEvent.Is3D)
            {
                source.spatialBlend = 1f;
                source.minDistance = soundEvent.MinDistance;
                source.maxDistance = soundEvent.MaxDistance;
            }
            else
            {
                source.spatialBlend = 0f;
            }

            gameObject.SetActive(true);
            isPlayingActive = true;
            source.Play();
        }

        private void LateUpdate()
        {
            if (!isPlayingActive)
            {
                return;
            }

            // Si el emisor debe seguir a un objeto en movimiento (ej. monstruo rugiendo o ascensor)
            if (isTracking)
            {
                if (followTarget != null)
                {
                    transform.position = followTarget.position;
                }
                else
                {
                    // Si el objetivo fue destruido mientras sonaba, dejamos de seguirlo sin lanzar error
                    isTracking = false;
                }
            }

            // Detectamos fin natural de reproducción (ignorando pausas globales si AudioListener.pause está activo)
            if (!source.isPlaying && !AudioListener.pause)
            {
                FinishAndReturn();
            }
        }

        public void StopImmediately()
        {
            if (!isPlayingActive)
            {
                return;
            }

            source.Stop();
            FinishAndReturn();
        }

        private void FinishAndReturn()
        {
            isPlayingActive = false;
            isTracking = false;
            followTarget = null;
            CurrentEvent = null;
            source.clip = null;

            gameObject.SetActive(false);
            onFinishedCallback?.Invoke(this);
        }
    }
}