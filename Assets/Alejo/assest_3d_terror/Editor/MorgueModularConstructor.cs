using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Menú: Caricaturas Siniestras / Funeraria / Crear cámara de morgue modular
/// Arma P_31_Camara_Morgue_Modular: el mueble con 6 gavetas independientes. Cada gaveta:
///   Gaveta_N            (Animator Gaveta_Morgue + GavetaMorgue + Interactable [E] + AudioSource)
///    ├ Bisagra          (gira: la puerta se abre hacia afuera)
///    │   └ Puerta       (collider para mirarla y usarla)
///    └ Bandeja          (sale hacia el jugador)
///        ├ Cuerpo       (cuerpo con sábana, en las gavetas que lo llevan)
///        └ Rollo_Cobre  (solo en una: el alambre del GDD; con E se recoge -> inventario "alambre de cobre")
/// Crea también las animaciones (Abrir, Cerrar, Abierta, Cerrada) con sus Animation Events y el Animator Controller,
/// y P_32_Rollo_Cobre suelto.
/// Menú aparte: "Reemplazar cámaras de morgue de la escena" cambia las P_03 viejas por esta.
/// </summary>
public static class MorgueModularConstructor
{
    const string BASE = "Assets/Alejo/assest_3d_terror";
    const string FBX = BASE + "/FBX/";
    const string MAT = BASE + "/Materiales/M_Terror_Paleta.mat";
    const string PREFAB = BASE + "/Prefabs/P_31_Camara_Morgue_Modular.prefab";
    const string PREFAB_COBRE = BASE + "/Prefabs/P_32_Rollo_Cobre.prefab";
    const string ANIM = BASE + "/Animaciones/Gaveta_Morgue";
    const string SONIDO_PUERTA = "Assets/Nico/Sounds/VFX/Open Door.wav";
    public const string ITEM_COBRE = "alambre de cobre";

    // Medidas del modelo en Blender (m). Frente = -Y. Unity: X = -X, Y = Z, Z = -Y.
    const float W = 2.4f, D = 1.25f, H = 1.9f, ALTO_TOTAL = 2.21f, OW = 0.66f;
    static readonly float[] COLS = { -0.78f, 0f, 0.78f };   // de izquierda a derecha, vistas de frente
    static readonly float[] ROWS = { 0.15f, 1.0f };          // abajo y arriba
    const float SALE = 0.85f;                                // cuánto sale la bandeja (m)
    const float ANGULO = 100f;                               // cuánto se abre la puerta (grados)
    // Qué hay en cada gaveta (1-3 abajo de izq. a der., 4-6 arriba): 0 vacía, 1 cuerpo, 2 cuerpo + rollo de cobre
    static readonly int[] CONTENIDO = { 1, 0, 2, 1, 1, 0 };

    [MenuItem("Caricaturas Siniestras/Funeraria/Crear cámara de morgue modular")]
    public static void Menu() { Construir(true); }

    public static void Construir(bool avisar)
    {
        var mCuerpo = Load(FBX + "31_Camara_Morgue_Cuerpo.fbx");
        var mPuerta = Load(FBX + "31_Puerta_Gaveta.fbx");
        var mBandeja = Load(FBX + "31_Bandeja_Gaveta.fbx");
        var mSabana = Load(FBX + "31_Cuerpo_Sabana.fbx");
        var mCobre = Load(FBX + "32_Rollo_Cobre.fbx");
        if (!mCuerpo || !mPuerta || !mBandeja || !mSabana || !mCobre)
        {
            if (avisar) EditorUtility.DisplayDialog("Morgue", "Faltan los FBX 31_* / 32_Rollo_Cobre en " + FBX, "OK");
            return;
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT);

        var root = new GameObject("P_31_Camara_Morgue_Modular");
        var mueble = Inst(mCuerpo, "Mueble", root.transform, mat, true);
        float s = Limites(mueble).size.y > 0.01f ? Limites(mueble).size.y / ALTO_TOTAL : 1f;

        // Colisiones del mueble (cajas baratas, dejan libres los 6 nichos)
        Caja(mueble, 0, D / 2 - 0.03f, 0, W, 0.06f, H, s);                         // fondo
        Caja(mueble, -(W / 2 - 0.045f), 0, 0, 0.09f, D, H, s);                      // costados
        Caja(mueble, W / 2 - 0.045f, 0, 0, 0.09f, D, H, s);
        Caja(mueble, 0, 0, 0, W, D, ROWS[0], s);                                    // zócalo
        Caja(mueble, 0, 0, ROWS[0] + 0.74f, W, D, ROWS[1] - ROWS[0] - 0.74f, s);    // repisa
        Caja(mueble, 0, 0, ROWS[1] + 0.74f, W, D, H - ROWS[1] - 0.74f, s);          // techo
        Caja(mueble, (COLS[0] + COLS[1]) / 2, 0, 0, 0.12f, D, H, s);                // divisiones
        Caja(mueble, (COLS[1] + COLS[2]) / 2, 0, 0, 0.12f, D, H, s);

        // ¿Hacia dónde quedó la hoja de la puerta al importar? (define el signo del giro para que abra hacia afuera)
        var prueba = Inst(mPuerta, "prueba", root.transform, mat, false);
        float signo = Limites(prueba).center.x < 0f ? 1f : -1f;
        Object.DestroyImmediate(prueba);

        var bisagraLocal = new Vector3(OW / 2 - 0.01f, 0.01f, 0f) * s;   // en Unity la bisagra queda a +X del hueco
        var bandejaDentro = new Vector3(0f, 0.02f, -0.06f) * s;
        var bandejaFuera = bandejaDentro + new Vector3(0f, 0f, SALE * s);
        var ctrl = CrearAnimaciones(signo * ANGULO, bandejaDentro, bandejaFuera);
        var sonido = AssetDatabase.LoadAssetAtPath<AudioClip>(SONIDO_PUERTA);

        int n = 0;
        for (int r = 0; r < ROWS.Length; r++)
            for (int c = 0; c < COLS.Length; c++)
            {
                int i = r * COLS.Length + c;
                var g = new GameObject("Gaveta_" + (i + 1));
                g.transform.SetParent(root.transform, false);
                g.transform.localPosition = new Vector3(-COLS[c], ROWS[r], D / 2) * s;

                var bis = new GameObject("Bisagra").transform; bis.SetParent(g.transform, false); bis.localPosition = bisagraLocal;
                var puerta = Inst(mPuerta, "Puerta", bis, mat, false);
                ColliderDeMalla(puerta);

                var ban = Inst(mBandeja, "Bandeja", g.transform, mat, false);
                ban.transform.localPosition = bandejaDentro;
                ColliderDeMalla(ban);

                if (CONTENIDO[i] >= 1) Inst(mSabana, "Cuerpo", ban.transform, mat, false);
                if (CONTENIDO[i] == 2)
                {
                    var rollo = Inst(mCobre, "Rollo_Cobre", ban.transform, mat, false);
                    rollo.transform.localPosition = new Vector3(-0.16f, 0.08f, -0.12f) * s;
                    HacerRecogible(rollo);
                }

                var anim = g.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullCompletely;   // no gasta nada si no se ve

                var src = g.AddComponent<AudioSource>();
                src.playOnAwake = false; src.spatialBlend = 1f; src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 1f; src.maxDistance = 14f;

                var gav = g.AddComponent<GavetaMorgue>();
                gav.fuente = src;
                gav.sonidoPuertaAbre = sonido;
                gav.sonidoPuertaCierra = sonido;

                var inter = g.AddComponent<Interactable>();
                var so = new SerializedObject(inter);
                Set(so, "prompt", "abrir / cerrar la gaveta");
                SetB(so, "singleUse", false);
                so.ApplyModifiedPropertiesWithoutUndo();
                UnityEventTools.AddPersistentListener(inter.onInteract, gav.Alternar);
                n++;
            }

        if (!AssetDatabase.IsValidFolder(BASE + "/Prefabs")) AssetDatabase.CreateFolder(BASE, "Prefabs");
        PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
        Object.DestroyImmediate(root);

        // El rollo de cobre suelto, por si se quiere poner en otro lado
        var suelto = new GameObject("P_32_Rollo_Cobre");
        var rs = Inst(mCobre, "Rollo", suelto.transform, mat, false);
        rs.transform.localScale = Vector3.one * 1.6f;
        HacerRecogible(suelto, rs);
        PrefabUtility.SaveAsPrefabAsset(suelto, PREFAB_COBRE);
        Object.DestroyImmediate(suelto);

        AssetDatabase.SaveAssets();
        Debug.Log("[Funeraria] Cámara de morgue modular lista: " + PREFAB + " (" + n + " gavetas) y " + PREFAB_COBRE);
        if (avisar)
            EditorUtility.DisplayDialog("Cámara de morgue modular",
                "Listo:\n" + PREFAB + "\n" + PREFAB_COBRE + "\n\nCada gaveta se abre sola con E (sistema Interactable).\n" +
                "Animaciones y Animator Controller en:\n" + ANIM + "\n\nPara cambiar las cámaras viejas de la escena: Funeraria > Reemplazar cámaras de morgue de la escena.", "OK");
    }

    // ------------------------------------------------------------------ animaciones y controlador
    static RuntimeAnimatorController CrearAnimaciones(float ang, Vector3 dentro, Vector3 fuera)
    {
        Carpetas(ANIM);
        var cerrada = Clip("Gaveta_Cerrada", false);
        Rot(cerrada, Key(0, 0)); Pos(cerrada, dentro, Key(0, dentro.z));

        var abierta = Clip("Gaveta_Abierta", false);
        Rot(abierta, Key(0, ang)); Pos(abierta, dentro, Key(0, fuera.z));

        // Abrir: la puerta se abre (se pasa un poquito y vuelve), luego la bandeja corre hacia afuera.
        var abrir = Clip("Gaveta_Abrir", false);
        Rot(abrir, Key(0f, 0f), Key(0.55f, ang * 1.05f), Key(0.72f, ang));
        Pos(abrir, dentro, Key(0f, dentro.z), Key(0.5f, dentro.z), Key(1.6f, fuera.z));
        Eventos(abrir, (0.02f, "Evento_PuertaAbre"), (0.5f, "Evento_BandejaSale"), (1.6f, "Evento_Abierta"));

        // Cerrar: la bandeja entra, la puerta se cierra con un golpecito.
        var cerrar = Clip("Gaveta_Cerrar", false);
        Pos(cerrar, dentro, Key(0f, fuera.z), Key(0.9f, dentro.z));
        Rot(cerrar, Key(0f, ang), Key(0.9f, ang), Key(1.25f, 0f), Key(1.33f, ang * 0.04f), Key(1.42f, 0f));
        Eventos(cerrar, (0.02f, "Evento_BandejaEntra"), (0.9f, "Evento_PuertaCierra"), (1.42f, "Evento_Cerrada"));

        string ruta = ANIM + "/Gaveta_Morgue.controller";
        AssetDatabase.DeleteAsset(ruta);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        ctrl.AddParameter("Abierta", AnimatorControllerParameterType.Bool);
        var sm = ctrl.layers[0].stateMachine;
        var sCerrada = sm.AddState("Cerrada", new Vector3(300, 0)); sCerrada.motion = cerrada;
        var sAbrir = sm.AddState("Abrir", new Vector3(300, 120)); sAbrir.motion = abrir;
        var sAbierta = sm.AddState("Abierta", new Vector3(560, 120)); sAbierta.motion = abierta;
        var sCerrar = sm.AddState("Cerrar", new Vector3(560, 0)); sCerrar.motion = cerrar;
        sm.defaultState = sCerrada;
        Trans(sCerrada, sAbrir, true);
        Trans(sAbrir, sAbierta, null);
        Trans(sAbrir, sCerrar, false);
        Trans(sAbierta, sCerrar, false);
        Trans(sCerrar, sCerrada, null);
        Trans(sCerrar, sAbrir, true);
        AssetDatabase.SaveAssets();
        return ctrl;
    }

    static AnimationClip Clip(string nombre, bool loop)
    {
        string ruta = ANIM + "/" + nombre + ".anim";
        var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(ruta);
        if (c == null) { c = new AnimationClip(); AssetDatabase.CreateAsset(c, ruta); }
        c.ClearCurves();
        AnimationUtility.SetAnimationEvents(c, new AnimationEvent[0]);
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = loop; AnimationUtility.SetAnimationClipSettings(c, st);
        return c;
    }
    static Keyframe Key(float t, float v) => new Keyframe(t, v);
    static AnimationCurve Suave(Keyframe[] k)
    {
        var c = new AnimationCurve(k);
        for (int i = 0; i < k.Length; i++) { AnimationUtility.SetKeyLeftTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); AnimationUtility.SetKeyRightTangentMode(c, i, AnimationUtility.TangentMode.ClampedAuto); }
        return c;
    }
    static void Rot(AnimationClip c, params Keyframe[] y)
    {
        Curva(c, "Bisagra", "localEulerAnglesRaw.x", Key(0, 0));
        Curva(c, "Bisagra", "localEulerAnglesRaw.y", y);
        Curva(c, "Bisagra", "localEulerAnglesRaw.z", Key(0, 0));
    }
    static void Pos(AnimationClip c, Vector3 b, params Keyframe[] z)
    {
        Curva(c, "Bandeja", "m_LocalPosition.x", Key(0, b.x));
        Curva(c, "Bandeja", "m_LocalPosition.y", Key(0, b.y));
        Curva(c, "Bandeja", "m_LocalPosition.z", z);
    }
    static void Curva(AnimationClip c, string path, string prop, params Keyframe[] k)
    {
        AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, typeof(Transform), prop), Suave(k));
    }
    static void Eventos(AnimationClip c, params (float t, string f)[] ev)
    {
        var lista = new List<AnimationEvent>();
        foreach (var e in ev) lista.Add(new AnimationEvent { time = e.t, functionName = e.f });
        AnimationUtility.SetAnimationEvents(c, lista.ToArray());
        EditorUtility.SetDirty(c);
    }
    static void Trans(AnimatorState de, AnimatorState a, bool? abierta)
    {
        var t = de.AddTransition(a);
        t.duration = 0f; t.hasFixedDuration = true;
        if (abierta.HasValue) { t.hasExitTime = false; t.AddCondition(abierta.Value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "Abierta"); }
        else { t.hasExitTime = true; t.exitTime = 1f; }
    }

    // ------------------------------------------------------------------ reemplazar las viejas
    [MenuItem("Caricaturas Siniestras/Funeraria/Reemplazar cámaras de morgue de la escena")]
    public static void Reemplazar()
    {
        var nuevo = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB);
        if (!nuevo) { Construir(false); nuevo = AssetDatabase.LoadAssetAtPath<GameObject>(PREFAB); }
        var viejo = AssetDatabase.LoadAssetAtPath<GameObject>(BASE + "/Prefabs/P_03_Camara_Morgue.prefab");
        if (!nuevo || !viejo) { EditorUtility.DisplayDialog("Morgue", "Falta P_31 o P_03 en Prefabs.", "OK"); return; }
        Undo.SetCurrentGroupName("Reemplazar cámaras de morgue");
        int grupo = Undo.GetCurrentGroup(), n = 0;
        var escena = EditorSceneManager.GetActiveScene();
        var lista = new List<GameObject>();
        foreach (var raiz in escena.GetRootGameObjects())
            foreach (var t in raiz.GetComponentsInChildren<Transform>(true))
                if (PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject) == viejo)
                    lista.Add(t.gameObject);
        float s = 1f;
        var prueba = (GameObject)PrefabUtility.InstantiatePrefab(nuevo);
        var m = prueba.transform.Find("Mueble"); if (m) s = Limites(m.gameObject).size.y / ALTO_TOTAL;
        Object.DestroyImmediate(prueba);
        foreach (var v in lista)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(nuevo, escena);
            Undo.RegisterCreatedObjectUndo(go, "Cámara modular");
            go.transform.SetParent(v.transform.parent, false);
            // El mueble nuevo es más profundo: se adelanta para que la espalda siga contra el muro.
            go.transform.SetPositionAndRotation(v.transform.position + v.transform.forward * ((D - 1.0f) / 2f * s * v.transform.lossyScale.z), v.transform.rotation);
            go.transform.localScale = v.transform.localScale;
            go.transform.SetSiblingIndex(v.transform.GetSiblingIndex());
            Undo.DestroyObjectImmediate(v);
            n++;
        }
        EditorSceneManager.MarkSceneDirty(escena);
        Undo.CollapseUndoOperations(grupo);
        EditorUtility.DisplayDialog("Morgue", n + " cámaras de morgue reemplazadas por la versión con gavetas que se abren.\nGuarda la escena (Ctrl+S).", "OK");
    }

    // ------------------------------------------------------------------ utilidades
    static GameObject Load(string p) => AssetDatabase.LoadAssetAtPath<GameObject>(p);

    static GameObject Inst(GameObject modelo, string nombre, Transform padre, Material mat, bool estatico)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        go.name = nombre;
        go.transform.SetParent(padre, false);
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            if (mat) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        if (estatico)
            foreach (var t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        return go;
    }

    static void ColliderDeMalla(GameObject go)
    {
        var mf = go.GetComponentInChildren<MeshFilter>();
        if (!mf || !mf.sharedMesh) return;
        var bc = mf.gameObject.AddComponent<BoxCollider>();
        bc.center = mf.sharedMesh.bounds.center; bc.size = mf.sharedMesh.bounds.size;
    }

    static void HacerRecogible(GameObject rollo, GameObject malla = null)
    {
        ColliderDeMalla(malla ? malla : rollo);
        var inter = rollo.AddComponent<Interactable>();
        var so = new SerializedObject(inter);
        Set(so, "prompt", "tomar el alambre de cobre");
        Set(so, "giveItem", ITEM_COBRE);
        SetB(so, "singleUse", true);
        so.ApplyModifiedPropertiesWithoutUndo();
        UnityEventTools.AddBoolPersistentListener(inter.onInteract, rollo.SetActive, false);   // desaparece al tomarlo
    }

    static void Set(SerializedObject so, string campo, string v) { var p = so.FindProperty(campo); if (p != null) p.stringValue = v; }
    static void SetB(SerializedObject so, string campo, bool v) { var p = so.FindProperty(campo); if (p != null) p.boolValue = v; }

    // Caja de colisión a partir de medidas de Blender (centro x, centro y, base z, tamaños)
    static void Caja(GameObject go, float cx, float cy, float z0, float sx, float sy, float sz, float s)
    {
        var bc = go.AddComponent<BoxCollider>();
        bc.center = new Vector3(-cx, z0 + sz / 2f, -cy) * s;
        bc.size = new Vector3(sx, sz, sy) * s;
    }

    static Bounds Limites(GameObject go)
    {
        var rs = go.GetComponentsInChildren<MeshRenderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        b.center -= go.transform.position;
        return b;
    }

    static void Carpetas(string ruta)
    {
        var partes = ruta.Split('/');
        string acc = partes[0];
        for (int i = 1; i < partes.Length; i++)
        {
            string sig = acc + "/" + partes[i];
            if (!AssetDatabase.IsValidFolder(sig)) AssetDatabase.CreateFolder(acc, partes[i]);
            acc = sig;
        }
    }
}
