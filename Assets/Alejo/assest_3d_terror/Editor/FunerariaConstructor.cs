// =====================================================================================
//  Caricaturas Siniestras - Constructor de la funeraria (Mapa_caricaturas)
//  Menú:  Caricaturas Siniestras > Funeraria > ...
//    1. Crear materiales del escenario   (texturas cartoon 512 px de la paleta Sephia)
//    2. Aplicar materiales al mapa       (por piso, por cuarto y por orientación de cada cara ProBuilder)
//    3. Decorar mapa                     (173 objetos, 39 luces, alfombras; datos en Datos/decoracion_funeraria.json)
//    4. Ambiente                         (niebla, luz ambiente, post-proceso: bloom, viñeta, tono sepia)
//    Hacer todo (1 a 4)
//    Quitar decoración
//  Todo admite Ctrl+Z y antes de modificar se guarda una copia de la escena en _Respaldo_Limpieza/Escenas.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class FunerariaConstructor
{
    const string MENU = "Caricaturas Siniestras/Funeraria/";
    const string BASE = "Assets/Alejo/assest_3d_terror";
    const string TEX = BASE + "/Texturas/Escenario";
    const string MATS = BASE + "/Materiales/Escenario";
    const string GEN = BASE + "/Generado";
    const string DATOS = BASE + "/Datos/decoracion_funeraria.json";
    const string RAIZ_DECO = "Decoracion_Funeraria";
    const string RAIZ_LUCES = "Luces_Funeraria";
    const string RAIZ_ALFOMBRAS = "Alfombras_Funeraria";
    const string RAIZ_TECHO = "Techo_Piso4";

    // ------------------------------------------------------------------ datos (JsonUtility)
    [Serializable] public class Item { public string piso, zona, asset; public float x, y, z, yaw, sobre; public bool collider, fijo; }
    [Serializable] public class Luz { public string piso; public float x, y, z, intensidad, rango; public bool parpadeo, fuego; }
    [Serializable] public class Alfombra { public string piso, material, eje; public float x0, z0, x1, z1, y; }
    [Serializable] public class Zona { public string piso, material; public float x0, z0, x1, z1; }
    [Serializable] public class Piso { public string id, nombre; public float y; }
    [Serializable] public class Escalera { public string nombre, eje; public float desde, hasta, a0, a1, y0, y1; public int peldanos; }
    [Serializable] public class PiezaTecho { public string nombre, tipo, lados, arriba, abajo, frente; public float x0, y0, z0, x1, y1, z1, alto; }
    [Serializable] public class PisoMat { public string piso, material; }
    [Serializable] public class Datos
    {
        public Item[] items; public Luz[] luces; public Alfombra[] alfombras; public Zona[] zonasMuro;
        public Piso[] pisos; public PisoMat[] materialPiso; public PisoMat[] materialMuro; public PiezaTecho[] techo; public Escalera[] escaleras;
    }

    static Datos Cargar()
    {
        var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(DATOS);
        if (ta == null) throw new Exception("No se encontró " + DATOS);
        return JsonUtility.FromJson<Datos>(ta.text);
    }

    // ------------------------------------------------------------------ menú
    [MenuItem(MENU + "Hacer todo (1 a 6)", false, 0)]
    static void Todo()
    {
        if (!Preparar()) return;
        CrearMateriales();
        AplicarMateriales(false);
        Decorar(false);
        Techo(false);
        Escaleras(false);
        Ambiente(false);
        GuardarEscena();
        EditorUtility.DisplayDialog("Funeraria", "Listo: materiales, decoración, techo, luces y ambiente aplicados.\nRevisa cada piso y retoca lo que quieras (todo es editable / Ctrl+Z).", "OK");
    }

    [MenuItem(MENU + "1. Crear materiales del escenario", false, 11)]
    public static void CrearMateriales()
    {
        CrearCarpetas();
        AssetDatabase.Refresh();
        int n = 0;
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { TEX }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var nombre = Path.GetFileNameWithoutExtension(p);
            if (!nombre.EndsWith("_A")) continue;
            var corto = NombreCorto(nombre);
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(p.Replace("_A.png", "_N.png"));
            var mat = MaterialEscenario(corto, true);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", Color.white);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 0.7f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Smoothness", corto == "Damero" || corto == "BaldosaBeige" ? 0.32f : 0.12f);
            mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            n++;
        }
        // materiales planos de la paleta (para recolorear muebles de oficina)
        Plano("Hueso", "F0C48A"); Plano("MaderaClara", "BE9A70"); Plano("MaderaOscura", "4E3D31");
        Plano("Negro", "13100D"); Plano("Marron", "372920"); Plano("Medio", "866B50"); Plano("Claro", "F7DDB5");
        var brillo = Plano("Brillo", "F0C48A");
        brillo.SetColor("_EmissionColor", HexColor("F0C48A") * 2.2f);
        brillo.EnableKeyword("_EMISSION");
        brillo.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        AssetDatabase.SaveAssets();
        Debug.Log($"[Funeraria] Materiales de escenario: {n} + 8 de paleta en {MATS}");
    }

    [MenuItem(MENU + "2. Aplicar materiales al mapa", false, 12)]
    static void MenuAplicar() { if (Preparar()) { AplicarMateriales(true); GuardarEscena(); } }

    [MenuItem(MENU + "3. Decorar mapa (assets, luces, alfombras)", false, 13)]
    static void MenuDecorar() { if (Preparar()) { Decorar(true); GuardarEscena(); } }

    [MenuItem(MENU + "4. Ambiente (niebla y post-proceso)", false, 14)]
    static void MenuAmbiente() { if (Preparar()) { Ambiente(true); GuardarEscena(); } }

    [MenuItem(MENU + "Quitar decoración", false, 40)]
    static void Quitar()
    {
        foreach (var n in new[] { RAIZ_DECO, RAIZ_LUCES, RAIZ_ALFOMBRAS, RAIZ_TECHO, "Ambiente_PostProceso" })
        {
            var go = GameObject.Find(n);
            if (go != null) Undo.DestroyObjectImmediate(go);
        }
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    }

    // ------------------------------------------------------------------ preparación / respaldo
    static bool Preparar()
    {
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (!escena.path.ToLowerInvariant().Contains("mapa_caricaturas"))
        {
            var ruta = AssetDatabase.FindAssets("Mapa_caricaturas t:Scene").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
            if (ruta == null) { EditorUtility.DisplayDialog("Funeraria", "No encuentro la escena Mapa_caricaturas.", "OK"); return false; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            EditorSceneManager.OpenScene(ruta);
            escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        }
        else if (escena.isDirty)
            EditorSceneManager.SaveScene(escena);
        // copia de seguridad fuera de Assets
        var raizProyecto = Directory.GetParent(Application.dataPath).FullName;
        var dir = Path.Combine(raizProyecto, "_Respaldo_Limpieza", "Escenas");
        Directory.CreateDirectory(dir);
        File.Copy(Path.Combine(raizProyecto, escena.path), Path.Combine(dir, $"Mapa_caricaturas_ANTES_{DateTime.Now:yyyyMMdd_HHmmss}.unity"), true);
        return true;
    }

    static void GuardarEscena()
    {
        var e = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(e);
        EditorSceneManager.SaveScene(e);
    }

    // ------------------------------------------------------------------ 2. materiales en las caras ProBuilder
    public static void AplicarMateriales(bool avisar)
    {
        var d = Cargar();
        var pisos = d.pisos.OrderBy(p => p.y).ToArray();
        var matPiso = d.materialPiso.ToDictionary(m => m.piso, m => m.material);
        var matMuro = d.materialMuro.ToDictionary(m => m.piso, m => m.material);
        int objs = 0, caras = 0;

        var todos = UnityEngine.Object.FindObjectsByType<UnityEngine.ProBuilder.ProBuilderMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var pb in todos)
        {
            if (pb.transform.root.name == RAIZ_DECO || pb.transform.root.name == RAIZ_TECHO) continue;
            var mr = pb.GetComponent<MeshRenderer>();
            if (mr == null) continue;
            var raiz = pb.transform.root.name;
            var viejos = mr.sharedMaterials;
            Undo.RecordObject(pb, "Materiales funeraria");
            Undo.RecordObject(mr, "Materiales funeraria");

            // ¿la malla comparte vértices entre caras? (escaleras, cilindros) -> no tocar UVs
            var cuenta = new Dictionary<int, int>();
            foreach (var f in pb.faces) foreach (var i in f.distinctIndexes) cuenta[i] = cuenta.TryGetValue(i, out var c) ? c + 1 : 1;
            bool compartidos = cuenta.Values.Any(c => c > 1);

            var pos = pb.positions;
            var M = pb.transform.localToWorldMatrix;
            var uvs = (pb.textures != null && pb.textures.Count == pb.vertexCount) ? pb.textures.ToArray() : new Vector2[pb.vertexCount];
            var lista = new List<Material>();
            foreach (var f in pb.faces)
            {
                var actual = (f.submeshIndex >= 0 && f.submeshIndex < viejos.Length) ? viejos[f.submeshIndex] : null;
                Material elegido;
                if (actual != null && EsVidrio(actual))
                    elegido = actual;                                   // ventanas: se conservan
                else
                {
                    var idx = f.indexes;
                    Vector3 a = M.MultiplyPoint3x4(pos[idx[0]]), b = M.MultiplyPoint3x4(pos[idx[1]]), c = M.MultiplyPoint3x4(pos[idx[2]]);
                    var n = Vector3.Cross(b - a, c - a).normalized;
                    var centro = Vector3.zero;
                    foreach (var i in f.distinctIndexes) centro += M.MultiplyPoint3x4(pos[i]);
                    centro /= f.distinctIndexes.Count;
                    var piso = PisoDe(pisos, centro.y);
                    elegido = Mat(ElegirMaterial(d, raiz, n, centro, piso, matPiso, matMuro));

                    if (!compartidos)
                    {
                        float yb = piso.y;
                        foreach (var i in f.distinctIndexes)
                        {
                            var w = M.MultiplyPoint3x4(pos[i]);
                            Vector2 uv;
                            if (Mathf.Abs(n.y) >= 0.6f)
                                uv = n.y > 0 ? new Vector2(w.x, w.z) / 2f : new Vector2(w.x, w.z) / 4f;          // piso 2 m / techo 4 m
                            else if (Mathf.Abs(n.x) > Mathf.Abs(n.z))
                                uv = new Vector2((n.x > 0 ? -w.z : w.z) / 2f, (w.y - yb) / 4f);                    // muro: 2 m x 4 m
                            else
                                uv = new Vector2((n.z > 0 ? w.x : -w.x) / 2f, (w.y - yb) / 4f);
                            uvs[i] = uv;
                        }
                        f.manualUV = true;
                    }
                }
                int k = lista.IndexOf(elegido);
                if (k < 0) { lista.Add(elegido); k = lista.Count - 1; }
                f.submeshIndex = k;
                caras++;
            }
            if (!compartidos) pb.textures = uvs;
            mr.sharedMaterials = lista.ToArray();
            pb.ToMesh();
            pb.Refresh();
            EditorUtility.SetDirty(pb);
            objs++;
        }
        Debug.Log($"[Funeraria] Materiales aplicados: {objs} objetos ProBuilder, {caras} caras.");
        if (avisar) EditorUtility.DisplayDialog("Funeraria", $"Materiales aplicados a {objs} objetos ({caras} caras).", "OK");
    }

    static string ElegirMaterial(Datos d, string raiz, Vector3 n, Vector3 c, Piso piso,
                                 Dictionary<string, string> matPiso, Dictionary<string, string> matMuro)
    {
        bool esPiso = raiz.StartsWith("Pisos");
        bool esTecho = raiz.StartsWith("Techos");
        bool esHorno = raiz.StartsWith("Hornos");
        bool esEscaleraOTarima = raiz.StartsWith("Tarimas") || raiz.IndexOf("Stairs", StringComparison.OrdinalIgnoreCase) >= 0;
        if (n.y >= 0.6f)                                    // cara hacia arriba
        {
            if (esPiso || Mathf.Abs(c.y - piso.y) < 0.05f) return matPiso.TryGetValue(piso.id, out var m) ? m : "TablonOscuro";
            if (esHorno) return "PiedraHollin";
            return "TablonOscuro";                          // tarimas, escalones, remates de muro
        }
        if (n.y <= -0.6f) return "Techo";                   // cara hacia abajo
        if (esTecho || esPiso || esEscaleraOTarima) return "TablonOscuro";   // cantos
        if (esHorno) return "LadrilloHollin";
        var sonda = c + n * 0.4f;
        foreach (var z in d.zonasMuro)
            if (z.piso == piso.id && sonda.x >= z.x0 && sonda.x <= z.x1 && sonda.z >= z.z0 && sonda.z <= z.z1)
                return z.material == "Ladrillo" ? "LadrilloHollin" : z.material;
        return matMuro.TryGetValue(piso.id, out var mm) ? mm : "YesoFriso";
    }

    static Piso PisoDe(Piso[] ordenAsc, float y)
    {
        Piso r = ordenAsc[0];
        foreach (var p in ordenAsc) if (p.y <= y + 0.6f) r = p;
        return r;
    }

    static bool EsVidrio(Material m) =>
        m.name.IndexOf("cristal", StringComparison.OrdinalIgnoreCase) >= 0 || m.name.IndexOf("vidrio", StringComparison.OrdinalIgnoreCase) >= 0 ||
        m.name.IndexOf("glass", StringComparison.OrdinalIgnoreCase) >= 0;

    // ------------------------------------------------------------------ 3. decoración
    public static void Decorar(bool avisar)
    {
        var d = Cargar();
        foreach (var n in new[] { RAIZ_DECO, RAIZ_LUCES, RAIZ_ALFOMBRAS })
        {
            var viejo = GameObject.Find(n);
            if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        }
        var raiz = new GameObject(RAIZ_DECO); Undo.RegisterCreatedObjectUndo(raiz, "Decorar funeraria");
        var nombres = d.pisos.ToDictionary(p => p.id, p => p.nombre);
        var cache = new Dictionary<string, GameObject>();
        int puestos = 0, faltan = 0;

        foreach (var it in d.items)
        {
            var asset = BuscarAsset(it.asset, cache);
            if (asset == null) { Debug.LogWarning("[Funeraria] No encontré el asset " + it.asset); faltan++; continue; }
            var grupo = Grupo(Grupo(raiz.transform, nombres[it.piso]), it.zona);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, grupo);
            go.transform.SetPositionAndRotation(new Vector3(it.x, it.y, it.z), Quaternion.Euler(0f, it.yaw, 0f));

            bool esOficina = !it.asset.StartsWith("P_");
            if (esOficina) Recolorear(go);
            // apoyar exactamente sobre la superficie (por si el pivote no está en la base)
            var b = BoundsMundo(go);
            if (!it.fijo && b.size != Vector3.zero)
            {
                float dy = it.y - b.min.y;
                if (Mathf.Abs(dy) < 1.0f) go.transform.position += new Vector3(0, dy, 0);
            }
            if (esOficina && it.collider && go.GetComponentInChildren<Collider>() == null) ColliderCaja(go);
            Estatico(go);
            puestos++;
        }

        // luces
        var luces = new GameObject(RAIZ_LUCES); Undo.RegisterCreatedObjectUndo(luces, "Decorar funeraria");
        int nl = 0;
        foreach (var l in d.luces)
        {
            var g = new GameObject($"Luz_{l.piso}_{nl++:00}");
            g.transform.SetParent(Grupo(luces.transform, nombres[l.piso]), false);
            g.transform.position = new Vector3(l.x, l.y, l.z);
            var li = g.AddComponent<Light>();
            li.type = LightType.Point;
            li.color = l.fuego ? new Color(1f, 0.62f, 0.34f) : new Color(1f, 0.80f, 0.56f);
            li.intensity = l.intensidad;
            li.range = l.rango;
            li.shadows = LightShadows.None;                 // sin sombras = barato
            li.lightmapBakeType = LightmapBakeType.Realtime;
            if (l.parpadeo)
            {
                var p = g.AddComponent<ParpadeoLuz>();
                p.fuego = l.fuego;
            }
        }

        // alfombras y pisos superpuestos
        var alf = new GameObject(RAIZ_ALFOMBRAS); Undo.RegisterCreatedObjectUndo(alf, "Decorar funeraria");
        CrearCarpetas();
        int na = 0;
        foreach (var a in d.alfombras)
        {
            var mesh = MallaAlfombra(a, na);
            var g = new GameObject($"{a.material}_{a.piso}_{na:00}");
            g.transform.SetParent(Grupo(alf.transform, nombres[a.piso]), false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = Mat(a.material == "Alfombra" ? "Alfombra" : a.material);
            r.shadowCastingMode = ShadowCastingMode.Off;
            Estatico(g);
            na++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Funeraria] Decoración: {puestos} objetos, {nl} luces, {na} alfombras. Faltantes: {faltan}");
        if (avisar) EditorUtility.DisplayDialog("Funeraria", $"Colocados {puestos} objetos, {nl} luces y {na} alfombras." + (faltan > 0 ? $"\n{faltan} assets no encontrados (ver Consola)." : ""), "OK");
    }

    static GameObject BuscarAsset(string nombre, Dictionary<string, GameObject> cache)
    {
        if (cache.TryGetValue(nombre, out var g)) return g;
        GameObject r = null;
        if (nombre.StartsWith("P_"))
        {
            r = AssetDatabase.LoadAssetAtPath<GameObject>($"{BASE}/Prefabs/{nombre}.prefab");
            if (r == null) { TerrorAssetsSetup.CrearPrefabs(); r = AssetDatabase.LoadAssetAtPath<GameObject>($"{BASE}/Prefabs/{nombre}.prefab"); }
        }
        else
        {
            foreach (var guid in AssetDatabase.FindAssets(nombre + " t:Model"))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(p) == nombre) { r = AssetDatabase.LoadAssetAtPath<GameObject>(p); break; }
            }
        }
        cache[nombre] = r;
        return r;
    }

    static Transform Grupo(Transform padre, string nombre)
    {
        var t = padre.Find(nombre);
        if (t != null) return t;
        var g = new GameObject(nombre);
        g.transform.SetParent(padre, false);
        return g.transform;
    }

    static Bounds BoundsMundo(GameObject go)
    {
        var rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds();
        var b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    static void ColliderCaja(GameObject go)
    {
        var inv = go.transform.worldToLocalMatrix;
        bool primero = true; var b = new Bounds();
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds; var m = inv * mf.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                var p = m.MultiplyPoint3x4(new Vector3(i % 2 == 0 ? mb.min.x : mb.max.x, (i / 2) % 2 == 0 ? mb.min.y : mb.max.y, i < 4 ? mb.min.z : mb.max.z));
                if (primero) { b = new Bounds(p, Vector3.zero); primero = false; } else b.Encapsulate(p);
            }
        }
        if (primero) return;
        var bc = go.AddComponent<BoxCollider>();
        bc.center = b.center; bc.size = b.size;
    }

    static void Estatico(GameObject go)
    {
        var f = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
        foreach (var t in go.GetComponentsInChildren<Transform>(true))
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, GameObjectUtility.GetStaticEditorFlags(t.gameObject) | f);
    }

    /// Cambia los materiales de los muebles de oficina por colores planos de la paleta (por nombre del material).
    static void Recolorear(GameObject go)
    {
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = Mat(ColorPara(mats[i] != null ? mats[i].name : "", i));
            r.sharedMaterials = mats;
        }
    }

    static string ColorPara(string nombre, int i)
    {
        var n = nombre.ToLowerInvariant();
        if (n.Contains("screen") || n.Contains("pantalla")) return "Pal_Brillo";
        if (n.Contains("btn") || n.Contains("boton") || n.Contains("botones")) return "Pal_MaderaClara";
        if (n.Contains("wood") || n.Contains("madera") || n.Contains("marco")) return "Pal_MaderaOscura";
        if (n.Contains("fabric") || n.Contains("cojin") || n.Contains("azul")) return "Pal_Marron";
        if (n.Contains("porcelain") || n.Contains("enamel") || n.Contains("hojas") || n.Contains("jug") || n.Contains("imagen")) return "Pal_Hueso";
        if (n.Contains("mirror") || n.Contains("cabinet") || n.Contains("microwave")) return "Pal_Medio";
        if (n.Contains("plastic") || n.Contains("dark") || n.Contains("glass") || n.Contains("bocina")) return "Pal_Negro";
        if (n.Contains("metal") || n.Contains("brushed")) return "Pal_Marron";
        if (n.Contains("tapa")) return new[] { "Pal_Marron", "Pal_MaderaOscura", "Pal_Medio", "Pal_MaderaClara" }[System.Math.Abs(n.GetHashCode()) % 4];
        return i % 2 == 0 ? "Pal_Medio" : "Pal_MaderaOscura";
    }

    static Mesh MallaAlfombra(Alfombra a, int idx)
    {
        float x0 = Mathf.Min(a.x0, a.x1), x1 = Mathf.Max(a.x0, a.x1), z0 = Mathf.Min(a.z0, a.z1), z1 = Mathf.Max(a.z0, a.z1);
        var v = new[] { new Vector3(x0, a.y, z0), new Vector3(x0, a.y, z1), new Vector3(x1, a.y, z1), new Vector3(x1, a.y, z0) };
        Vector2[] uv;
        if (a.material == "Alfombra")
        {
            // U a lo largo (se repite cada 2 m), V cruza el ancho (bordes a los lados)
            if (a.eje == "z") uv = new[] { new Vector2(z0 / 2f, 0), new Vector2(z1 / 2f, 0), new Vector2(z1 / 2f, 1), new Vector2(z0 / 2f, 1) };
            else uv = new[] { new Vector2(x0 / 2f, 0), new Vector2(x0 / 2f, 1), new Vector2(x1 / 2f, 1), new Vector2(x1 / 2f, 0) };
        }
        else uv = v.Select(p => new Vector2(p.x / 2f, p.z / 2f)).ToArray();
        var m = new Mesh { name = $"Alfombra_{a.piso}_{idx:00}" };
        m.vertices = v; m.uv = uv; m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        m.normals = Enumerable.Repeat(Vector3.up, 4).ToArray();
        m.RecalculateTangents(); m.RecalculateBounds();
        var ruta = $"{GEN}/{m.name}.asset";
        var viejo = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (viejo != null) { EditorUtility.CopySerialized(m, viejo); return viejo; }
        AssetDatabase.CreateAsset(m, ruta);
        return m;
    }

    // ------------------------------------------------------------------ 4. ambiente
    public static void Ambiente(bool avisar)
    {
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.016f;
        RenderSettings.fogColor = new Color(0.16f, 0.13f, 0.10f);
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.30f, 0.24f);

        CrearCarpetas();
        var ruta = BASE + "/Materiales/VP_Funeraria.asset";
        if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ruta) != null) AssetDatabase.DeleteAsset(ruta);   // se regenera con los valores actuales
        VolumeProfile perfil;
        {
            perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, ruta);
            var bloom = perfil.Add<Bloom>(true); bloom.threshold.Override(0.95f); bloom.intensity.Override(0.9f); bloom.tint.Override(new Color(1f, 0.82f, 0.58f));
            var vig = perfil.Add<Vignette>(true); vig.intensity.Override(0.32f); vig.color.Override(new Color(0.06f, 0.04f, 0.02f));
            var ca = perfil.Add<ColorAdjustments>(true); ca.saturation.Override(-22f); ca.contrast.Override(14f); ca.colorFilter.Override(new Color(1f, 0.93f, 0.82f)); ca.postExposure.Override(0.45f);
            var tm = perfil.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var fg = perfil.Add<FilmGrain>(true); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.22f);
            foreach (var c in perfil.components) AssetDatabase.AddObjectToAsset(c, perfil);
            EditorUtility.SetDirty(perfil);
            AssetDatabase.SaveAssets();
        }
        var vol = GameObject.Find("Ambiente_PostProceso");
        if (vol == null) { vol = new GameObject("Ambiente_PostProceso"); Undo.RegisterCreatedObjectUndo(vol, "Ambiente"); }
        var v = vol.GetComponent<Volume>() ?? vol.AddComponent<Volume>();
        v.isGlobal = true; v.priority = 1; v.sharedProfile = perfil;

        foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var data = cam.GetUniversalAdditionalCameraData();
            if (data != null) { Undo.RecordObject(data, "Ambiente"); data.renderPostProcessing = true; }
        }
        Debug.Log("[Funeraria] Ambiente aplicado: niebla, luz ambiente y post-proceso (VP_Funeraria).");
        if (avisar) EditorUtility.DisplayDialog("Funeraria", "Ambiente aplicado.\nNiebla y colores en Window > Rendering > Lighting > Environment; post-proceso en el objeto Ambiente_PostProceso.", "OK");
    }


    // ------------------------------------------------------------------ brillo rápido
    [MenuItem(MENU + "Iluminación: subir brillo 25%", false, 30)]
    static void Mas() => Escalar(1.25f);
    [MenuItem(MENU + "Iluminación: bajar brillo 20%", false, 31)]
    static void Menos() => Escalar(0.8f);
    static void Escalar(float f)
    {
        int n = 0;
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var r = l.transform.root.name;
            if (r != RAIZ_LUCES && r != RAIZ_DECO) continue;
            Undo.RecordObject(l, "Brillo"); l.intensity *= f; n++;
            var p = l.GetComponent<ParpadeoLuz>(); if (p != null) Undo.RecordObject(p, "Brillo");
        }
        RenderSettings.ambientLight *= Mathf.Sqrt(f);
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log($"[Funeraria] {n} luces x{f}. Luz ambiente ajustada.");
    }


    // ------------------------------------------------------------------ 6. escaleras transitables
    [MenuItem(MENU + "6. Arreglar escaleras (peldaños de 20 cm + rampa invisible)", false, 16)]
    static void MenuEscaleras() { if (Preparar()) { Escaleras(true); GuardarEscena(); } }

    /// Reconstruye cada tramo: peldaños de ~20 cm (el CharacterController sube hasta 30 cm), arranque al ras
    /// del piso y llegada exacta al borde del descanso o de la losa superior. Añade una rampa invisible
    /// (BoxCollider) sobre las narices de los peldaños para que el personaje suba y baje sin trabarse.
    public static void Escaleras(bool avisar)
    {
        var d = Cargar();
        if (d.escaleras == null) return;
        var porNombre = new Dictionary<string, UnityEngine.ProBuilder.ProBuilderMesh>();
        foreach (var pb in UnityEngine.Object.FindObjectsByType<UnityEngine.ProBuilder.ProBuilderMesh>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (!porNombre.ContainsKey(pb.gameObject.name)) porNombre[pb.gameObject.name] = pb;
        var mat = Mat("TablonOscuro");
        int ok = 0; var faltan = new List<string>();
        foreach (var e in d.escaleras)
        {
            if (!porNombre.TryGetValue(e.nombre, out var pb)) { faltan.Add(e.nombre); continue; }
            var go = pb.gameObject;
            // la forma paramétrica de ProBuilder (interna) reconstruiría la escalera vieja: se quita
            foreach (var c in go.GetComponents<Component>())
                if (c != null && c.GetType().Name == "ProBuilderShape") Undo.DestroyObjectImmediate(c);
            Undo.RecordObject(pb, "Escaleras");
            Undo.RecordObject(go.transform, "Escaleras");

            int n = Mathf.Max(1, e.peldanos);
            float L = e.hasta - e.desde, H = e.y1 - e.y0, t = L / n, r = H / n;
            bool ejeX = e.eje == "x";
            Func<float, float, float, Vector3> W = (run, lat, y) => ejeX ? new Vector3(run, y, lat) : new Vector3(lat, y, run);
            Vector3 avance = ejeX ? Vector3.right : Vector3.forward;
            Vector3 lado = ejeX ? Vector3.forward : Vector3.right;      // a0 -> a1
            var pos = new List<Vector3>(); var uvs = new List<Vector2>(); var caras = new List<UnityEngine.ProBuilder.Face>();
            for (int i = 1; i <= n; i++)
            {
                float r0 = e.desde + (i - 1) * t, r1 = e.desde + i * t, yTop = e.y0 + i * r, yPrev = e.y0 + (i - 1) * r;
                QuadEsc(pos, uvs, caras, new[] { W(r0, e.a0, yTop), W(r1, e.a0, yTop), W(r1, e.a1, yTop), W(r0, e.a1, yTop) }, Vector3.up, e.y0);              // huella
                QuadEsc(pos, uvs, caras, new[] { W(r0, e.a0, yPrev), W(r0, e.a0, yTop), W(r0, e.a1, yTop), W(r0, e.a1, yPrev) }, -avance, e.y0);            // contrahuella
                QuadEsc(pos, uvs, caras, new[] { W(r0, e.a0, e.y0), W(r0, e.a0, yTop), W(r1, e.a0, yTop), W(r1, e.a0, e.y0) }, -lado, e.y0);                // costado a0
                QuadEsc(pos, uvs, caras, new[] { W(r0, e.a1, e.y0), W(r0, e.a1, yTop), W(r1, e.a1, yTop), W(r1, e.a1, e.y0) }, lado, e.y0);                 // costado a1
            }
            QuadEsc(pos, uvs, caras, new[] { W(e.hasta, e.a0, e.y0), W(e.hasta, e.a0, e.y1), W(e.hasta, e.a1, e.y1), W(e.hasta, e.a1, e.y0) }, avance, e.y0); // fondo
            QuadEsc(pos, uvs, caras, new[] { W(e.desde, e.a0, e.y0), W(e.hasta, e.a0, e.y0), W(e.hasta, e.a1, e.y0), W(e.desde, e.a1, e.y0) }, Vector3.down, e.y0); // base

            var inv = go.transform.worldToLocalMatrix;
            var local = pos.Select(p => inv.MultiplyPoint3x4(p)).ToList();
            pb.RebuildWithPositionsAndFaces(local, caras);
            foreach (var f in pb.faces) { f.manualUV = true; f.submeshIndex = 0; }
            pb.textures = uvs;
            var mr = go.GetComponent<MeshRenderer>();
            Undo.RecordObject(mr, "Escaleras");
            mr.sharedMaterials = new[] { mat };
            pb.ToMesh();
            pb.Refresh();
            EditorUtility.SetDirty(pb);

            // rampa invisible sobre la línea de narices: de (desde - t, y0) a (hasta - t, y1)
            var vieja = go.transform.Find("Rampa_Colision");
            if (vieja != null) Undo.DestroyObjectImmediate(vieja.gameObject);
            var rampa = new GameObject("Rampa_Colision");
            Undo.RegisterCreatedObjectUndo(rampa, "Escaleras");
            rampa.transform.SetParent(go.transform, true);
            float latC = (e.a0 + e.a1) / 2f, ancho = Mathf.Abs(e.a1 - e.a0);
            Vector3 p0 = W(e.desde - t, latC, e.y0), p1 = W(e.hasta - t, latC, e.y1);
            Vector3 dir = (p1 - p0).normalized;
            Vector3 normal = Vector3.Cross(dir, ejeX ? Vector3.forward : Vector3.left).normalized;
            if (normal.y < 0) normal = -normal;
            const float grosor = 0.2f;
            rampa.transform.position = (p0 + p1) / 2f - normal * (grosor / 2f);
            rampa.transform.rotation = Quaternion.LookRotation(dir, normal);
            var bc = rampa.AddComponent<BoxCollider>();
            bc.size = new Vector3(ancho, grosor, (p1 - p0).magnitude);
            ok++;
            Debug.Log($"[Funeraria] {e.nombre}: {n} peldaños de {r * 100f:0.0} cm, huella {t * 100f:0} cm, pendiente {Mathf.Atan2(H, L) * Mathf.Rad2Deg:0.0}°");
        }
        var msg = $"Escaleras ajustadas: {ok}." + (faltan.Count > 0 ? "\nNo encontradas: " + string.Join(", ", faltan) : "");
        Debug.Log("[Funeraria] " + msg);
        if (avisar) EditorUtility.DisplayDialog("Funeraria", msg + "\n\nPeldaños de ~20 cm (el personaje sube hasta 30 cm) y rampa invisible en cada tramo.", "OK");
    }

    static void QuadEsc(List<Vector3> pos, List<Vector2> uvs, List<UnityEngine.ProBuilder.Face> caras, Vector3[] v, Vector3 nDeseada, float yBase)
    {
        var n = Vector3.Cross(v[1] - v[0], v[2] - v[0]);
        if (n.sqrMagnitude < 1e-10f) return;                         // cara degenerada
        if (Vector3.Dot(n, nDeseada) < 0) Array.Reverse(v);
        int b0 = pos.Count;
        foreach (var w in v)
        {
            pos.Add(w);
            Vector2 uv;
            if (Mathf.Abs(nDeseada.y) >= 0.5f) uv = new Vector2(w.x, w.z) / 2f;
            else if (Mathf.Abs(nDeseada.x) > Mathf.Abs(nDeseada.z)) uv = new Vector2((nDeseada.x > 0 ? -w.z : w.z) / 2f, (w.y - yBase) / 2f);
            else uv = new Vector2((nDeseada.z > 0 ? w.x : -w.x) / 2f, (w.y - yBase) / 2f);
            uvs.Add(uv);
        }
        caras.Add(new UnityEngine.ProBuilder.Face(new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 }));
    }

    // ------------------------------------------------------------------ 5. techo del piso 4 (ProBuilder)
    [MenuItem(MENU + "5. Techo del piso 4 (ProBuilder)", false, 15)]
    static void MenuTecho() { if (Preparar()) { Techo(true); GuardarEscena(); } }

    public static void Techo(bool avisar)
    {
        var d = Cargar();
        if (d.techo == null || d.techo.Length == 0) return;
        var viejo = GameObject.Find(RAIZ_TECHO);
        if (viejo != null) Undo.DestroyObjectImmediate(viejo);
        var raiz = new GameObject(RAIZ_TECHO); Undo.RegisterCreatedObjectUndo(raiz, "Techo");
        foreach (var p in d.techo)
        {
            var pos = new List<Vector3>(); var uvs = new List<Vector2>();
            var caras = new List<UnityEngine.ProBuilder.Face>(); var mats = new List<string>();
            if (p.tipo == "cuatroAguas") CuatroAguas(p, pos, uvs, caras, mats); else Caja(p, pos, uvs, caras, mats);
            var pb = UnityEngine.ProBuilder.ProBuilderMesh.Create(pos, caras);
            pb.gameObject.name = p.nombre;
            pb.transform.SetParent(raiz.transform, false);
            var lista = new List<Material>();
            var fs = pb.faces;
            for (int i = 0; i < fs.Count; i++)
            {
                var m = Mat(mats[i]);
                int k = lista.IndexOf(m);
                if (k < 0) { lista.Add(m); k = lista.Count - 1; }
                fs[i].submeshIndex = k;
                fs[i].manualUV = true;
            }
            pb.textures = uvs;
            pb.GetComponent<MeshRenderer>().sharedMaterials = lista.ToArray();
            pb.ToMesh();
            pb.Refresh();
            Estatico(pb.gameObject);
        }
        Debug.Log($"[Funeraria] Techo del piso 4: {d.techo.Length} piezas ProBuilder en {RAIZ_TECHO}.");
        if (avisar) EditorUtility.DisplayDialog("Funeraria", $"Techo creado: {d.techo.Length} piezas ProBuilder (editables) en {RAIZ_TECHO}.", "OK");
    }

    static void Caja(PiezaTecho p, List<Vector3> pos, List<Vector2> uvs, List<UnityEngine.ProBuilder.Face> caras, List<string> mats)
    {
        float x0 = p.x0, y0 = p.y0, z0 = p.z0, x1 = p.x1, y1 = p.y1, z1 = p.z1;
        Cara(p, pos, uvs, caras, mats, new[] { new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1) }, Vector3.right);
        Cara(p, pos, uvs, caras, mats, new[] { new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0) }, Vector3.left);
        Cara(p, pos, uvs, caras, mats, new[] { new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0) }, Vector3.up);
        Cara(p, pos, uvs, caras, mats, new[] { new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1) }, Vector3.down);
        Cara(p, pos, uvs, caras, mats, new[] { new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1) }, Vector3.forward);
        Cara(p, pos, uvs, caras, mats, new[] { new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0) }, Vector3.back);
    }

    static void CuatroAguas(PiezaTecho p, List<Vector3> pos, List<Vector2> uvs, List<UnityEngine.ProBuilder.Face> caras, List<string> mats)
    {
        float x0 = p.x0, x1 = p.x1, z0 = p.z0, z1 = p.z1, y = p.y0, yt = p.y0 + p.alto;
        float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f, lx = x1 - x0, lz = z1 - z0;
        Vector3 A = new Vector3(x0, y, z0), B = new Vector3(x1, y, z0), C = new Vector3(x1, y, z1), Dd = new Vector3(x0, y, z1);
        Vector3 R1, R2;
        var centro = new Vector3(cx, y + p.alto * 0.3f, cz);
        if (lz >= lx)
        {
            R1 = new Vector3(cx, yt, z0 + lx / 2f); R2 = new Vector3(cx, yt, z1 - lx / 2f);
            Cara(p, pos, uvs, caras, mats, new[] { A, B, R1 }, Dir(centro, A, B, R1));
            Cara(p, pos, uvs, caras, mats, new[] { C, Dd, R2 }, Dir(centro, C, Dd, R2));
            Cara(p, pos, uvs, caras, mats, new[] { B, C, R2, R1 }, Dir(centro, B, C, R2));
            Cara(p, pos, uvs, caras, mats, new[] { Dd, A, R1, R2 }, Dir(centro, Dd, A, R1));
        }
        else
        {
            R1 = new Vector3(x0 + lz / 2f, yt, cz); R2 = new Vector3(x1 - lz / 2f, yt, cz);
            Cara(p, pos, uvs, caras, mats, new[] { Dd, A, R1 }, Dir(centro, Dd, A, R1));
            Cara(p, pos, uvs, caras, mats, new[] { B, C, R2 }, Dir(centro, B, C, R2));
            Cara(p, pos, uvs, caras, mats, new[] { A, B, R2, R1 }, Dir(centro, A, B, R2));
            Cara(p, pos, uvs, caras, mats, new[] { C, Dd, R1, R2 }, Dir(centro, C, Dd, R1));
        }
        Cara(p, pos, uvs, caras, mats, new[] { A, B, C, Dd }, Vector3.down);
    }

    static Vector3 Dir(Vector3 centro, Vector3 a, Vector3 b, Vector3 c) => ((a + b + c) / 3f - centro).normalized;

    static void Cara(PiezaTecho p, List<Vector3> pos, List<Vector2> uvs, List<UnityEngine.ProBuilder.Face> caras, List<string> mats, Vector3[] v, Vector3 nDeseada)
    {
        var n = Vector3.Cross(v[1] - v[0], v[2] - v[0]);
        if (Vector3.Dot(n, nDeseada) < 0) Array.Reverse(v);
        bool letrero = !string.IsNullOrEmpty(p.frente) && ((p.frente == "S" && nDeseada.z < -0.9f) || (p.frente == "N" && nDeseada.z > 0.9f));
        int b0 = pos.Count;
        foreach (var w in v)
        {
            pos.Add(w);
            Vector2 uv;
            if (letrero)
            {
                float u = (w.x - p.x0) / (p.x1 - p.x0);
                uv = new Vector2(p.frente == "S" ? u : 1f - u, (w.y - p.y0) / (p.y1 - p.y0));
            }
            else if (Mathf.Abs(nDeseada.y) >= 0.5f) uv = new Vector2(w.x, w.z) / 2f;
            else if (Mathf.Abs(nDeseada.x) > Mathf.Abs(nDeseada.z)) uv = new Vector2((nDeseada.x > 0 ? -w.z : w.z) / 2f, (w.y - 0.25f) / 4f);
            else uv = new Vector2((nDeseada.z > 0 ? w.x : -w.x) / 2f, (w.y - 0.25f) / 4f);
            uvs.Add(uv);
        }
        caras.Add(new UnityEngine.ProBuilder.Face(v.Length == 4 ? new[] { b0, b0 + 1, b0 + 2, b0, b0 + 2, b0 + 3 } : new[] { b0, b0 + 1, b0 + 2 }));
        string mat = letrero ? "Funeraria" : nDeseada.y > 0.5f ? p.arriba : nDeseada.y < -0.5f ? p.abajo : p.lados;
        if (p.tipo == "cuatroAguas" && nDeseada.y > -0.5f) mat = p.arriba;
        mats.Add(mat);
    }

    // ------------------------------------------------------------------ utilidades de materiales
    static readonly Dictionary<string, Material> cacheMat = new Dictionary<string, Material>();

    static Material Mat(string corto)
    {
        if (cacheMat.TryGetValue(corto, out var m) && m != null) return m;
        m = AssetDatabase.LoadAssetAtPath<Material>($"{MATS}/M_Esc_{corto}.mat");
        if (m == null) { CrearMateriales(); m = AssetDatabase.LoadAssetAtPath<Material>($"{MATS}/M_Esc_{corto}.mat"); }
        if (m == null) m = MaterialEscenario(corto, true);
        cacheMat[corto] = m;
        return m;
    }

    static Material MaterialEscenario(string corto, bool crear)
    {
        var ruta = $"{MATS}/M_Esc_{corto}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null && crear)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, ruta);
        }
        return m;
    }

    static Material Plano(string nombre, string hex)
    {
        var m = MaterialEscenario("Pal_" + nombre, true);
        m.SetColor("_BaseColor", HexColor(hex));
        m.SetTexture("_BaseMap", null);
        m.SetFloat("_Smoothness", 0.18f);
        m.SetFloat("_Metallic", 0f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Color HexColor(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

    static string NombreCorto(string texNombre)
    {
        // T_Piso_PiedraHollin_A -> PiedraHollin ; T_Alfombra_A -> Alfombra ; T_Muro_TapizFriso_A -> TapizFriso
        var s = texNombre.Substring(0, texNombre.Length - 2);
        var partes = s.Split('_');
        return partes[partes.Length - 1];
    }

    static void CrearCarpetas()
    {
        foreach (var c in new[] { BASE + "/Materiales", MATS, GEN, BASE + "/Datos" })
        {
            if (AssetDatabase.IsValidFolder(c)) continue;
            AssetDatabase.CreateFolder(Path.GetDirectoryName(c).Replace('\\', '/'), Path.GetFileName(c));
        }
    }
}
