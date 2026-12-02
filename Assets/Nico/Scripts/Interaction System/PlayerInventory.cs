using System.Collections.Generic;
using UnityEngine;

// Va en el Player. Guarda los objetos por nombre (ej: "hacha", "llave")
public class PlayerInventory : MonoBehaviour
{
    private readonly HashSet<string> items = new HashSet<string>();

    public bool Has(string itemName) => items.Contains(itemName);

    public void Add(string itemName)
    {
        if (!string.IsNullOrEmpty(itemName)) items.Add(itemName);
    }

    public void Remove(string itemName) => items.Remove(itemName);
}
