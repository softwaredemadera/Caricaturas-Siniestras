// =====================================================================================
//  Caricaturas Siniestras - Configuración automática de los assets de la funeraria
//  * Importa las texturas de paleta sin filtrado ni compresión (colores exactos, 6 KB).
//  * Importa los FBX como props estáticos optimizados (sin rig, sin cámaras, malla no legible).
//  * Menú "Caricaturas Siniestras/Crear prefabs funeraria": crea 1 material URP compartido
//    (con emisión para fuego/velas/ojos) y 10 prefabs con collider y flags estáticos.
//    Se ejecuta solo la primera vez que Unity abre el proyecto con estos archivos.
// =====================================================================================
using System.IO;
using UnityEditor;
using UnityEngine;

public class TerrorAssetsImport : AssetPostprocessor
{
    const string BASE = "Assets/Alejo/assest_3d_terror/";

    void OnPreprocessTexture()
    {
        if (assetPath.StartsWith(BASE + "Texturas/Escenario/"))
        {
            // texturas de pisos y muros: 512/1024 px, mipmaps, filtrado anisotrópico para ángulos rasantes
            var te = (TextureImporter)assetImporter;
            bool normal = assetPath.EndsWith("_N.png");
            te.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            te.sRGBTexture = !normal;
            te.mipmapEnabled = true;
            te.streamingMipmaps = true;
            te.filterMode = FilterMode.Trilinear;
            te.anisoLevel = 4;
            te.wrapMode = TextureWrapMode.Repeat;
            te.maxTextureSize = 1024;
            te.textureCompression = TextureImporterCompression.Compressed;
            te.alphaSource = TextureImporterAlphaSource.None;
            return;
        }
        if (assetPath.StartsWith(BASE + "Texturas/Cuadros/"))
        {
            var tc = (TextureImporter)assetImporter;
            tc.mipmapEnabled = true; tc.maxTextureSize = 512; tc.anisoLevel = 2;
            tc.textureCompression = TextureImporterCompression.Compressed;
            tc.npotScale = TextureImporterNPOTScale.ToNearest;
            return;
        }
        if (!assetPath.StartsWith(BASE + "Texturas/T_Terror_")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = true;
        ti.filterMode = FilterMode.Point;              // colores planos de la paleta, sin mezcla
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.textureCompression = TextureImporterCompression.Uncompressed;   // 128x16 px: pesa nada
        ti.maxTextureSize = 128;
        ti.alphaSource = TextureImporterAlphaSource.None;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith(BASE + "FBX/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.isReadable = false;
        mi.importCameras = false;
        mi.importLights = false;
        mi.importBlendShapes = false;
        mi.importVisibility = false;
        mi.animationType = ModelImporterAnimationType.None;
        mi.importAnimation = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.None;      // usamos M_Terror_Paleta
        mi.importNormals = ModelImporterNormals.Import;
        mi.generateSecondaryUV = true;                                     // UV2 para luz horneada
        mi.optimizeMeshPolygons = true;
        mi.optimizeMeshVertices = true;
        mi.meshCompression = ModelImporterMeshCompression.Off;
    }
}

[InitializeOnLoad]
public static class TerrorAssetsSetup
{
    const string BASE = "Assets/Alejo/assest_3d_terror";
    const string MAT = BASE + "/Materiales/M_Terror_Paleta.mat";

    // Objetos grandes que tapan la vista: además ocultan lo que está detrás (Occlusion Culling)
    static readonly string[] Oclusores = { "01_Horno_Crematorio", "03_Camara_Morgue", "04_Ataud_Catafalco", "08_Banco_Carpintero" };

    static TerrorAssetsSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if ((!File.Exists(BASE + "/Prefabs/P_01_Horno_Crematorio.prefab") || !File.Exists(BASE + "/Prefabs/P_11_Lampara_Colgante.prefab") ||
                 (!File.Exists(BASE + "/Prefabs/P_16_Ventana_Grande_420.prefab") && File.Exists(BASE + "/FBX/16_Ventana_Grande_420.fbx")) ||
                 (!File.Exists(BASE + "/Prefabs/P_18_Horno_Caldero.prefab") && File.Exists(BASE + "/FBX/18_Horno_Caldero.fbx")) ||
                 (!File.Exists(BASE + "/Prefabs/P_30_Telarana_Plana.prefab") && File.Exists(BASE + "/FBX/30_Telarana_Plana.fbx")) ||
                 (!File.Exists(BASE + "/Prefabs/P_31_Camara_Morgue_Modular.prefab") && File.Exists(BASE + "/FBX/31_Camara_Morgue_Cuerpo.fbx"))) && Directory.Exists(BASE + "/FBX"))
                CrearPrefabs();
        };
    }

    [MenuItem("Caricaturas Siniestras/Crear prefabs funeraria (assest_3d_terror)", false, 20)]
    public static void CrearPrefabs()
    {
        Carpeta(BASE, "Materiales");
        Carpeta(BASE, "Prefabs");
        var mat = CrearMaterial();
        int n = 0;
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { BASE + "/FBX" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var modelo = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (modelo == null) continue;
            var nombre = Path.GetFileNameWithoutExtension(path);
            if (nombre.StartsWith("18_")) continue;   // el horno-caldero lo arma HornoCalderoConstructor (lleva puerta con bisagra)
            if (nombre.StartsWith("31_") || nombre.StartsWith("32_")) continue;   // la morgue modular la arma MorgueModularConstructor
            if (nombre.StartsWith("15_Cuadro"))
            {
                // una variante por pintura: Texturas/Cuadros/T_Cuadro_XX.png
                foreach (var tg in AssetDatabase.FindAssets("T_Cuadro_ t:Texture2D", new[] { BASE + "/Texturas/Cuadros" }))
                {
                    var tp = AssetDatabase.GUIDToAssetPath(tg);
                    var num = Path.GetFileNameWithoutExtension(tp).Replace("T_Cuadro_", "");
                    var lienzo = MaterialLienzo(num, AssetDatabase.LoadAssetAtPath<Texture2D>(tp));
                    GuardarPrefab(modelo, nombre, $"P_{nombre}_{num}", new[] { mat, lienzo });
                    n++;
                }
                continue;
            }
            GuardarPrefab(modelo, nombre, "P_" + nombre, new[] { mat });
            n++;
        }
        HornoCalderoConstructor.Construir(false);
        MorgueModularConstructor.Construir(false);
        AssetDatabase.SaveAssets();
        Debug.Log($"[Funeraria] {n} prefabs creados en {BASE}/Prefabs con el material {MAT}");
    }

    static void GuardarPrefab(GameObject modelo, string nombre, string prefab, Material[] mats)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(modelo);
        go.name = prefab;
        int num = 0; int.TryParse(nombre.Split('_')[0], out num);
        bool utileria = num >= 19 && num <= 30;                                      // objetos pequeños de piso y telarañas
        bool telarana = num == 29 || num == 30;
        bool sinCollider = nombre.StartsWith("11_") || nombre.StartsWith("12_") || nombre.StartsWith("15_") ||
                           nombre.StartsWith("16_") || nombre.StartsWith("17_") ||   // ventanas: el vano ya está en el muro
                           utileria;                                                  // el jugador no se tropieza con un lápiz
        bool sinSombra = (sinCollider && !utileria) || telarana;
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
        {
            var mf = r.GetComponent<MeshFilter>();
            int sub = (mf != null && mf.sharedMesh != null) ? mf.sharedMesh.subMeshCount : 1;
            var lista = new Material[sub];
            for (int i = 0; i < sub; i++) lista[i] = mats[Mathf.Min(i, mats.Length - 1)];
            r.sharedMaterials = lista;
            r.shadowCastingMode = sinSombra ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            r.receiveShadows = true;
            if (!sinCollider && mf != null && mf.sharedMesh != null && r.GetComponent<Collider>() == null)
            {
                var bc = r.gameObject.AddComponent<BoxCollider>();   // collider barato (no MeshCollider)
                bc.center = mf.sharedMesh.bounds.center;
                bc.size = mf.sharedMesh.bounds.size;
            }
            var flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic |
                        StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic;
            if (System.Array.IndexOf(Oclusores, nombre) >= 0) flags |= StaticEditorFlags.OccluderStatic;
            GameObjectUtility.SetStaticEditorFlags(r.gameObject, flags);
        }
        GameObjectUtility.SetStaticEditorFlags(go, GameObjectUtility.GetStaticEditorFlags(go) | StaticEditorFlags.BatchingStatic);
        // lámparas: luz incluida en el prefab (sin sombras = barata)
        if (nombre.StartsWith("11_")) Luz(go, new Vector3(0f, -1.0f, 0f), 14f, 11f);
        if (nombre.StartsWith("12_")) Luz(go, new Vector3(0f, 0.2f, 0.3f), 7f, 7f);
        PrefabUtility.SaveAsPrefabAsset(go, $"{BASE}/Prefabs/{prefab}.prefab");
        Object.DestroyImmediate(go);
    }

    static void Luz(GameObject padre, Vector3 local, float intensidad, float rango)
    {
        var g = new GameObject("Luz");
        g.transform.SetParent(padre.transform, false);
        g.transform.localPosition = local;
        var l = g.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.80f, 0.58f);
        l.intensity = intensidad;
        l.range = rango;
        l.shadows = LightShadows.None;
    }

    static Material MaterialLienzo(string num, Texture2D tex)
    {
        var ruta = $"{BASE}/Materiales/M_Cuadro_{num}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); AssetDatabase.CreateAsset(m, ruta); }
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material CrearMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MAT);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, MAT); }
        var pal = AssetDatabase.LoadAssetAtPath<Texture2D>(BASE + "/Texturas/T_Terror_Paleta.png");
        var emi = AssetDatabase.LoadAssetAtPath<Texture2D>(BASE + "/Texturas/T_Terror_Emision.png");
        mat.shader = shader;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", pal);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", pal);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.12f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        mat.SetTexture("_EmissionMap", emi);
        mat.SetColor("_EmissionColor", Color.white * 2.5f);              // HDR: brilla con Bloom
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;   // ilumina al hornear la luz
        mat.enableInstancing = true;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Carpeta(string padre, string nombre)
    {
        if (!AssetDatabase.IsValidFolder(padre + "/" + nombre)) AssetDatabase.CreateFolder(padre, nombre);
    }
}
