// =====================================================================================
//  Caricaturas Siniestras - Organizador y optimizador del proyecto
//  Menú:  Caricaturas Siniestras > ...
//
//  1. Analizar (solo reporte)       -> no cambia nada; escribe Reporte_Organizacion.txt
//  2. Organizar y limpiar           -> quita duplicados, mueve basura FUERA de Assets
//                                      (_Respaldo_Limpieza/, nada se borra) y ordena
//                                      todo en Assets/_Juego/... conservando referencias.
//  3. Optimizar importación         -> texturas y modelos con ajustes de rendimiento.
//  4. Escena Mapa en Build Settings
//
//  Seguro: los movimientos usan AssetDatabase.MoveAsset (conserva GUID / referencias).
//  Recomendado: hacer commit en Git antes de ejecutar el paso 2.
// =====================================================================================
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OrganizadorProyecto
{
    const string MENU = "Caricaturas Siniestras/";
    const string RAIZ = "Assets/_Juego";
    const string RESPALDO = "_Respaldo_Limpieza";      // en la raíz del proyecto (fuera de Assets)
    const string FUENTES_BLEND = "Fuentes_Blender";    // .blend originales (fuera de Assets)
    const string DOCS = "Documentacion";               // renders / imágenes de referencia

    // Carpetas de trabajo que se organizan
    static readonly string[] Origenes = { "Assets/Alejo", "Assets/Daniel", "Assets/Marco", "Assets/Nico", "Assets/Steph" };
    // Plantilla de Unity que no se usa en el juego
    static readonly string[] Plantilla = { "Assets/TutorialInfo", "Assets/Readme.asset" };

    static readonly HashSet<string> TextoYaml = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { ".unity", ".prefab", ".mat", ".controller", ".anim", ".asset", ".overrideController", ".mask", ".playable", ".physicMaterial", ".lighting", ".spriteatlas", ".mixer", ".signal", ".preset" };
    static readonly HashSet<string> ExtBasura = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { ".blend1", ".blend2", ".py", ".pyc", ".tres", ".usdc", ".usda", ".mtlx", ".tmp", ".bak", ".orig" };
    static readonly HashSet<string> ExtTextura = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { ".png", ".jpg", ".jpeg", ".tga", ".psd", ".tif", ".tiff", ".exr", ".hdr", ".bmp" };
    static readonly HashSet<string> ExtModelo = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    { ".fbx", ".obj", ".blend", ".dae", ".3ds", ".gltf", ".glb" };

    static readonly Regex RxGuid = new Regex(@"guid: ([0-9a-f]{32})", RegexOptions.Compiled);

    // ------------------------------------------------------------------ plan
    class Plan
    {
        public Dictionary<string, string> RemapGuid = new Dictionary<string, string>();   // guidDuplicado -> guidConservado
        public List<string> Duplicados = new List<string>();                              // rutas a respaldo
        public List<KeyValuePair<string, string>> Basura = new List<KeyValuePair<string, string>>(); // ruta -> carpeta destino (fuera de Assets)
        public List<KeyValuePair<string, string>> Mover = new List<KeyValuePair<string, string>>();  // ruta -> nueva ruta
        public List<string> Notas = new List<string>();
        public string EscenaPrincipal;
    }

    static string ProjectRoot => Directory.GetParent(Application.dataPath).FullName;
    static string Abs(string assetPath) => Path.Combine(ProjectRoot, assetPath);

    static IEnumerable<string> ArchivosEn(string carpeta)
    {
        if (!Directory.Exists(Abs(carpeta))) yield break;
        foreach (var f in Directory.GetFiles(Abs(carpeta), "*", SearchOption.AllDirectories))
        {
            if (f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
            var rel = f.Substring(ProjectRoot.Length + 1).Replace('\\', '/');
            if (rel.Split('/').Any(p => p.EndsWith("~") || p.StartsWith("."))) continue;   // Unity las ignora
            yield return rel;
        }
    }

    /// guid -> número de referencias desde archivos de texto YAML de todo Assets
    static Dictionary<string, int> ContarReferencias(out Dictionary<string, List<string>> quienReferencia)
    {
        var conteo = new Dictionary<string, int>();
        quienReferencia = new Dictionary<string, List<string>>();
        foreach (var f in ArchivosEn("Assets").Where(p => TextoYaml.Contains(Path.GetExtension(p))))
        {
            string txt;
            try { txt = File.ReadAllText(Abs(f)); } catch { continue; }
            if (txt.Length > 0 && txt[0] != '%') continue;    // binario
            var propio = AssetDatabase.AssetPathToGUID(f);
            foreach (Match m in RxGuid.Matches(txt))
            {
                var g = m.Groups[1].Value;
                if (g == propio) continue;
                conteo[g] = conteo.TryGetValue(g, out var c) ? c + 1 : 1;
                if (!quienReferencia.TryGetValue(g, out var l)) quienReferencia[g] = l = new List<string>();
                if (!l.Contains(f)) l.Add(f);
            }
        }
        return conteo;
    }

    static string Hash(string path)
    {
        using (var md5 = MD5.Create())
        using (var s = File.OpenRead(Abs(path)))
            return BitConverter.ToString(md5.ComputeHash(s)).Replace("-", "") + "_" + new FileInfo(Abs(path)).Length;
    }

    static Plan ConstruirPlan()
    {
        var plan = new Plan();
        var refs = ContarReferencias(out var quien);
        Func<string, int> Refs = p => { int c; return refs.TryGetValue(AssetDatabase.AssetPathToGUID(p), out c) ? c : 0; };

        var archivos = Origenes.SelectMany(ArchivosEn).ToList();

        // ---- 1. duplicados exactos (mismo contenido)
        var grupos = archivos.Where(a => !TextoEsEscena(a) && Path.GetExtension(a).ToLower() != ".cs")
                             .GroupBy(Hash).Where(g => g.Count() > 1);
        var eliminados = new HashSet<string>();
        foreach (var g in grupos)
        {
            var orden = g.OrderByDescending(Refs).ThenBy(p => p.Length).ToList();
            var conservar = orden[0];
            var gK = AssetDatabase.AssetPathToGUID(conservar);
            foreach (var d in orden.Skip(1))
            {
                var gD = AssetDatabase.AssetPathToGUID(d);
                if (string.IsNullOrEmpty(gD) || string.IsNullOrEmpty(gK)) continue;
                plan.RemapGuid[gD] = gK;
                plan.Duplicados.Add(d);
                eliminados.Add(d);
                plan.Notas.Add($"DUPLICADO  {d}  ->  se conserva {conservar}  (refs reasignadas: {Refs(d)})");
            }
        }

        // ---- 2. basura / fuentes que no deben estar en Assets (solo si nadie las referencia)
        foreach (var a in archivos.Where(x => !eliminados.Contains(x)))
        {
            var ext = Path.GetExtension(a);
            var nombre = Path.GetFileName(a);
            bool sinRefs = Refs(a) == 0;
            string destino = null;
            if (ExtBasura.Contains(ext)) destino = RESPALDO;
            else if (ext.Equals(".blend", StringComparison.OrdinalIgnoreCase) && sinRefs) destino = FUENTES_BLEND;
            else if (sinRefs && (ext.Equals(".obj", StringComparison.OrdinalIgnoreCase) || ext.Equals(".mtl", StringComparison.OrdinalIgnoreCase)) && a.Contains("/OBJ/")) destino = RESPALDO;
            else if (sinRefs && ExtTextura.Contains(ext) && a.Contains("/Renders/")) destino = DOCS;
            else if (sinRefs && ExtTextura.Contains(ext) && Regex.IsMatch(nombre, "(NormalDX|Displacement|_Height)", RegexOptions.IgnoreCase)) destino = RESPALDO;
            else if (sinRefs && nombre.StartsWith("Office_Assets_All_Combined", StringComparison.OrdinalIgnoreCase)) destino = RESPALDO;
            if (destino != null)
            {
                plan.Basura.Add(new KeyValuePair<string, string>(a, destino));
                eliminados.Add(a);
                plan.Notas.Add($"FUERA DE ASSETS ({destino})  {a}");
            }
        }
        foreach (var p in Plantilla)
        {
            bool existe = AssetDatabase.IsValidFolder(p) || File.Exists(Abs(p));
            if (!existe) continue;
            var archivosP = AssetDatabase.IsValidFolder(p) ? ArchivosEn(p).ToList() : new List<string> { p };
            bool usado = archivosP.Any(f => (quien.TryGetValue(AssetDatabase.AssetPathToGUID(f), out var l) ? l : new List<string>())
                                            .Any(r => !r.StartsWith("Assets/TutorialInfo") && r != "Assets/Readme.asset"));
            if (usado) { plan.Notas.Add($"SE CONSERVA (en uso) {p}"); continue; }
            foreach (var f in archivosP) { plan.Basura.Add(new KeyValuePair<string, string>(f, RESPALDO)); }
            plan.Notas.Add($"PLANTILLA DE UNITY -> {RESPALDO}  {p}");
        }

        // ---- 3. organización en Assets/_Juego
        var escenas = archivos.Where(x => !eliminados.Contains(x) && TextoEsEscena(x)).ToList();
        plan.EscenaPrincipal = escenas.FirstOrDefault(e => e == "Assets/Alejo/Mapa.unity")
                               ?? escenas.Where(e => Path.GetFileNameWithoutExtension(e).StartsWith("Mapa", StringComparison.OrdinalIgnoreCase))
                                         .OrderByDescending(e => new FileInfo(Abs(e)).Length).FirstOrDefault();
        var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in archivos.Where(x => !eliminados.Contains(x)))
        {
            var destino = DestinoPara(a, plan.EscenaPrincipal);
            if (destino == null || destino == a) continue;
            destino = Unica(destino, usados);
            usados.Add(destino);
            plan.Mover.Add(new KeyValuePair<string, string>(a, destino));
        }
        return plan;
    }

    static bool TextoEsEscena(string p) => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);

    static string Unica(string destino, HashSet<string> usados)
    {
        if (!usados.Contains(destino) && !File.Exists(Abs(destino))) return destino;
        var dir = Path.GetDirectoryName(destino).Replace('\\', '/');
        var n = Path.GetFileNameWithoutExtension(destino); var e = Path.GetExtension(destino);
        for (int i = 2; ; i++)
        {
            var c = $"{dir}/{n}_{i}{e}";
            if (!usados.Contains(c) && !File.Exists(Abs(c))) return c;
        }
    }

    static string Grupo(string a)
    {
        var n = Path.GetFileName(a);
        if (a.Contains("Office_Assets") && !Regex.IsMatch(n, "elevador|puerta", RegexOptions.IgnoreCase)) return "Oficina";
        if (n.StartsWith("Y Bot", StringComparison.OrdinalIgnoreCase) || Regex.IsMatch(n, "^Player", RegexOptions.IgnoreCase)) return "Personajes";
        if (Regex.IsMatch(n, "elevador|ascensor|asensor|puerta|visagra|bisagra|hoja_puerta|ventana", RegexOptions.IgnoreCase)) return "Arquitectura";
        if (Regex.IsMatch(a, "/Enem", RegexOptions.IgnoreCase)) return "Enemigos";
        if (Regex.IsMatch(n, "camera|camara", RegexOptions.IgnoreCase)) return "Camara";
        return "General";
    }

    static string DestinoPara(string a, string escenaPrincipal)
    {
        var ext = Path.GetExtension(a).ToLowerInvariant();
        var n = Path.GetFileName(a);
        if (ext == ".unity")
            return a == escenaPrincipal ? $"{RAIZ}/Escenas/{n}" : $"{RAIZ}/Escenas/Pruebas/{n}";
        if (ExtModelo.Contains(ext)) return $"{RAIZ}/Modelos/{Grupo(a)}/{n}";
        if (ext == ".mat") return $"{RAIZ}/Materiales/{Grupo(a)}/{n}";
        if (ext == ".prefab") return $"{RAIZ}/Prefabs/{Grupo(a)}/{n}";
        if (ext == ".controller" || ext == ".anim" || ext == ".overridecontroller" || ext == ".mask") return $"{RAIZ}/Animaciones/{Grupo(a)}/{n}";
        if (ext == ".cs") return $"{RAIZ}/Scripts/{Grupo(a)}/{n}";
        if (ExtTextura.Contains(ext))
        {
            // conservar subcarpetas a partir de "Texturas/" o "Textures/"
            var m = Regex.Match(a, "/(Texturas|Textures)/(.*)$", RegexOptions.IgnoreCase);
            if (m.Success) return $"{RAIZ}/Texturas/{(a.Contains("Office_Assets") ? "Oficina/" : "")}{m.Groups[2].Value}";
            return $"{RAIZ}/Texturas/{Grupo(a)}/{n}";
        }
        if (ext == ".shadergraph" || ext == ".shader" || ext == ".hlsl") return $"{RAIZ}/Shaders/{n}";
        if (ext == ".wav" || ext == ".mp3" || ext == ".ogg") return $"{RAIZ}/Audio/{Grupo(a)}/{n}";
        return $"{RAIZ}/Otros/{Grupo(a)}/{n}";
    }

    // ------------------------------------------------------------------ menú
    [MenuItem(MENU + "1. Analizar proyecto (solo reporte)", false, 1)]
    static void Analizar()
    {
        var plan = ConstruirPlan();
        var ruta = EscribirReporte(plan, false);
        EditorUtility.DisplayDialog("Análisis listo",
            $"Duplicados: {plan.Duplicados.Count}\nArchivos a sacar de Assets: {plan.Basura.Count}\nArchivos a reorganizar: {plan.Mover.Count}\n\nEscena principal detectada:\n{plan.EscenaPrincipal}\n\nDetalle en:\n{ruta}", "OK");
        EditorUtility.RevealInFinder(ruta);
    }

    [MenuItem(MENU + "2. Organizar y limpiar", false, 2)]
    static void Organizar()
    {
        if (!EditorUtility.DisplayDialog("Organizar y limpiar",
            "Se van a:\n• Reasignar referencias de archivos duplicados y sacarlos de Assets\n• Mover archivos que no son del juego a carpetas fuera de Assets\n• Reordenar todo en Assets/_Juego\n\nNada se borra (queda en _Respaldo_Limpieza).\nHaz COMMIT en Git antes. ¿Continuar?", "Sí, organizar", "Cancelar"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var abiertas = Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount)
                                 .Select(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).path)
                                 .Where(p => !string.IsNullOrEmpty(p)).ToList();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var plan = ConstruirPlan();
        var log = new StringBuilder();
        try
        {
            // a) reasignar GUIDs de duplicados en todos los archivos YAML
            if (plan.RemapGuid.Count > 0)
            {
                var yaml = ArchivosEn("Assets").Where(p => TextoYaml.Contains(Path.GetExtension(p))).ToList();
                for (int i = 0; i < yaml.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Reasignando referencias", yaml[i], (float)i / yaml.Count);
                    var full = Abs(yaml[i]);
                    var txt = File.ReadAllText(full);
                    if (txt.Length == 0 || txt[0] != '%') continue;
                    bool cambio = false;
                    var nuevo = RxGuid.Replace(txt, m =>
                    {
                        if (plan.RemapGuid.TryGetValue(m.Groups[1].Value, out var k)) { cambio = true; return "guid: " + k; }
                        return m.Value;
                    });
                    if (cambio) { File.WriteAllText(full, nuevo); log.AppendLine("Referencias actualizadas: " + yaml[i]); }
                }
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }

            // b) sacar duplicados y basura de Assets (archivo + .meta), sin borrar
            foreach (var d in plan.Duplicados) SacarDeAssets(d, RESPALDO + "/Duplicados", log);
            foreach (var kv in plan.Basura) SacarDeAssets(kv.Key, kv.Value, log);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // c) mover a la nueva estructura conservando GUIDs
            foreach (var carpeta in plan.Mover.Select(kv => Path.GetDirectoryName(kv.Value).Replace('\\', '/')).Distinct())
                CrearCarpeta(carpeta);
            for (int i = 0; i < plan.Mover.Count; i++)
            {
                var kv = plan.Mover[i];
                EditorUtility.DisplayProgressBar("Organizando", kv.Key, (float)i / plan.Mover.Count);
                if (!File.Exists(Abs(kv.Key))) continue;
                var err = AssetDatabase.MoveAsset(kv.Key, kv.Value);
                log.AppendLine(string.IsNullOrEmpty(err) ? $"MOVIDO {kv.Key} -> {kv.Value}" : $"ERROR {kv.Key}: {err}");
            }

            // d) carpetas vacías (se conservan las carpetas personales de primer nivel)
            foreach (var o in Origenes) BorrarVacias(o, true, log);
            BorrarVacias("Assets/TutorialInfo", false, log);
            AssetDatabase.Refresh();
        }
        finally { EditorUtility.ClearProgressBar(); }

        var nuevaPrincipal = plan.EscenaPrincipal == null ? null :
            plan.Mover.Where(kv => kv.Key == plan.EscenaPrincipal).Select(kv => kv.Value).FirstOrDefault() ?? plan.EscenaPrincipal;
        if (nuevaPrincipal != null) PonerEnBuild(nuevaPrincipal);

        var ruta = EscribirReporte(plan, true, log.ToString());
        // reabrir escena
        var abrir = nuevaPrincipal ?? abiertas.FirstOrDefault();
        if (!string.IsNullOrEmpty(abrir) && File.Exists(Abs(abrir))) EditorSceneManager.OpenScene(abrir);
        EditorUtility.DisplayDialog("Listo", $"Proyecto organizado.\nReporte: {ruta}\n\nRevisa la escena y, si todo está bien, haz commit.", "OK");
    }

    [MenuItem(MENU + "3. Optimizar importación (texturas y modelos)", false, 3)]
    static void OptimizarImportacion()
    {
        int t = 0, m = 0;
        var rutas = new[] { RAIZ }.Concat(Origenes).Where(AssetDatabase.IsValidFolder).ToArray();
        if (rutas.Length == 0) { Debug.LogWarning("No hay carpetas que optimizar."); return; }
        try
        {
            AssetDatabase.StartAssetEditing();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", rutas))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(p) is TextureImporter ti) || ti.textureType == TextureImporterType.Sprite) continue;
                var n = Path.GetFileNameWithoutExtension(p).ToLowerInvariant();
                if (n.Contains("normal")) ti.textureType = TextureImporterType.NormalMap;
                if (Regex.IsMatch(n, "rough|ambientocclusion|_ao|metal|mask|height|displacement|gloss|spec")) ti.sRGBTexture = false;
                ti.maxTextureSize = Math.Min(ti.maxTextureSize, 1024);   // 2K -> 1K: casi igual en juego, 4x menos memoria
                ti.mipmapEnabled = true;
                ti.streamingMipmaps = true;
                ti.textureCompression = TextureImporterCompression.Compressed;
                ti.crunchedCompression = true;                          // build más liviano
                ti.compressionQuality = 60;
                ti.anisoLevel = Math.Max(ti.anisoLevel, 2);
                ti.SaveAndReimport(); t++;
            }
            foreach (var guid in AssetDatabase.FindAssets("t:Model", rutas))
            {
                var p = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(p) is ModelImporter mi)) continue;
                bool personaje = Path.GetFileName(p).StartsWith("Y Bot", StringComparison.OrdinalIgnoreCase) || p.Contains("/Personajes/") || p.Contains("/Enemigos/");
                mi.isReadable = false;                 // libera la copia de la malla en CPU
                mi.importCameras = false;
                mi.importLights = false;
                mi.importBlendShapes = personaje && mi.importBlendShapes;
                mi.meshCompression = ModelImporterMeshCompression.Low;
                mi.optimizeMeshPolygons = true;
                mi.optimizeMeshVertices = true;
                if (!personaje)
                {
                    mi.animationType = ModelImporterAnimationType.None;   // props: sin rig ni Animator
                    mi.importAnimation = false;
                    mi.generateSecondaryUV = true;                       // listo para luz horneada
                }
                mi.SaveAndReimport(); m++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log($"[Optimizar] Texturas: {t}  Modelos: {m}");
        EditorUtility.DisplayDialog("Optimización", $"Texturas ajustadas: {t}\nModelos ajustados: {m}", "OK");
    }

    [MenuItem(MENU + "4. Poner escena Mapa en Build Settings", false, 4)]
    static void MenuBuild()
    {
        var mapa = new[] { RAIZ + "/Escenas/Mapa_caricaturas.unity", RAIZ + "/Escenas/Mapa.unity", "Assets/Alejo/Mapa.unity" }.FirstOrDefault(p => File.Exists(Abs(p)))
                   ?? AssetDatabase.FindAssets("Mapa_caricaturas t:Scene").Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
        if (mapa == null) { EditorUtility.DisplayDialog("Build", "No se encontró Mapa_caricaturas.unity", "OK"); return; }
        PonerEnBuild(mapa);
        EditorUtility.DisplayDialog("Build", "Escena principal en Build Settings:\n" + mapa, "OK");
    }

    // ------------------------------------------------------------------ utilidades
    static void PonerEnBuild(string escena)
    {
        var lista = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(escena, true) };
        lista.AddRange(EditorBuildSettings.scenes.Where(s => s.path != escena && !s.path.EndsWith("SampleScene.unity") && File.Exists(Abs(s.path))));
        EditorBuildSettings.scenes = lista.ToArray();
    }

    static void SacarDeAssets(string assetPath, string carpetaDestino, StringBuilder log)
    {
        var src = Abs(assetPath);
        if (!File.Exists(src)) return;
        var relativo = assetPath.StartsWith("Assets/") ? assetPath.Substring(7) : assetPath;
        var dst = Path.Combine(ProjectRoot, carpetaDestino, relativo);
        Directory.CreateDirectory(Path.GetDirectoryName(dst));
        if (File.Exists(dst)) dst = Path.Combine(Path.GetDirectoryName(dst), Path.GetFileNameWithoutExtension(dst) + "_" + DateTime.Now.Ticks + Path.GetExtension(dst));
        File.Move(src, dst);
        if (File.Exists(src + ".meta")) File.Move(src + ".meta", dst + ".meta");
        log.AppendLine($"FUERA DE ASSETS {assetPath} -> {carpetaDestino}/{relativo}");
    }

    static void CrearCarpeta(string carpeta)
    {
        if (AssetDatabase.IsValidFolder(carpeta)) return;
        var padre = Path.GetDirectoryName(carpeta).Replace('\\', '/');
        CrearCarpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(carpeta));
    }

    static void BorrarVacias(string carpeta, bool conservarRaiz, StringBuilder log)
    {
        var abs = Abs(carpeta);
        if (!Directory.Exists(abs)) return;
        foreach (var sub in Directory.GetDirectories(abs)) BorrarVacias(sub.Substring(ProjectRoot.Length + 1).Replace('\\', '/'), false, log);
        bool vacia = !Directory.GetFiles(abs).Any(f => !f.EndsWith(".meta")) && Directory.GetDirectories(abs).Length == 0;
        if (vacia && !conservarRaiz)
        {
            AssetDatabase.DeleteAsset(carpeta);
            log.AppendLine("Carpeta vacía eliminada: " + carpeta);
        }
    }

    static string EscribirReporte(Plan plan, bool aplicado, string log = "")
    {
        var sb = new StringBuilder();
        sb.AppendLine("CARICATURAS SINIESTRAS - Reporte de organización  " + DateTime.Now);
        sb.AppendLine(aplicado ? "ESTADO: APLICADO" : "ESTADO: SOLO ANÁLISIS (no se cambió nada)");
        sb.AppendLine("Escena principal: " + plan.EscenaPrincipal);
        sb.AppendLine();
        sb.AppendLine($"== Duplicados ({plan.Duplicados.Count}) / Fuera de Assets ({plan.Basura.Count})");
        foreach (var n in plan.Notas) sb.AppendLine("  " + n);
        sb.AppendLine();
        sb.AppendLine($"== Reorganización ({plan.Mover.Count})");
        foreach (var kv in plan.Mover) sb.AppendLine($"  {kv.Key}  ->  {kv.Value}");
        if (!string.IsNullOrEmpty(log)) { sb.AppendLine(); sb.AppendLine("== Log"); sb.Append(log); }
        var ruta = Path.Combine(ProjectRoot, "Reporte_Organizacion.txt");
        File.WriteAllText(ruta, sb.ToString());
        Debug.Log(sb.ToString());
        return ruta;
    }
}
