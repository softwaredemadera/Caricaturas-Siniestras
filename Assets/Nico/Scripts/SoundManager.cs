using System.Collections;
using UnityEngine;

public class SoundManager : MonoBehaviour
{
    [Header("Sonidos")]
    [SerializeField] private AudioSource hitSound;
    [SerializeField] private AudioSource hit2Sound;
    [SerializeField] private AudioSource mechanismSound;
    [SerializeField] private AudioSource recordingNoiseSound;
    [SerializeField] private AudioSource stepSound;
    [SerializeField] private AudioSource dialogueSound;
    [SerializeField] private AudioSource elevatorSound;
    [SerializeField] private AudioSource movingElevatorSound;

    [SerializeField] private AudioSource earthquakeSound;

    [Header("Musica")]
    [SerializeField] private AudioSource suspenseMusic;
    [SerializeField] private AudioSource actionMusic;

    [Header("Pitch del diálogo")]
    [SerializeField] private int shortLimit = 30;    // hasta aquí: corta
    [SerializeField] private int mediumLimit = 60;   // hasta aquí: media
    [SerializeField] private int longLimit = 100;    // hasta aquí: larga

    [Header("Transición de música")]
    [SerializeField] private float musicFadeDuration = 2f;

    private AudioSource currentMusic;
    private Coroutine musicFadeCoroutine;
    private float suspenseMaxVolume;
    private float actionMaxVolume;

    [Header("Rango de pitch de dialogos")]

    [SerializeField] private float shortPitch = 0.85f;
    [SerializeField] private float mediumPitch = 0.95f;
    [SerializeField] private float longPitch = 1.1f;
    [SerializeField] private float veryLongPitch = 1.25f;
    Coroutine stepCoroutine;
    private float stepSpeed = 1f;


    void Awake()
    {
        suspenseMaxVolume = suspenseMusic.volume;
        actionMaxVolume = actionMusic.volume;

        AudioSource[] shortSounds =
        {
            hitSound, mechanismSound, recordingNoiseSound,
            stepSound, dialogueSound, elevatorSound
        };

        foreach (AudioSource source in shortSounds)
        {
            if (source != null && source.clip != null)
                source.clip.LoadAudioData();
        }
    }
    void Start()
    {
        //DontDestroyOnLoad(gameObject);
    }

    public void ChangeMusic(string musicName)
    {
        AudioSource target = null, other = null;
        float targetMax = 0f, otherMax = 0f;

        switch (musicName)
        {
            case "suspense":
                target = suspenseMusic; targetMax = suspenseMaxVolume;
                other = actionMusic; otherMax = actionMaxVolume;
                break;
            case "action":
                target = actionMusic; targetMax = actionMaxVolume;
                other = suspenseMusic; otherMax = suspenseMaxVolume;
                break;
            default:
                return;
        }

        // Si ya es la canción actual no hace nada
        if (target == currentMusic) return;
        if (currentMusic == null && target.isPlaying) { currentMusic = target; return; }

        currentMusic = target;

        if (musicFadeCoroutine != null) StopCoroutine(musicFadeCoroutine);
        musicFadeCoroutine = StartCoroutine(CrossfadeMusic(other, otherMax, target, targetMax));
    }

    IEnumerator CrossfadeMusic(AudioSource from, float fromMax, AudioSource to, float toMax)
    {
        float fromStart = from.isPlaying ? from.volume : 0f;
        float toStart = to.isPlaying ? to.volume : 0f;

        to.volume = toStart;
        if (!to.isPlaying) to.Play();

        float t = 0f;
        while (t < 1f)
        {
            // unscaled para que también funcione durante una pausa o un diálogo
            t += Time.unscaledDeltaTime / Mathf.Max(musicFadeDuration, 0.01f);
            to.volume = Mathf.Lerp(toStart, toMax, t);
            from.volume = Mathf.Lerp(fromStart, 0f, t);
            yield return null;
        }

        to.volume = toMax;
        from.Stop();
        from.volume = fromMax; // se deja listo para la próxima vez
        musicFadeCoroutine = null;
    }

    public void PlaySound(AudioSource audioSource, float duration) //reproduce un sonido y lo detiene después de la duración especificada
    {
        audioSource.Play();
        StartCoroutine(StopSoundAfterDuration(audioSource, duration));
    }

    public void PlaySound(AudioSource audioSource) //reproduce un sonido y lo detiene después de su duración
    {
        PlaySound(audioSource, audioSource.clip.length);
    }

    IEnumerator StopSoundAfterDuration(AudioSource audioSource, float duration)
    {
        yield return new WaitForSeconds(duration);
        audioSource.Stop();
    }

    public void IncreaseNoiseSound()
    {
        if (recordingNoiseSound.volume < 1f)
        {
            recordingNoiseSound.volume += 0.4f;
        }
    }

    public void PlaySound(string soundName) //reproduce un sonido según su nombre
    {
        switch (soundName)
        {
            case "hit":
                PlaySound(hitSound);
                break;
            case "hit2":
                PlaySound(hit2Sound);
                break;
            case "mechanism":
                PlaySound(mechanismSound, 1f);
                break;
            case "recordingNoise":
                PlaySound(recordingNoiseSound);
                break;
            case "elevator":
                PlaySound(elevatorSound);
                break;
            case "movingElevator":
                playMovingElevatorSound(3f);
                break;
            case "earthquake":
                PlaySound(earthquakeSound);
                break;
        }
    }

    public void playMovingElevatorSound(float delay)
    {
        StartCoroutine(CplayElevatorSound(delay));
    }

    IEnumerator CplayElevatorSound(float delay)
    {
        PlaySound(movingElevatorSound);
        yield return new WaitForSeconds(delay);
        StopSound("movingElevator");
    }


    public void StopSound(string soundName) //detiene un sonido según su nombre
    {
        switch (soundName)
        {
            case "hit":
                hitSound.Stop();
                break;
            case "mechanism":
                mechanismSound.Stop();
                break;
            case "recordingNoise":
                recordingNoiseSound.Stop();
                break;
            case "elevator":
                elevatorSound.Stop();
                break;
            case "movingElevator":
                movingElevatorSound.Stop();
                break;
            case "earthquake":
                earthquakeSound.Stop();
                break;
        }
    }

    public void StartSteps(float speed)
    {
        stepSpeed = speed;         
        if (stepCoroutine == null)               
            stepCoroutine = StartCoroutine(CoroutineWalk());
    }

    public void StopSteps()
    {
        if (stepCoroutine == null) return;
        StopCoroutine(stepCoroutine);
        stepCoroutine = null;
    }

    public void StartDialogueSound(int characterCount)
    {
        if (characterCount <= shortLimit)
            dialogueSound.pitch = shortPitch;
        else if (characterCount <= mediumLimit)
            dialogueSound.pitch = mediumPitch;
        else if (characterCount <= longLimit)
            dialogueSound.pitch = longPitch;
        else
            dialogueSound.pitch = veryLongPitch;

        dialogueSound.loop = true;
        if (!dialogueSound.isPlaying) dialogueSound.Play();
    }

    public void StopDialogueSound()
    {
        dialogueSound.Stop();
    }

    IEnumerator CoroutineWalk()
    {
        while (true)
        {
            stepSound.pitch = Random.Range(0.9f, 1.1f);
            PlaySound(stepSound);
            yield return new WaitForSeconds(0.6f / stepSpeed);
        }
    }



}
