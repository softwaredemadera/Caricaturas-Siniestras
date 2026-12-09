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
    [Tooltip("Si se gasta el objeto requerido al usarlo (ej: una llave de un solo uso)")]
    [SerializeField] private bool consumeItem = false;

    [Header("Recompensa")]
    [Tooltip("Objeto que se agrega al inventario al interactuar (para recoger un hacha o una llave)")]
    [SerializeField] private string giveItem = "";

    [Header("Comportamiento")]
    [Tooltip("Activado: solo se puede usar una vez")]
    [SerializeField] private bool singleUse = true;

    [Header("Qué pasa al interactuar")]
    public UnityEvent onInteract;

    public UnityEvent onMissteract;

    private bool used;

    public bool CanBeUsed => !(singleUse && used);
    public string Prompt => prompt;

    public void Interact(PlayerInventory inventory, InteractionUI ui)
    {
        if (!CanBeUsed) return;

        // Falta el objeto requerido: mensaje y ejecuta al evento de error
        if (!string.IsNullOrEmpty(requiredItem) && !inventory.Has(requiredItem))
        {
            if (ui != null) ui.ShowMessage(lockedMessage);
            onMissteract.Invoke();
            return;
        }

        if (consumeItem && !string.IsNullOrEmpty(requiredItem))
            inventory.Remove(requiredItem);

        if (!string.IsNullOrEmpty(giveItem))
        {
            inventory.Add(giveItem);
            if (ui != null) ui.ShowMessage("Obtuviste: " + giveItem);
        }

        used = true;
        onInteract.Invoke();
    }
}
