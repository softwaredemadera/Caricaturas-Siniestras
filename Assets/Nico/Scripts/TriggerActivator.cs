using System;
using System.Collections.Generic;
using UnityEngine;
[RequireComponent(typeof(Collider))]
public class TriggerActivator : MonoBehaviour
{
    public enum ActionType
    {
        Appear,     // SetActive(true)
        Disappear,  // SetActive(false)
        Toggle      // invierte el estado actual
    }

    [Serializable]
    public class TargetAction
    {
        public GameObject target;
        public ActionType action = ActionType.Appear;
    }

    [Header("Objetos a afectar")]
    [SerializeField] private List<TargetAction> targets = new List<TargetAction>();

    [Header("Comportamiento")]
    [Tooltip("Activado: se dispara cada vez que el jugador entra. Desactivado: solo la primera vez.")]
    [SerializeField] private bool canTriggerMultipleTimes = false;

    [Header("Gizmo")]
    [SerializeField] private Color gizmoColor = new Color(1f, 0.8f, 0f, 0.35f);

    private bool alreadyTriggered;

    // Se ejecuta al agregar el componente: deja el collider listo como trigger
    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        // Solo el jugador activa la zona
        if (other.GetComponent<CharacterController>() == null) return;

        if (!canTriggerMultipleTimes && alreadyTriggered) return;

        alreadyTriggered = true;
        Execute();
    }

    private void Execute()
    {
        foreach (TargetAction item in targets)
        {
            if (item.target == null) continue;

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
            }
        }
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
