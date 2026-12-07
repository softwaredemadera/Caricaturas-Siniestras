using UnityEditor;
using UnityEngine;

/// <summary>
/// Menú: Caricaturas Siniestras / Funeraria / Crear horno-caldero
/// Arma P_18_Horno_Caldero con la misma estructura que puerta_movil:
///   P_18_Horno_Caldero
///    ├ Cuerpo            (modelo 18_Horno_Caldero)
///    ├ Visagra           (gira 0 → -90 en Y, movida por PuertaPesada)
///    │   └ Puerta        (modelo 18_Horno_Caldero_Puerta, origen en la bisagra)
///    ├ zona_apertura     (trigger + PuertaPesada: abre lenta al acercarse, cae y rebota al cerrar)
///    └ Luz_Brasas        (luz cálida de la boca)
/// </summary>
public static class HornoCalderoConstructor
{
    const string BASE = "Assets/Alejo/assest_3d_terror";
    const string CUERPO = BASE + "/FBX/18_Horno_Caldero.fbx";
    const string PUERTA = BASE + "/FBX/18_Horno_Caldero_Puerta.fbx";
    const string MAT = BASE + "/Materiales/M_Terror_Paleta.mat";
    const string PREFAB = BASE + "/Prefabs/P_18_Horno_Caldero.prefab";

    // Medidas del modelo en Blender (m): bisagra y alto total, para ubicar todo en Unity.
    static readonly Vector3 BISAGRA_BLENDER = new Vector3(0.47f, -1.34f, 0.38f);
    const float ALTO_BLENDER = 3.58f;

    [MenuItem("Caricaturas Siniestras/Funeraria/Crear horno-caldero")]
    public static void Menu() { Construir(true); }

    public static void Construir(bool avisar)
    {
        var cuerpoM = AssetDatabase.LoadAssetAtPath<GameObject>(CUERPO);
        var puertaM = AssetDatabase.LoadAssetAtPath<GameObject>(PUERTA);
        if (cuerpoM == null || puertaM == null)
        {
            if (avisar) EditorUtility.DisplayDialog("Horno-caldero", "Faltan los FBX 18_Horno_Caldero y 18_Horno_Caldero_Puerta en " + BASE + "/FBX.", "OK");
            return;
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT);

        var root = new GameObject("P_18_Horno_Caldero");
        var cuerpo = (GameObject)PrefabUtility.InstantiatePrefab(cuerpoM);
        cuerpo.name = "Cuerpo";
        cuerpo.transform.SetParent(root.transform, false);
        Pintar(cuerpo, mat, true);

        // Escala real del import (por si el FBX entra con otro factor).
        var b = Limites(cuerpo);
        float s = b.size.y > 0.01f ? b.size.y / ALTO_BLENDER : 1f;

        var visagra = new GameObject("Visagra");
        visagra.transform.SetParent(root.transform, false);
        var puerta = (GameObject)PrefabUtility.InstantiatePrefab(puertaM);
        puerta.name = "Puerta";
        puerta.transform.SetParent(visagra.transform, false);
        Pintar(puerta, mat, false);

        // Unity invierte X al importar: la hoja debe quedar hacia +X para que -90° en Y la abra hacia afuera (+Z).
        var bp = Limites(puerta);
        bool xInvertida = bp.center.x > 0f;            // lo normal
        float hx = xInvertida ? -BISAGRA_BLENDER.x : BISAGRA_BLENDER.x;
        visagra.transform.localPosition = new Vector3(hx, BISAGRA_BLENDER.z, -BISAGRA_BLENDER.y) * s;
        if (!xInvertida) puerta.transform.localScale = new Vector3(-1f, 1f, 1f);   // caso raro: espejo para que abra hacia afuera

        // Colisión del cuerpo (sin la chimenea)
        var col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 0.95f, 0f) * s;
        col.size = new Vector3(2.35f, 1.9f, 2.35f) * s;

        // Zona frente a la puerta: abre al acercarse, cierra al alejarse
        var zona = new GameObject("zona_apertura");
        zona.transform.SetParent(root.transform, false);
        var bc = zona.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0f, 1.1f, 1.34f + 1.0f) * s;
        bc.size = new Vector3(2.4f, 2.2f, 2.2f) * s;
        var pp = zona.AddComponent<PuertaPesada>();
        pp.visagra = visagra.transform;

        // Luz cálida de las brasas
        var luz = new GameObject("Luz_Brasas");
        luz.transform.SetParent(root.transform, false);
        luz.transform.localPosition = new Vector3(0f, 0.7f, 1.6f) * s;
        var l = luz.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(0.94f, 0.72f, 0.45f); l.intensity = 4f; l.range = 4f * s;
        l.shadows = LightShadows.None;

        if (!AssetDatabase.IsValidFolder(BASE + "/Prefabs")) AssetDatabase.CreateFolder(BASE, "Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
        Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("[Funeraria] Horno-caldero listo: " + PREFAB);
        if (avisar)
            EditorUtility.DisplayDialog("Horno-caldero", "Prefab creado:\n" + PREFAB + "\n\nArrástralo a la escena. La puerta pesada se abre sola cuando el jugador (tag Player) se acerca.\nAjusta peso y rebote en zona_apertura → PuertaPesada.", "OK");
    }

    static void Pintar(GameObject go, Material mat, bool estatico)
    {
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            if (mat) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        if (estatico)
            foreach (var t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<MeshRenderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        // en edición los renderers recién creados ya tienen bounds de mundo
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        b.center -= go.transform.position;
        return b;
    }
}
