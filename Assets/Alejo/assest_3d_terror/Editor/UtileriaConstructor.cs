using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menú: Caricaturas Siniestras / Funeraria / Colocar utilería y efectos
/// Reparte por los 4 pisos de Mapa_caricaturas todo lo nuevo:
///   · utilería de piso (lápices, bolígrafos, hojas, papeles, libro, vela, taza, flores) según el tipo de cuarto,
///   · telarañas en esquinas reales del techo (y algunas planas en diagonal),
///   · efectos: neblina baja, viento en pasillos, humo de hornos y del horno-caldero, chispas, tinta que gotea y fuego.
/// Lee Datos/utileria_funeraria.json (medido de los cuartos, muebles y muros de la escena).
/// Repetible (borra la tanda anterior) y con Ctrl+Z.
/// </summary>
public static class UtileriaConstructor
{
    const string BASE = "Assets/Alejo/assest_3d_terror";
    const string JSON = BASE + "/Datos/utileria_funeraria.json";
    const string VFX = BASE + "/VFX/Prefabs";
    const string RAIZ = "Utileria_y_Efectos";

    [Serializable] class Item { public int piso; public string zona, tipo, asset; public float x, y, z, yaw, escala; }
    [Serializable] class Datos { public Item[] items; }

    static readonly Dictionary<int, string> NombrePiso = new Dictionary<int, string> {
        { 1, "Piso1_Crematorio" }, { 2, "Piso2_Velacion" }, { 3, "Piso3_Taller" }, { 4, "Piso4_Oficinas" } };

    [MenuItem("Caricaturas Siniestras/Funeraria/Colocar utilería y efectos")]
    public static void Colocar()
    {
        if (!File.Exists(JSON)) { EditorUtility.DisplayDialog("Utilería", "No encuentro " + JSON, "OK"); return; }
        var datos = JsonUtility.FromJson<Datos>(File.ReadAllText(JSON));
        if (datos == null || datos.items == null || datos.items.Length == 0) return;

        // Si faltan los prefabs nuevos, crearlos primero.
        if (AssetDatabase.LoadAssetAtPath<GameObject>(BASE + "/Prefabs/P_30_Telarana_Plana.prefab") == null)
            TerrorAssetsSetup.CrearPrefabs();
        if (AssetDatabase.LoadAssetAtPath<GameObject>(VFX + "/VFX_Neblina.prefab") == null)
            VFXConstructor.Crear();

        Undo.SetCurrentGroupName("Colocar utilería y efectos");
        int grupo = Undo.GetCurrentGroup();
        var escena = EditorSceneManager.GetActiveScene();
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == RAIZ) Undo.DestroyObjectImmediate(go);
        var raiz = new GameObject(RAIZ);
        Undo.RegisterCreatedObjectUndo(raiz, RAIZ);

        var padres = new Dictionary<string, Transform>();
        Transform Padre(int piso, string grupoNombre, string zona)
        {
            string k1 = piso + "/" + grupoNombre, k2 = k1 + "/" + zona;
            if (!padres.TryGetValue(k1, out var p1))
            {
                string kp = piso.ToString();
                if (!padres.TryGetValue(kp, out var pp))
                {
                    pp = new GameObject(NombrePiso.TryGetValue(piso, out var np) ? np : "Piso_" + piso).transform;
                    pp.SetParent(raiz.transform, false); padres[kp] = pp;
                }
                p1 = new GameObject(grupoNombre).transform; p1.SetParent(pp, false); padres[k1] = p1;
            }
            if (!padres.TryGetValue(k2, out var p2))
            {
                p2 = new GameObject(zona).transform; p2.SetParent(p1, false); padres[k2] = p2;
            }
            return p2;
        }

        var rnd = new System.Random(1313);
        int nProps = 0, nVfx = 0; var faltan = new HashSet<string>();
        foreach (var it in datos.items)
        {
            bool vfx = it.tipo == "vfx";
            string ruta = vfx ? VFX + "/" + it.asset + ".prefab" : BASE + "/Prefabs/" + it.asset + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (prefab == null) { faltan.Add(it.asset); continue; }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, escena);
            inst.transform.SetParent(Padre(it.piso, vfx ? "Efectos" : "Utileria", it.zona), false);
            inst.transform.SetPositionAndRotation(new Vector3(it.x, it.y, it.z), Quaternion.Euler(0f, it.yaw, 0f));
            inst.transform.localScale = Vector3.one * (it.escala > 0f ? it.escala : 1f);

            if (vfx)
            {
                // La tinta es de un solo golpe: aquí se repite cada pocos segundos, cada mancha a su ritmo.
                if (it.asset == "VFX_Tinta")
                {
                    var ps = inst.GetComponent<ParticleSystem>();
                    if (ps)
                    {
                        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                        var main = ps.main;
                        main.loop = true;
                        main.duration = 3.5f + (float)rnd.NextDouble() * 3f;
                        main.startDelay = (float)rnd.NextDouble() * 3f;
                    }
                }
                nVfx++;
            }
            else nProps++;
        }
        // La utilería es estática (se agrupa al dibujar); los efectos no.
        foreach (Transform piso in raiz.transform)
        {
            var u = piso.Find("Utileria");
            if (u) foreach (var t in u.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) | StaticEditorFlags.BatchingStatic);
        }

        EditorSceneManager.MarkSceneDirty(escena);
        Undo.CollapseUndoOperations(grupo);
        Selection.activeGameObject = raiz;

        string msg = nProps + " objetos de utilería y telarañas y " + nVfx + " efectos colocados en '" + RAIZ + "', por piso y cuarto.";
        if (faltan.Count > 0) msg += "\n\nNo encontré estos prefabs: " + string.Join(", ", faltan);
        msg += "\n\nGuarda la escena (Ctrl+S). Para quitarlo todo: Caricaturas Siniestras > Funeraria > Quitar utilería y efectos.";
        Debug.Log("[Funeraria] " + msg);
        EditorUtility.DisplayDialog("Utilería y efectos", msg, "OK");
    }

    [MenuItem("Caricaturas Siniestras/Funeraria/Quitar utilería y efectos")]
    public static void Quitar()
    {
        var escena = EditorSceneManager.GetActiveScene();
        foreach (var go in escena.GetRootGameObjects())
            if (go.name == RAIZ) { Undo.DestroyObjectImmediate(go); EditorSceneManager.MarkSceneDirty(escena); }
    }
}
