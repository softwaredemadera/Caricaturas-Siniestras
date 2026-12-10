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

    // Inicia el cambio de panel y evita que se ejecuten dos transiciones a la vez
    public void ShowPanel(GameObject[] panels, GameObject panelToShow, Action onPanelChanged = null)
    {
        // Si ya hay una transición en curso, la detiene
        if (transition != null)
            StopCoroutine(transition);

        // Inicia la transición y guarda su referencia
        transition = StartCoroutine(ShowPanelRoutine(panels, panelToShow, onPanelChanged));
    }

    // Cambia los paneles y aplica el efecto de fundido de entrada
    private IEnumerator ShowPanelRoutine(GameObject[] panels, GameObject panelToShow, Action onPanelChanged)
    {
        // Espera un instante antes de cambiar de panel
        yield return new WaitForSecondsRealtime(clickDelay);

        // Quita la selección actual del EventSystem, si existe
        EventSystem.current?.SetSelectedGameObject(null);

        // Activa únicamente el panel elegido
        foreach (GameObject panel in panels)
            panel.SetActive(panel == panelToShow);

        // Ejecuta la acción opcional para avisar que los paneles ya cambiaron
        onPanelChanged?.Invoke();

        // Obtiene el CanvasGroup del panel para controlar su transparencia
        CanvasGroup group = panelToShow.GetComponent<CanvasGroup>();

        // Empieza con el panel totalmente transparente
        group.alpha = 0f;

        // Lleva la cuenta del tiempo transcurrido durante el fundido
        float elapsedTime = 0f;

        // Repite hasta completar la duración del fundido
        while (elapsedTime < fadeDuration)
        {
            // Suma el tiempo transcurrido desde el último fotograma
            // Se usa tiempo no escalado para que funcione también durante la pausa
            elapsedTime += Time.unscaledDeltaTime;

            // Convierte el tiempo transcurrido en un progreso entre 0 y 1
            float progress = Mathf.Clamp01(elapsedTime / fadeDuration);

            // Evalúa la curva para determinar la transparencia de este fotograma
            group.alpha = Mathf.Clamp01(fadeCurve.Evaluate(progress));

            // Espera al siguiente fotograma para continuar el fundido
            yield return null;
        }

        // Asegura que el panel termine completamente visible
        group.alpha = 1f;

        // Indica que la transición terminó
        transition = null;
    }
}
