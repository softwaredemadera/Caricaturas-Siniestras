using UnityEngine;
using UnityEngine.Events;

// Va en cualquier objeto con Collider que el jugador pueda usar (puerta, tablones, ascensor, un hacha...)
public class Interactable : MonoBehaviour
{
    [Header("Texto")]
    [Tooltip("Sale como 'E - <texto>' al mirar el objeto")]
    [SerializeField] private string prompt = "Interactuar";
    [Tooltip("Mensaje si falta el objeto requerido")]
    [SerializeField] private string lockedMessage = "No puedo hacer eso todavía";

    [Header("Condición")]
    [Tooltip("Nombre del objeto que se necesita (ej: hacha). Vacío = sin condición")]
    [SerializeField] private string requiredItem = "";
    [Tooltip("Si se gasta el objeto requerido al completar la interacción (ej: una llave de un solo uso)")]
    [SerializeField] private bool consumeItem = false;

    [Header("Recompensa")]
    [Tooltip("Objeto que se agrega al inventario al completar (para recoger un hacha o una llave)")]
    [SerializeField] private string giveItem = "";

    [Header("Comportamiento")]
    [Tooltip("Activado: solo se puede completar una vez")]
    [SerializeField] private bool singleUse = true;
    [Tooltip("Cuántas veces hay que interactuar para completar. 1 = comportamiento normal")]
    [SerializeField, Min(1)] private int requiredInteractions = 1;
    [Tooltip("Segundos de espera entre una interacción y la siguiente. 0 = sin espera")]
    [SerializeField, Min(0f)] private float interactionCooldown = 0f;

    [Header("Pasos intermedios")]
    [Tooltip("Element 0 = 1ra interacción, Element 1 = 2da, etc. La última ejecuta onInteract")]
    public UnityEvent[] stepEvents;

    [Header("Qué pasa al interactuar")]
    public UnityEvent onInteract;

    public UnityEvent onMissteract;

    private bool used;
    private int currentInteractions;
    private float nextAllowedTime;

    public bool CanBeUsed => !(singleUse && used);
    public string Prompt => prompt;

    public void Interact(PlayerInventory inventory, InteractionUI ui)
    {
        if (!CanBeUsed) return;

        // Todavía en espera: ignora la pulsación
        if (Time.time < nextAllowedTime) return;

        // Falta el objeto requerido: mensaje y ejecuta al evento de error
        if (!string.IsNullOrEmpty(requiredItem) && !inventory.Has(requiredItem))
        {
            if (ui != null) ui.ShowMessage(lockedMessage);
            onMissteract.Invoke();
            return;
        }

        currentInteractions++;
        nextAllowedTime = Time.time + interactionCooldown;

        // Paso intermedio: ejecuta su evento y no completa todavía
        if (currentInteractions < requiredInteractions)
        {
            int step = currentInteractions - 1;
            if (stepEvents != null && step < stepEvents.Length)
                stepEvents[step]?.Invoke();
            return;
        }

        // Interacción completa
        if (consumeItem && !string.IsNullOrEmpty(requiredItem))
            inventory.Remove(requiredItem);

        if (!string.IsNullOrEmpty(giveItem))
        {
            inventory.Add(giveItem);
            if (ui != null) ui.ShowMessage("Obtuviste: " + giveItem);
        }

        used = true;
        currentInteractions = 0; // permite repetir los pasos si singleUse está desactivado
        onInteract.Invoke();
    }
}