using System.Collections;
using TMPro;
using UnityEngine;

public class InteractionUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private TextMeshProUGUI promptText;   // "E - Abrir"
    [SerializeField] private TextMeshProUGUI messageText;  // "Necesito un hacha"

    [Header("Mensajes")]
    [SerializeField] private float messageDuration = 2.5f;

    private Coroutine messageCoroutine;
    private string currentPrompt = "";
    private bool messageVisible;

    private void Awake()
    {
        if (promptText != null) promptText.gameObject.SetActive(false);
        if (messageText != null) messageText.gameObject.SetActive(false);
    }

    public void ShowPrompt(string text)
    {
        currentPrompt = text ?? "";
        RefreshPrompt();
    }

    public void ShowMessage(string text)
    {
        if (messageText == null) return;

        if (messageCoroutine != null) StopCoroutine(messageCoroutine);
        messageCoroutine = StartCoroutine(MessageRoutine(text));
    }

    private IEnumerator MessageRoutine(string text)
    {
        messageText.text = text;
        messageText.gameObject.SetActive(true);
        messageVisible = true;
        RefreshPrompt(); 

        yield return new WaitForSecondsRealtime(messageDuration);

        messageText.gameObject.SetActive(false);
        messageVisible = false;
        messageCoroutine = null;
        RefreshPrompt(); 
    }

    private void RefreshPrompt()
    {
        if (promptText == null) return;

        bool visible = !messageVisible && !string.IsNullOrEmpty(currentPrompt);
        promptText.gameObject.SetActive(visible);
        if (visible) promptText.text = currentPrompt;
    }
}