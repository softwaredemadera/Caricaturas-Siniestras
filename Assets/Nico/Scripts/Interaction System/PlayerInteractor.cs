using UnityEngine;
using UnityEngine.InputSystem;

// Va en el Player. Lanza un rayo desde la cámara y detecta el Interactable al que miras
[RequireComponent(typeof(PlayerInventory))]
public class PlayerInteractor : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private Transform cameraPivot;

    [Header("Detección")]
    [SerializeField] private float range = 2.5f;
    [SerializeField] private LayerMask interactMask = ~0;

    private PlayerInventory inventory;
    private InteractionUI ui;
    private Interactable current;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        ui = FindFirstObjectByType<InteractionUI>();

        if (cameraPivot == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraPivot = cam.transform;
        }
    }

    private void Update()
    {
        // En pausa o en diálogo no se interactúa
        if (Time.timeScale <= 0f || DialogueController.IsOpen)
        {
            SetCurrent(null);
            return;
        }

        SetCurrent(FindInteractable());

        if (current != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            current.Interact(inventory, ui);
    }

    private Interactable FindInteractable()
    {
        if (cameraPivot == null) return null;

        Ray ray = new Ray(cameraPivot.position, cameraPivot.forward);
        if (!Physics.Raycast(ray, out RaycastHit hit, range, interactMask, QueryTriggerInteraction.Ignore))
            return null;

        Interactable found = hit.collider.GetComponentInParent<Interactable>();
        return (found != null && found.CanBeUsed) ? found : null;
    }

    private void SetCurrent(Interactable next)
    {
        if (next == current) return;

        current = next;
        if (ui != null) ui.ShowPrompt(current != null ? "E para " + current.Prompt : null);
    }

    private void OnDisable()
    {
        if (ui != null) ui.ShowPrompt(null);
    }
}
