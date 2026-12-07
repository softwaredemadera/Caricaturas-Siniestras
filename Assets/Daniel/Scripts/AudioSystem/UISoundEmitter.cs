using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AudioSystem
{
    public class UISoundEmitter : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [Header("Sonidos Automáticos del Elemento UI")]
        [Tooltip("Sonido al hacer clic en este botón o elemento.")]
        [SerializeField] private SoundEventSO clickSound;

        [Tooltip("Opcional: Sonido al pasar el cursor por encima (Hover).")]
        [SerializeField] private SoundEventSO hoverSound;

        [Header("Opciones")]
        [Tooltip("Si tiene un componente Button y está desactivado (interactable = false), no reproduce sonidos.")]
        [SerializeField] private bool ignoreWhenButtonNotInteractable = true;

        private Button cachedButton;

        private void Awake()
        {
            cachedButton = GetComponent<Button>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (!CanPlayUI())
            {
                return;
            }

            PlayUISound(clickSound);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!CanPlayUI())
            {
                return;
            }

            PlayUISound(hoverSound);
        }

        // Método público por si quieres llamarlo manualmente desde OnClick() u otro UnityEvent
        public void PlayUISound(SoundEventSO soundEvent)
        {
            if (soundEvent == null || AudioManager.Instance == null)
            {
                return;
            }

            AudioManager.Instance.Play2D(soundEvent);
        }

        private bool CanPlayUI()
        {
            if (ignoreWhenButtonNotInteractable && cachedButton != null && !cachedButton.interactable)
            {
                return false;
            }

            return true;
        }
    }
}