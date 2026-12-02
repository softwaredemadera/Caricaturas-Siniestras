using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menú: Caricaturas Siniestras / Elevador / Configurar elevador
/// Arma el elevador de la escena abierta para que funcione entre los 4 pisos:
///   - Colisiones de la cabina (suelo, techo, paredes, fondo, umbral y puertas).
///   - Rigidbody cinemático para que la cabina se mueva bien con la física.
///   - ControlElevador con la altura de cada piso.
///   - Por cada piso: zona de llamada (tecla E) y barrera invisible para no caer al hueco.
/// Se puede volver a ejecutar sin duplicar nada (Ctrl+Z lo deshace).
/// </summary>
public static class ElevadorConstructor
{
    const string NOMBRE_CABINA = "elevador";
    const string NOMBRE_COLISIONES = "Colisiones_Cabina";
    const string NOMBRE_PARADAS = "Elevador_Paradas";

    // Suelo de cada piso medido en Mapa_caricaturas (Y del lado de arriba de cada losa).
    static readonly float[] ALTURA_PISOS = { -25.25f, -16.75f, -8.75f, 0.25f };

    // La cabina se mete un poco en el hueco para que las losas de los pisos 2-4 no la atraviesen.
    const float Z_CABINA_DENTRO_DEL_HUECO = -5.50f;
    const float Z_CABINA_ORIGINAL = -4.883f;

    [MenuItem("Caricaturas Siniestras/Elevador/Configurar elevador")]
    public static void Configurar()
    {
        var cabina = BuscarEnEscena(NOMBRE_CABINA);
        if (cabina == null)
        {
            EditorUtility.DisplayDialog("Elevador", "No encontré un objeto llamado 'elevador' en la escena abierta.\nAbre Mapa_caricaturas y vuelve a intentarlo.", "OK");
            return;
        }

        Undo.SetCurrentGroupName("Configurar elevador");
        int grupo = Undo.GetCurrentGroup();
        var t = cabina.transform;
        var log = new List<string>();

        // 1) Meter la cabina dentro del hueco (solo si sigue en su posición original).
        if (Mathf.Abs(t.position.z - Z_CABINA_ORIGINAL) < 0.05f)
        {
            Undo.RecordObject(t, "Mover cabina");
            t.position = new Vector3(t.position.x, t.position.y, Z_CABINA_DENTRO_DEL_HUECO);
            log.Add("Cabina movida al fondo del hueco (z " + Z_CABINA_ORIGINAL + " → " + Z_CABINA_DENTRO_DEL_HUECO + ")");
        }

        // 2) Rigidbody cinemático.
        var rb = cabina.GetComponent<Rigidbody>();
        if (rb == null) rb = Undo.AddComponent<Rigidbody>(cabina);
        Undo.RecordObject(rb, "Rigidbody");
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.None;
        rb.collisionDetectionMode = CollisionDetectionMode.Discrete;

        // 3) Colisiones de la cabina en espacio local.
        var mf = cabina.GetComponent<MeshFilter>();
        Bounds mb = (mf && mf.sharedMesh) ? mf.sharedMesh.bounds
                                          : new Bounds(new Vector3(0.156f, 0, 0), new Vector3(2.2f, 2.2f, 2.5f));
        const float g = 0.075f; // grosor de paredes/suelo del modelo

        var puertas = new List<Transform>();
        foreach (var n in new[] { "Cube.002", "Cube.003" })
        {
            var p = t.Find(n);
            if (p) puertas.Add(p);
        }
        float frenteY = mb.min.y - 0.25f;
        foreach (var p in puertas) frenteY = Mathf.Min(frenteY, p.localPosition.y - 0.04f);

        var viejo = t.Find(NOMBRE_COLISIONES);
        if (viejo) Undo.DestroyObjectImmediate(viejo.gameObject);
        var col = new GameObject(NOMBRE_COLISIONES);
        Undo.RegisterCreatedObjectUndo(col, "Colisiones");
        col.transform.SetParent(t, false);
        col.layer = cabina.layer;

        float largoY = mb.max.y - frenteY;
        float centroY = (mb.max.y + frenteY) * 0.5f;
        Caja(col, "Suelo",      new Vector3(mb.center.x, centroY, mb.min.z + g * 0.5f), new Vector3(mb.size.x, largoY, g));
        Caja(col, "Techo",      new Vector3(mb.center.x, centroY, mb.max.z - g * 0.5f), new Vector3(mb.size.x, largoY, g));
        Caja(col, "Pared_Izq",  new Vector3(mb.min.x + g * 0.5f, centroY, mb.center.z), new Vector3(g, largoY, mb.size.z));
        Caja(col, "Pared_Der",  new Vector3(mb.max.x - g * 0.5f, centroY, mb.center.z), new Vector3(g, largoY, mb.size.z));
        Caja(col, "Fondo",      new Vector3(mb.center.x, mb.max.y + 0.03f, mb.center.z), new Vector3(mb.size.x, 0.06f, mb.size.z));
        // Umbral: tapa la ranura entre la losa del piso y la puerta.
        Caja(col, "Umbral",     new Vector3(mb.center.x, frenteY - 0.19f, mb.min.z + g * 0.5f), new Vector3(mb.size.x - 2 * g, 0.38f, g));

        foreach (var p in puertas)
        {
            if (p.GetComponent<Collider>() == null) Undo.AddComponent<BoxCollider>(p.gameObject);
        }
        log.Add("Colisiones de cabina: suelo, techo, 2 paredes, fondo, umbral y " + puertas.Count + " puertas");

        // 4) ControlElevador.
        var ctrl = cabina.GetComponent<ControlElevador>();
        if (ctrl == null) ctrl = Undo.AddComponent<ControlElevador>(cabina);
        Undo.RecordObject(ctrl, "ControlElevador");
        ctrl.alturaPisos = new List<float>(ALTURA_PISOS);
        ctrl.pisoInicial = 0;
        ctrl.animatorPuertas = cabina.GetComponent<Animator>();
        ctrl.sensorPuertas = cabina.GetComponentInChildren<ControlAscensor>(true);
        ctrl.interiorLocal = new Bounds(
            new Vector3(mb.center.x, centroY, mb.center.z),
            new Vector3(mb.size.x - 2 * g, largoY, mb.size.z + 0.1f));

        // 5) Paradas por piso (zona de llamada + barrera).
        Physics.SyncTransforms();
        Bounds b = LimitesMundo(cabina);
        float altoCabina = b.size.y;
        float frenteZ = b.max.z;

        var paradasViejas = BuscarEnEscena(NOMBRE_PARADAS);
        if (paradasViejas) Undo.DestroyObjectImmediate(paradasViejas);
        var paradas = new GameObject(NOMBRE_PARADAS);
        Undo.RegisterCreatedObjectUndo(paradas, "Paradas");
        SceneManagerMover(paradas, cabina);

        ctrl.barreras = new List<Collider>();
        for (int i = 0; i < ALTURA_PISOS.Length; i++)
        {
            float y = ALTURA_PISOS[i];
            var parada = new GameObject("Parada_Piso_" + (i + 1));
            Undo.RegisterCreatedObjectUndo(parada, "Parada");
            parada.transform.SetParent(paradas.transform, false);
            parada.transform.position = new Vector3(b.center.x, y + 1.25f, frenteZ + 1.1f);

            var zona = parada.AddComponent<BoxCollider>();
            zona.isTrigger = true;
            zona.size = new Vector3(b.size.x, 2.5f, 2.0f);
            var llamador = parada.AddComponent<LlamadorElevador>();
            llamador.elevador = ctrl;
            llamador.piso = i;

            var barrera = new GameObject("Barrera");
            Undo.RegisterCreatedObjectUndo(barrera, "Barrera");
            barrera.transform.SetParent(parada.transform, false);
            barrera.transform.position = new Vector3(b.center.x, y + altoCabina * 0.5f, frenteZ + 0.06f);
            var bc = barrera.AddComponent<BoxCollider>();
            bc.size = new Vector3(b.size.x + 0.1f, altoCabina, 0.1f);
            ctrl.barreras.Add(bc);
        }
        log.Add("Paradas creadas: " + ALTURA_PISOS.Length + " (zona de llamada + barrera)");

        EditorUtility.SetDirty(ctrl);
        EditorSceneManager.MarkSceneDirty(cabina.scene);
        Undo.CollapseUndoOperations(grupo);
        Selection.activeGameObject = cabina;

        // Avisos útiles.
        if (!TagExiste("Player")) log.Add("OJO: no existe el tag 'Player'. El jugador debe tener ese tag.");
        Debug.Log("[Elevador] Listo:\n - " + string.Join("\n - ", log) +
                  "\nPruébalo: Play → entra a la cabina → teclas 1-4. En el rellano: E para llamarlo.");
        EditorUtility.DisplayDialog("Elevador", "Elevador configurado.\n\n- " + string.Join("\n- ", log) +
            "\n\nEn juego: E llama el elevador, 1-4 elige piso.\nGuarda la escena (Ctrl+S).", "OK");
    }

    [MenuItem("Caricaturas Siniestras/Elevador/Quitar configuración")]
    public static void Quitar()
    {
        var cabina = BuscarEnEscena(NOMBRE_CABINA);
        Undo.SetCurrentGroupName("Quitar elevador");
        if (cabina)
        {
            var c = cabina.transform.Find(NOMBRE_COLISIONES);
            if (c) Undo.DestroyObjectImmediate(c.gameObject);
            var ctrl = cabina.GetComponent<ControlElevador>();
            if (ctrl) Undo.DestroyObjectImmediate(ctrl);
            var rb = cabina.GetComponent<Rigidbody>();
            if (rb) Undo.DestroyObjectImmediate(rb);
            foreach (var n in new[] { "Cube.002", "Cube.003" })
            {
                var p = cabina.transform.Find(n);
                var bc = p ? p.GetComponent<BoxCollider>() : null;
                if (bc) Undo.DestroyObjectImmediate(bc);
            }
            if (Mathf.Abs(cabina.transform.position.z - Z_CABINA_DENTRO_DEL_HUECO) < 0.05f)
            {
                Undo.RecordObject(cabina.transform, "Mover cabina");
                var p = cabina.transform.position;
                cabina.transform.position = new Vector3(p.x, p.y, Z_CABINA_ORIGINAL);
            }
            EditorSceneManager.MarkSceneDirty(cabina.scene);
        }
        var paradas = BuscarEnEscena(NOMBRE_PARADAS);
        if (paradas) Undo.DestroyObjectImmediate(paradas);
        Debug.Log("[Elevador] Configuración quitada.");
    }

    // ---------- utilidades ----------

    static void Caja(GameObject go, string nombre, Vector3 centro, Vector3 tam)
    {
        var hijo = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(hijo, nombre);
        hijo.transform.SetParent(go.transform, false);
        hijo.layer = go.layer;
        var bc = hijo.AddComponent<BoxCollider>();
        bc.center = centro;
        bc.size = new Vector3(Mathf.Abs(tam.x), Mathf.Abs(tam.y), Mathf.Abs(tam.z));
    }

    static Bounds LimitesMundo(GameObject go)
    {
        var rs = go.GetComponentsInChildren<MeshRenderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one * 2.6f);
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject BuscarEnEscena(string nombre)
    {
        var escena = EditorSceneManager.GetActiveScene();
        foreach (var raiz in escena.GetRootGameObjects())
        {
            if (raiz.name == nombre) return raiz;
            foreach (var tr in raiz.GetComponentsInChildren<Transform>(true))
                if (tr.name == nombre) return tr.gameObject;
        }
        return null;
    }

    static void SceneManagerMover(GameObject go, GameObject referencia)
    {
        if (go.scene != referencia.scene)
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, referencia.scene);
    }

    static bool TagExiste(string tag)
    {
        foreach (var t in UnityEditorInternal.InternalEditorUtility.tags) if (t == tag) return true;
        return false;
    }
}
