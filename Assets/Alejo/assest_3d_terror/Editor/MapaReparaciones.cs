using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menús:
///   Caricaturas Siniestras / Elevador / Cerrar ducto
///   Caricaturas Siniestras / Puertas / Reparar puertas móviles
/// Ambos se pueden repetir sin duplicar nada y se deshacen con Ctrl+Z.
/// </summary>
public static class MapaReparaciones
{
    const string NOMBRE_DUCTO = "Elevador_Ducto";
    const float GROSOR = 0.1f;
    const float ESCALA_UV = 0.5f; // 1 repetición de textura cada 2 m

    // ===================== DUCTO DEL ELEVADOR =====================

    [MenuItem("Caricaturas Siniestras/Elevador/Cerrar ducto")]
    public static void CerrarDucto()
    {
        var cabina = Buscar("elevador");
        var ctrl = cabina ? cabina.GetComponent<ControlElevador>() : null;
        if (ctrl == null)
        {
            EditorUtility.DisplayDialog("Ducto", "Primero ejecuta: Caricaturas Siniestras > Elevador > Configurar elevador.", "OK");
            return;
        }
        var pisos = ctrl.alturaPisos;
        if (pisos == null || pisos.Count < 2) return;

        Undo.SetCurrentGroupName("Cerrar ducto");
        int grupo = Undo.GetCurrentGroup();

        // Límites de la cabina estando en su piso actual.
        Bounds b = Limites(cabina);
        float altoCabina = b.size.y;
        float x0 = b.min.x - 0.1f, x1 = b.max.x + 0.1f;
        float techo = pisos[pisos.Count - 1] + 4.0f;

        var viejo = Buscar(NOMBRE_DUCTO);
        if (viejo) Undo.DestroyObjectImmediate(viejo);
        var raiz = new GameObject(NOMBRE_DUCTO);
        Undo.RegisterCreatedObjectUndo(raiz, "Ducto");
        if (raiz.scene != cabina.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(raiz, cabina.scene);

        Material mat = MaterialMuroDucto();
        int n = 0;

        // Frente: paneles entre la puerta de un piso y el piso de arriba.
        float zFrente = b.max.z + 0.02f + GROSOR * 0.5f;
        for (int i = 0; i < pisos.Count; i++)
        {
            float y0 = pisos[i] + altoCabina;
            float y1 = (i + 1 < pisos.Count) ? pisos[i + 1] : techo;
            if (y1 - y0 < 0.05f) continue;
            Muro(raiz, "Frente_sobre_Piso_" + (i + 1),
                 new Vector3(x0, y0, zFrente - GROSOR * 0.5f), new Vector3(x1, y1, zFrente + GROSOR * 0.5f), mat);
            n++;
        }

        // Fondo: pared completa detrás de la cabina.
        float zFondo = b.min.z - 0.02f - GROSOR * 0.5f;
        Muro(raiz, "Fondo_Ducto", new Vector3(x0, pisos[0], zFondo - GROSOR * 0.5f),
                                  new Vector3(x1, techo, zFondo + GROSOR * 0.5f), mat);
        n++;

        // Rendija en la losa del piso 3, al lado derecho del ducto (se ve el piso de abajo).
        Physics.SyncTransforms();
        if (pisos.Count >= 3)
        {
            float yP3 = pisos[2];
            var origen = new Vector3(-2.36f, yP3 + 0.5f, -5.4f);
            bool hueco = !Physics.Raycast(origen, Vector3.down, out _, 1.5f, ~0, QueryTriggerInteraction.Ignore);
            if (hueco)
            {
                Muro(raiz, "Relleno_Losa_Piso_3", new Vector3(-2.62f, yP3 - 0.5f, -7.28f), new Vector3(-2.10f, yP3, -3.48f), mat);
                n++;
            }
        }

        EditorSceneManager.MarkSceneDirty(cabina.scene);
        Undo.CollapseUndoOperations(grupo);
        Selection.activeGameObject = raiz;
        Debug.Log("[Ducto] Creadas " + n + " piezas en '" + NOMBRE_DUCTO + "'. Material: " + (mat ? mat.name : "por defecto"));
        EditorUtility.DisplayDialog("Ducto", "Ducto cerrado: " + n + " muros.\nPuedes cambiarles el material en '" + NOMBRE_DUCTO + "'.\nGuarda la escena (Ctrl+S).", "OK");
    }

    static Material MaterialMuroDucto()
    {
        // Mismo material que la pared lateral del ducto.
        var muros = Buscar("Muros_P3 (1)");
        var lado = muros ? muros.transform.Find("Cube (7)") : null;
        var r = lado ? lado.GetComponent<MeshRenderer>() : null;
        if (r && r.sharedMaterial) return r.sharedMaterial;
        var cualquiera = muros ? muros.GetComponentInChildren<MeshRenderer>() : null;
        return cualquiera ? cualquiera.sharedMaterial : null;
    }

    static void Muro(GameObject padre, string nombre, Vector3 min, Vector3 max, Material mat)
    {
        var go = new GameObject(nombre);
        Undo.RegisterCreatedObjectUndo(go, nombre);
        go.transform.SetParent(padre.transform, false);
        Vector3 tam = max - min;
        go.transform.position = (min + max) * 0.5f;
        go.AddComponent<MeshFilter>().sharedMesh = Caja(tam, nombre);
        var mr = go.AddComponent<MeshRenderer>();
        if (mat) mr.sharedMaterial = mat;
        var bc = go.AddComponent<BoxCollider>();
        bc.size = tam;
        GameObjectUtility.SetStaticEditorFlags(go,
            StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic |
            StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
    }

    /// <summary>Caja con UV en metros (la textura no se estira).</summary>
    static Mesh Caja(Vector3 s, string nombre)
    {
        Vector3 h = s * 0.5f;
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var nn = new List<Vector3>(); var tri = new List<int>();
        void Cara(Vector3 n, Vector3 u, Vector3 w, float lu, float lw)
        {
            int b = v.Count;
            Vector3 c = Vector3.Scale(n, h);
            Vector3 du = u * (lu * 0.5f), dw = w * (lw * 0.5f);
            v.Add(c - du - dw); v.Add(c + du - dw); v.Add(c + du + dw); v.Add(c - du + dw);
            uv.Add(new Vector2(0, 0)); uv.Add(new Vector2(lu * ESCALA_UV, 0));
            uv.Add(new Vector2(lu * ESCALA_UV, lw * ESCALA_UV)); uv.Add(new Vector2(0, lw * ESCALA_UV));
            for (int i = 0; i < 4; i++) nn.Add(n);
            // Orden para que la cara mire hacia n.
            // Unity: la normal de (a,b,c) es Cross(b-a, c-a).
            if (Vector3.Dot(Vector3.Cross(u, w), n) > 0) tri.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            else tri.AddRange(new[] { b, b + 2, b + 1, b, b + 3, b + 2 });
        }
        Cara(Vector3.right,   Vector3.forward, Vector3.up, s.z, s.y);
        Cara(Vector3.left,    Vector3.forward, Vector3.up, s.z, s.y);
        Cara(Vector3.up,      Vector3.right, Vector3.forward, s.x, s.z);
        Cara(Vector3.down,    Vector3.right, Vector3.forward, s.x, s.z);
        Cara(Vector3.forward, Vector3.right, Vector3.up, s.x, s.y);
        Cara(Vector3.back,    Vector3.right, Vector3.up, s.x, s.y);
        var m = new Mesh { name = "Ducto_" + nombre };
        m.SetVertices(v); m.SetNormals(nn); m.SetUVs(0, uv); m.SetTriangles(tri, 0);
        m.RecalculateBounds(); m.RecalculateTangents();
        return m;
    }

    // ===================== PUERTAS MÓVILES =====================

    [MenuItem("Caricaturas Siniestras/Puertas/Reparar puertas móviles")]
    public static void RepararPuertas()
    {
        Undo.SetCurrentGroupName("Reparar puertas");
        int grupo = Undo.GetCurrentGroup();
        Physics.SyncTransforms();
        var log = new List<string>();
        var escena = EditorSceneManager.GetActiveScene();

        foreach (var raizEscena in escena.GetRootGameObjects())
        foreach (var t in raizEscena.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("puerta_movil")) continue;
            var zona = t.Find("zona_apertura");
            if (zona == null) continue;
            var cambios = new List<string>();

            // 1) Apoyar la puerta en el piso si quedó flotando o enterrada.
            var marco = t.Find("Marco");
            Vector3 desde = (marco ? marco.position : t.position);
            desde.y = t.position.y + 1.0f;
            float? suelo = SueloBajo(desde, t, 2.0f);
            if (suelo.HasValue)
            {
                float dy = suelo.Value - t.position.y;
                if (Mathf.Abs(dy) > 0.02f && Mathf.Abs(dy) < 0.6f)
                {
                    Undo.RecordObject(t, "Bajar puerta");
                    t.position += new Vector3(0, dy, 0);
                    cambios.Add("apoyada en el piso (" + dy.ToString("+0.00;-0.00") + " m)");
                }
            }

            // 2) Zona de apertura alta y a ambos lados de la puerta.
            var bc = zona.GetComponent<BoxCollider>();
            if (bc == null) bc = Undo.AddComponent<BoxCollider>(zona.gameObject);
            Undo.RecordObject(bc, "Zona puerta");
            Vector3 centroRaiz = new Vector3(marco ? marco.localPosition.x : 0.45f, 0.95f, marco ? marco.localPosition.z : 0.07f);
            Vector3 centroZona = zona.InverseTransformPoint(t.TransformPoint(centroRaiz));
            bc.isTrigger = true;
            bc.center = centroZona;
            bc.size = new Vector3(1.2f, 1.8f, 2.4f);
            cambios.Add("zona de apertura a ambos lados");

            // 3) Script con su Animator.
            var pt = zona.GetComponent<PuertaTrigger>();
            if (pt == null) { pt = Undo.AddComponent<PuertaTrigger>(zona.gameObject); cambios.Add("script agregado"); }
            Undo.RecordObject(pt, "PuertaTrigger");
            var vis = t.Find("Visagra");
            var anim = vis ? vis.GetComponent<Animator>() : t.GetComponentInChildren<Animator>();
            if (pt.animatorPuerta != anim && anim != null) { pt.animatorPuerta = anim; cambios.Add("animator enlazado"); }
            EditorUtility.SetDirty(pt);

            log.Add(t.name + ": " + string.Join(", ", cambios));
        }

        EditorSceneManager.MarkSceneDirty(escena);
        Undo.CollapseUndoOperations(grupo);
        Debug.Log("[Puertas] Reparadas " + log.Count + ":\n - " + string.Join("\n - ", log));
        EditorUtility.DisplayDialog("Puertas", "Puertas reparadas: " + log.Count + "\n\n- " + string.Join("\n- ", log) + "\n\nGuarda la escena (Ctrl+S).", "OK");
    }

    static float? SueloBajo(Vector3 desde, Transform ignorar, float distancia)
    {
        var hits = Physics.RaycastAll(desde, Vector3.down, distancia, ~0, QueryTriggerInteraction.Ignore);
        float? mejor = null; float dMin = float.MaxValue;
        foreach (var h in hits)
        {
            if (h.transform.IsChildOf(ignorar)) continue;
            if (h.distance < dMin) { dMin = h.distance; mejor = h.point.y; }
        }
        return mejor;
    }

    // ===================== utilidades =====================

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<MeshRenderer>();
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(go.transform.position, Vector3.one);
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static GameObject Buscar(string nombre)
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
}
