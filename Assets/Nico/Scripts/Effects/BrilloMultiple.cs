using System.Collections.Generic;
using UnityEngine;

public class BrilloMultiple : MonoBehaviour
{
    [SerializeField] private Color colorBrillo = Color.yellow;
    [SerializeField] private float velocidad = 3f;

    private class Dato
    {
        public Material material;
        public int propiedad;
        public Color original;
    }

    private readonly List<Dato> datos = new List<Dato>();

    void Awake()
    {
        foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material m in r.materials)
            {
                Debug.Log($"{r.name} | {m.name} | {m.shader.name}", r);

                string nombre = m.HasProperty("_BaseColor") ? "_BaseColor"
                              : m.HasProperty("_Color") ? "_Color"
                              : null;
                if (nombre == null) continue;

                int id = Shader.PropertyToID(nombre);
                datos.Add(new Dato { material = m, propiedad = id, original = m.GetColor(id) });
            }
        }
    }

    void Update()
    {
        float pulso = (Mathf.Sin(Time.time * velocidad) + 1f) / 2f;

        foreach (Dato d in datos)
            d.material.SetColor(d.propiedad, Color.Lerp(d.original, colorBrillo, pulso));
    }

    void OnDisable()
    {
        foreach (Dato d in datos)
            d.material.SetColor(d.propiedad, d.original);
    }
}