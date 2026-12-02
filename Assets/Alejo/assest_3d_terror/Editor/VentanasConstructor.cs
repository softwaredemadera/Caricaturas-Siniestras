using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menú: Caricaturas Siniestras / Funeraria / Colocar ventanas
/// Pone las ventanas con cortinas en los 22 vanos de Mapa_caricaturas usando
/// Datos/ventanas_funeraria.json (medido de los muros de la escena).
/// Repetible y con Ctrl+Z.
/// </summary>
public static class VentanasConstructor
{
    const string BASE = "Assets/Alejo/assest_3d_terror";
    const string JSON = BASE + "/Datos/ventanas_funeraria.json";
    const string RAIZ = "Ventanas_Funeraria";

    [Serializable] class Ventana { public int piso; public string asset; public float x, y, z, yaw, anchoVano, altoVano, alturaSobrePiso; }
    [Serializable] class Datos { public Ventana[] ventanas; }

    [MenuItem("Caricaturas Siniestras/Funeraria/Colocar ventanas")]
    public static void Colocar()
    {
        if (!File.Exists(JSON)) { EditorUtility.DisplayDialog("Ventanas", "No encuentro " + JSON, "OK"); return; }
        var datos = JsonUtility.FromJson<Datos>(File.ReadAllText(JSON));
        if (datos == null || datos.ventanas == null || datos.ventanas.Length == 0) return;

        // Si faltan prefabs de ventanas, crearlos primero.
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BASE + "/Prefabs/" + datos.ventanas[0].asset + ".prefab") == null)
            TerrorAssetsSetup.CrearPrefabs();

        Undo.SetCurrentGroupName("Colocar ventanas");
        int grupo = Undo.GetCurrentGroup();
        var escena = EditorSceneManager.GetActiveScene();

        foreach (var go in escena.GetRootGameObjects())
            if (go.name == RAIZ) Undo.DestroyObjectImmediate(go);
        var raiz = new GameObject(RAIZ);
        Undo.RegisterCreatedObjectUndo(raiz, RAIZ);

        var pisos = new Dictionary<int, Transform>();
        int n = 0; var faltan = new HashSet<string>();
        foreach (var v in datos.ventanas)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BASE + "/Prefabs/" + v.asset + ".prefab");
            if (prefab == null) { faltan.Add(v.asset); continue; }
            if (!pisos.TryGetValue(v.piso, out var padre))
            {
                padre = new GameObject("Piso_" + v.piso).transform;
                padre.SetParent(raiz.transform, false);
                pisos[v.piso] = padre;
            }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
            inst.transform.SetParent(padre, false);
            inst.transform.SetPositionAndRotation(new Vector3(v.x, v.y, v.z), Quaternion.Euler(0f, v.yaw, 0f));
            n++;
        }
        GameObjectUtility.SetStaticEditorFlags(raiz, StaticEditorFlags.BatchingStatic);

        // Aviso: decoración que quedó delante de una ventana (cuadros, plantas, apliques...).
        var choques = new List<string>();
        var deco = GameObject.Find("Decoracion_Funeraria");
        if (deco)
        {
            var ventanas = raiz.GetComponentsInChildren<MeshRenderer>();
            foreach (var r in deco.GetComponentsInChildren<MeshRenderer>())
                foreach (var w in ventanas)
                {
                    var b = w.bounds; b.Expand(-0.15f);
                    if (b.Intersects(r.bounds)) { choques.Add(r.transform.root == r.transform ? r.name : r.transform.parent.name + "/" + r.name); break; }
                }
        }

        EditorSceneManager.MarkSceneDirty(escena);
        Undo.CollapseUndoOperations(grupo);
        Selection.activeGameObject = raiz;

        string msg = n + " ventanas colocadas en '" + RAIZ + "'.";
        if (faltan.Count > 0) msg += "\nFaltan prefabs: " + string.Join(", ", faltan) + " (usa 'Crear prefabs funeraria').";
        if (choques.Count > 0) msg += "\n\nDecoración que choca con una ventana (muévela un poco):\n- " + string.Join("\n- ", choques);
        Debug.Log("[Ventanas] " + msg);
        EditorUtility.DisplayDialog("Ventanas", msg + "\n\nGuarda la escena (Ctrl+S).", "OK");
    }

    [MenuItem("Caricaturas Siniestras/Funeraria/Quitar ventanas")]
    public static void Quitar()
    {
        var escena = EditorSceneManager.GetActiveScene();
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == RAIZ) Undo.DestroyObjectImmediate(go);
        EditorSceneManager.MarkSceneDirty(escena);
    }
}
