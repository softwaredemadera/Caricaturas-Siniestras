using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using System;

public class PanelTransition : MonoBehaviour
{
    [Header("Duración efecto fade")]
    [SerializeField] private float fadeDuration = 0.2f;
    [SerializeField] private float clickDelay = 0.12f;

    [Header("Curva de animación")]
    [SerializeField] private AnimationCurve fadeCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public Coroutine transition;

    // Prevents that there are multiple transitions at the same time
    public void ShowPanel(GameObject[] panels, GameObject panelToShow, Action onPanelChanged = null)
    {
        if (transition != null)
            StopCoroutine(transition);

        transition = StartCoroutine(ShowPanelRoutine(panels, panelToShow, onPanelChanged));
    }

    // Coroutine to handle panel transitions with fade effect
    private IEnumerator ShowPanelRoutine(GameObject[] panels, GameObject panelToShow, Action onPanelChanged)
    {
        // Wait for a short delay
        yield return new WaitForSecondsRealtime(clickDelay);

        // Call event system if there is one
        EventSystem.current?.SetSelectedGameObject(null);

        // Activate the target panel
        foreach (GameObject panel in panels)
            panel.SetActive(panel == panelToShow);

        // Avisa que el panel ya cambio
        onPanelChanged?.Invoke();

        // Get the CanvasGroup component for fade effect
        CanvasGroup group = panelToShow.GetComponent<CanvasGroup>();

        // Panel starts fully transparent for fade-in effect
        group.alpha = 0f;

        // Fade in the panel over the specified duration
        float elapsedTime = 0f;

        // Repeat until the elapsed time reaches the fade duration
        while (elapsedTime < fadeDuration)
        {
            // Increment elapsed time since the last frame
            elapsedTime += Time.unscaledDeltaTime;
            // Transform the fade to a value between 0 and 1 based on elapsed time
            
            float progress = Mathf.Clamp01(elapsedTime / fadeDuration);
            group.alpha = Mathf.Clamp01(fadeCurve.Evaluate(progress));
            // Wait for the next frame to update the fade effect
            yield return null;
        }

        // Ensure the panel is fully visible at the end of the fade
        group.alpha = 1f;

        transition = null;
    }
}
