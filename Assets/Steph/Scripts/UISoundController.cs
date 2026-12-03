using UnityEngine;

public class UISoundController : MonoBehaviour
{
    [Header("UI Sounds")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;
    [SerializeField] private AudioClip transitionSound;

    [Header("Audio Source")]
    [SerializeField] private AudioSource audioSource;

    public void PlayHoverSound() => PlayUISound(hoverSound);
    public void PlayClickSound() => PlayUISound(clickSound);
    public void PlayTransitionSound() => PlayUISound(transitionSound);

    private void PlayUISound(AudioClip clip)
    {
        if (clip == null || audioSource == null)
            return;

        audioSource.PlayOneShot(clip);
    }

    public void TestSound()
    {
        Debug.Log("TestSound fue llamado");

        if (clickSound != null && audioSource != null)
            audioSource.PlayOneShot(clickSound);
    }
}
