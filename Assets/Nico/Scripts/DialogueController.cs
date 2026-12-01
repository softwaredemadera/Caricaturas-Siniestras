using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueController : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private TextMeshProUGUI dialogueText;
    private SoundManager soundManager;

    [Header("Escritura")]
    [SerializeField] private float charactersPerSecond = 35f;

    // Otros scripts (como el PlayerController) consultan esto
    public static bool IsOpen { get; private set; }

    private readonly List<string> lines = new List<string>();
    private GameObject dialogueObject;
    private Coroutine typingCoroutine;
    private int currentLine;
    private int openedFrame;
    private float previousTimeScale = 1f;

    private void Awake()
    {
        if (soundManager == null) soundManager = FindFirstObjectByType<SoundManager>();
    }

    public void StartDialogue(GameObject objectToShow, List<string> newLines)
    {
        if (IsOpen || newLines == null || newLines.Count == 0) return;

        IsOpen = true;
        openedFrame = Time.frameCount;
        dialogueObject = objectToShow;

        lines.Clear();
        lines.AddRange(newLines);
        currentLine = 0;

        previousTimeScale = Time.timeScale;
        Time.timeScale = 0f;

        dialogueObject.SetActive(true);
        ShowLine();
    }

    private void Update()
    {
        if (!IsOpen || Time.frameCount == openedFrame) return;
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        if (typingCoroutine != null)
        {
            CompleteLine(); // primer click: muestra la línea completa
            return;
        }

        currentLine++; // siguiente click: pasa a la próxima línea

        if (currentLine < lines.Count) ShowLine();
        else EndDialogue();
    }

    private void ShowLine()
    {
        typingCoroutine = StartCoroutine(TypeLine(lines[currentLine]));
    }

    private IEnumerator TypeLine(string line)
    {
        dialogueText.text = line;
        dialogueText.maxVisibleCharacters = 0;
        dialogueText.ForceMeshUpdate();
        int totalCharacters = dialogueText.textInfo.characterCount;

        if (soundManager != null) soundManager.StartDialogueSound(totalCharacters);

        float visible = 0f;
        while (visible < totalCharacters)
        {
            // unscaled porque el juego está en pausa (timeScale = 0)
            visible += charactersPerSecond * Time.unscaledDeltaTime;
            dialogueText.maxVisibleCharacters = Mathf.Min((int)visible, totalCharacters);
            yield return null;
        }

        CompleteLine();
    }

    private void CompleteLine()
    {
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = null;

        dialogueText.maxVisibleCharacters = int.MaxValue;
        if (soundManager != null) soundManager.StopDialogueSound();
    }

    private void EndDialogue()
    {
        IsOpen = false;
        Time.timeScale = previousTimeScale;
        dialogueText.text = string.Empty;
        if (dialogueObject != null) dialogueObject.SetActive(false);
    }

    // Si se cambia de escena a mitad de un diálogo, no dejar el juego pausado
    private void OnDisable()
    {
        if (!IsOpen) return;

        IsOpen = false;
        typingCoroutine = null;
        Time.timeScale = previousTimeScale;
        if (soundManager != null) soundManager.StopDialogueSound();
    }
}
