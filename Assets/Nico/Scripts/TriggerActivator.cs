using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


[RequireComponent(typeof(Collider))]
public class TriggerActivator : MonoBehaviour
{
    public enum ActionType
    {
        Appear,     // SetActive(true)
        Disappear,  // SetActive(false)
        Toggle,     // invierte el estado actual
        Dialogue,    // activa el objeto, pausa y reproduce las líneas (dejar al final)
        Move,       // mueve el objeto a la posición indicada
        PlaySound,  // reproduce un sonido
        LookAt // Mira hacia el objeto durante un tiempo
    }

    [Serializable]
    public class TargetAction
    {
        public GameObject target;
        public ActionType action = ActionType.Appear;

        [Tooltip("Se usa con Dialogue, o con Move para un diálogo al terminar el movimiento")]
        [TextArea(2, 5)]
        public List<string> dialogueLines = new List<string>();

        [Tooltip("Solo con Move: punto de destino. Si se asigna, se ignoran Move Offset y Use Object Axes")]
        public Transform movePoint;

        [Tooltip("Solo con Move y sin Move Point: cuánto se mueve en cada eje (X, Y, Z) desde donde está")]
        public Vector3 moveOffset = Vector3.zero;

        [Tooltip("Solo con Move y sin Move Point: activado = los ejes son los del propio objeto. Desactivado = ejes del mundo")]
        public bool useObjectAxes = false;

        [Tooltip("Move y LookAt: segundos que tarda en completar la acción")]
        public float moveDuration = 2f;

        [Tooltip("Solo con Move: el jugador mira hacia el objeto mientras se mueve")]
        public bool lookAtWhileMoving = false;

        [Tooltip("Move y LookAt: qué tan rápido gira la cámara hacia el objeto")]
        public float lookTurnSpeed = 4f;
    }

    [Header("Objetos a afectar")]
    [SerializeField] private List<TargetAction> targets = new List<TargetAction>();

    [Header("Diálogos")]
    private DialogueController dialogueController;

    [Header("Comportamiento")]
    [Tooltip("Activado: se dispara cada vez que el jugador entra. Desactivado: solo la primera vez.")]
    [SerializeField] private bool canTriggerMultipleTimes = false;

    [Header("Gizmo")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.8f, 0f, 0.35f);

    [Header("Custom Events")]
    public UnityEvent onActivate;

    private bool alreadyTriggered;
    private PlayerController player;

    // Se ejecuta al agregar el componente: deja el collider listo como trigger
    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        if (dialogueController == null)
            dialogueController = FindFirstObjectByType<DialogueController>();
        player = FindFirstObjectByType<PlayerController>();
    }

    private void OnTriggerEnter(Collider other)
    {
        // Solo el jugador activa la zona
        if (other.GetComponent<CharacterController>() == null) return;


        Execute();
    }

    public void Execute()
    {
        if (!canTriggerMultipleTimes && alreadyTriggered) return;

        alreadyTriggered = true;

        foreach (TargetAction item in targets)
        {
            //if (item.target == null) continue;

            switch (item.action)
            {
                case ActionType.Appear:
                    item.target.SetActive(true);
                    break;
                case ActionType.Disappear:
                    item.target.SetActive(false);
                    break;
                case ActionType.Toggle:
                    item.target.SetActive(!item.target.activeSelf);
                    break;
                case ActionType.Dialogue:
                    if (dialogueController != null)
                        dialogueController.StartDialogue(item.dialogueLines);
                    else
                        Debug.LogWarning("No hay un DialogueController en la escena", this);
                    break;
                case ActionType.Move:
                    Vector3 destination = GetMoveDestination(item);

                    StartCoroutine(MoveRoutine(item, destination));
                    if (item.lookAtWhileMoving && player != null)
                        player.LookAtTarget(item.target.transform, item.moveDuration, item.lookTurnSpeed);
                    break;
                case ActionType.PlaySound:
                    item.target.GetComponent<AudioSource>()?.Play();
                    break;
                case ActionType.LookAt:
                    if (player != null && item.target != null)
                    {
                        player.LookAtTarget(
                            item.target.transform,
                            item.moveDuration,
                            item.lookTurnSpeed
                        );
                    }
                    break;
            }
        }
        onActivate?.Invoke();
    }

    // Con referencia: va a la posición del Move Point.
    // Sin referencia: se desplaza las unidades de Move Offset (comportamiento original).
    private Vector3 GetMoveDestination(TargetAction item)
    {
        if (item.movePoint != null)
            return item.movePoint.position;

        Vector3 offset = item.useObjectAxes
            ? item.target.transform.TransformDirection(item.moveOffset)
            : item.moveOffset;

        return item.target.transform.position + offset;
    }

    private IEnumerator MoveRoutine(TargetAction item, Vector3 destination)
    {
        Transform obj = item.target.transform;
        Vector3 start = obj.position;
        float t = 0f;

        while (t < 1f)
        {
            if (obj == null) yield break;

            t += Time.deltaTime / Mathf.Max(item.moveDuration, 0.01f);
            obj.position = Vector3.Lerp(start, destination, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        if (obj != null) obj.position = destination;

        // Diálogo al terminar el movimiento
        if (dialogueController != null && item.dialogueLines.Count > 0)
            dialogueController.StartDialogue(item.dialogueLines);
    }

    // Dibuja la zona en la Scene view para ver dónde está el activador
    private void OnDrawGizmos()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(box.center, box.size);
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
        Gizmos.DrawWireCube(box.center, box.size);
    }
}