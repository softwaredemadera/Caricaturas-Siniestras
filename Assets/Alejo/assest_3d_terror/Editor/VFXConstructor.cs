using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Menú: Caricaturas Siniestras / VFX / Crear efectos 2D
/// Toma las hojas 4x2 de VFX/Texturas y crea su material URP (Particles/Unlit) y su prefab
/// de partículas ya ajustado: humo, viento, neblina, chispa y tinta. Se puede repetir.
/// </summary>
public static class VFXConstructor
{
    const string BASE = "Assets/Alejo/assest_3d_terror/VFX";
    const string TEX = BASE + "/Texturas";
    const string MAT = BASE + "/Materiales";
    const string PRE = BASE + "/Prefabs";

    [MenuItem("Caricaturas Siniestras/VFX/Crear efectos 2D")]
    public static void Crear()
    {
        Directory.CreateDirectory(MAT); Directory.CreateDirectory(PRE);
        AssetDatabase.Refresh();
        int n = 0;
        n += Efecto("humo", false, Humo);
        n += Efecto("viento", false, Viento);
        n += Efecto("neblina", false, Neblina);
        n += Efecto("chispa", true, Chispa);
        n += Efecto("tinta", false, Tinta);
        AssetDatabase.SaveAssets();
        Debug.Log("[VFX] Prefabs creados: " + n + " en " + PRE);
        EditorUtility.DisplayDialog("VFX", n + " efectos creados en\n" + PRE + "\n\nArrástralos a la escena donde los quieras.", "OK");
    }

    // ------------------------------------------------------------------ común
    static int Efecto(string nombre, bool aditivo, System.Action<ParticleSystem> ajustar)
    {
        string texPath = TEX + "/vfx_" + nombre + "_4x2.png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (tex == null) { Debug.LogWarning("[VFX] Falta " + texPath); return 0; }

        var mat = CrearMaterial(nombre, tex, aditivo);
        var go = new GameObject("VFX_" + Mayus(nombre));
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = mat;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sortMode = ParticleSystemSortMode.Distance;

        var main = ps.main;
        main.cullingMode = ParticleSystemCullingMode.Automatic;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        var sheet = ps.textureSheetAnimation;
        sheet.enabled = true;
        sheet.mode = ParticleSystemAnimationMode.Grid;
        sheet.numTilesX = 4; sheet.numTilesY = 2;
        sheet.animation = ParticleSystemAnimationType.WholeSheet;

        ajustar(ps);

        string path = PRE + "/VFX_" + Mayus(nombre) + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return 1;
    }

    static Material CrearMaterial(string nombre, Texture2D tex, bool aditivo)
    {
        string path = MAT + "/M_VFX_" + Mayus(nombre) + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
        else m.shader = sh;
        m.SetTexture("_BaseMap", tex);
        m.SetColor("_BaseColor", Color.white);
        // Transparente: aditivo (brilla) o alfa (se ve como el dibujo)
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", aditivo ? 2f : 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(aditivo ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)(aditivo ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static string Mayus(string s) => char.ToUpper(s[0]) + s.Substring(1);
    static ParticleSystem.MinMaxCurve R(float a, float b) => new ParticleSystem.MinMaxCurve(a, b);
    static float Rad(float g) => g * Mathf.Deg2Rad;

    static ParticleSystem.MinMaxGradient Alfa(params float[] tA)   // pares (tiempo, alfa)
    {
        var g = new Gradient();
        var ak = new GradientAlphaKey[tA.Length / 2];
        for (int i = 0; i < ak.Length; i++) ak[i] = new GradientAlphaKey(tA[i * 2 + 1], tA[i * 2]);
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, ak);
        return new ParticleSystem.MinMaxGradient(g);
    }

    static void Tamano(ParticleSystem ps, float inicio, float fin)
    {
        var s = ps.sizeOverLifetime; s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, inicio, 1f, fin));
    }

    static void UnaVez(ParticleSystem ps)     // los 8 dibujos se reproducen una vez en la vida de la partícula
    {
        var t = ps.textureSheetAnimation;
        t.timeMode = ParticleSystemAnimationTimeMode.Lifetime;
        t.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, 1f));
        t.cycleCount = 1;
    }

    // ------------------------------------------------------------------ cada efecto
    static void Humo(ParticleSystem ps)
    {
        var m = ps.main;
        m.loop = true; m.prewarm = true;
        m.startLifetime = R(2.5f, 3.5f); m.startSpeed = R(0.3f, 0.6f);
        m.startSize = R(0.6f, 1.0f); m.startRotation = R(Rad(-15), Rad(15));
        m.gravityModifier = -0.03f; m.maxParticles = 12;
        var e = ps.emission; e.rateOverTime = 2.5f;
        var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 12f; s.radius = 0.15f; s.rotation = new Vector3(-90f, 0f, 0f);
        var c = ps.colorOverLifetime; c.enabled = true; c.color = Alfa(0f, 0f, 0.1f, 0.85f, 0.7f, 0.85f, 1f, 0f);
        Tamano(ps, 0.6f, 1.3f);
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.2f; nz.frequency = 0.4f;
        UnaVez(ps);
    }

    static void Viento(ParticleSystem ps)
    {
        var m = ps.main;
        m.loop = true;
        m.startLifetime = R(1.0f, 1.4f); m.startSpeed = R(3f, 4.5f);
        m.startSize = R(1.2f, 1.8f); m.maxParticles = 6;
        var e = ps.emission; e.rateOverTime = 1.5f;
        var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(0.5f, 1.5f, 2f); s.rotation = new Vector3(0f, 90f, 0f);
        var c = ps.colorOverLifetime; c.enabled = true; c.color = Alfa(0f, 0f, 0.15f, 1f, 0.8f, 1f, 1f, 0f);
        var f = ps.externalForces; f.enabled = true;          // lo mueve un Wind Zone si hay uno
        UnaVez(ps);
    }

    static void Neblina(ParticleSystem ps)
    {
        var m = ps.main;
        m.loop = true; m.prewarm = true;
        m.startLifetime = R(8f, 12f); m.startSpeed = R(0.02f, 0.06f);
        m.startSize = R(2.5f, 4f); m.maxParticles = 14;
        var e = ps.emission; e.rateOverTime = 0.8f;
        var s = ps.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(6f, 0.1f, 6f);
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(0.1f); v.y = new ParticleSystem.MinMaxCurve(0f); v.z = new ParticleSystem.MinMaxCurve(0f);
        var c = ps.colorOverLifetime; c.enabled = true; c.color = Alfa(0f, 0f, 0.25f, 0.45f, 0.75f, 0.45f, 1f, 0f);
        var t = ps.textureSheetAnimation;            // en bucle, despacio
        t.timeMode = ParticleSystemAnimationTimeMode.FPS; t.fps = 4f;
        t.startFrame = R(0f, 7f);
        var r = ps.GetComponent<ParticleSystemRenderer>(); r.maxParticleSize = 2f;
    }

    static void Chispa(ParticleSystem ps)
    {
        var m = ps.main;
        m.loop = true;
        m.startLifetime = R(0.6f, 1.0f); m.startSpeed = R(0.8f, 1.6f);
        m.startSize = R(0.06f, 0.14f); m.startRotation = R(0f, Rad(90));
        m.gravityModifier = -0.15f; m.maxParticles = 20;
        var e = ps.emission; e.rateOverTime = 5f;
        var s = ps.shape; s.shapeType = ParticleSystemShapeType.Cone; s.angle = 25f; s.radius = 0.2f; s.rotation = new Vector3(-90f, 0f, 0f);
        var c = ps.colorOverLifetime; c.enabled = true; c.color = Alfa(0f, 1f, 0.7f, 1f, 1f, 0f);
        var nz = ps.noise; nz.enabled = true; nz.strength = 0.5f; nz.frequency = 1f;
        UnaVez(ps);
    }

    static void Tinta(ParticleSystem ps)
    {
        var m = ps.main;
        m.loop = false; m.playOnAwake = true; m.duration = 1.2f;
        m.startLifetime = 1.2f; m.startSpeed = 0f;
        m.startSize = R(0.8f, 1.2f); m.maxParticles = 3;
        var e = ps.emission; e.rateOverTime = 0f;
        e.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
        var s = ps.shape; s.enabled = false;
        var c = ps.colorOverLifetime; c.enabled = true; c.color = Alfa(0f, 1f, 0.75f, 1f, 1f, 0f);
        UnaVez(ps);
    }
}

/// <summary>Las hojas de VFX se importan solas con los ajustes correctos.</summary>
public class VFXTexturasImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Alejo/assest_3d_terror/VFX/Texturas/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.sRGBTexture = true;
        ti.alphaSource = TextureImporterAlphaSource.FromInput;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.filterMode = FilterMode.Bilinear;
        ti.mipmapEnabled = false;
        ti.maxTextureSize = 1024;
        ti.textureCompression = TextureImporterCompression.Compressed;
    }
}
