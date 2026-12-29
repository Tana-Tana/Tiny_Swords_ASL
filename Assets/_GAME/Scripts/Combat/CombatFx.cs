using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns Epic Toon FX prefabs in the 2D world: drawn over the characters, scaled to the scene, their own scripts and
/// physics removed (they are moved by the fight director). Under URP, materials still on the built-in particle
/// shader are switched to URP's; under the built-in pipeline they are kept as they are.
/// </summary>
public static class CombatFx
{
    public const string SortingLayer = "Default";
    public const int SortingOrder = 30000;

    private static readonly Dictionary<Material, Material> Converted = new Dictionary<Material, Material>();
    private static Shader urpParticles;

    /// <param name="life">Seconds before the effect is destroyed; negative = its own duration, 0 = never (call <see cref="Stop"/>).</param>
    public static GameObject Spawn(string key, Vector3 position, float scale = 1f, float life = -1f)
    {
        var entry = CombatFxLibrary.Load()?.Find(key);
        if (entry == null || entry.Prefab == null) return null;
        position.z = 0f;
        var go = Object.Instantiate(entry.Prefab, position, entry.Prefab.transform.rotation);
        go.name = key;
        go.transform.localScale = entry.Prefab.transform.localScale * (entry.Scale * scale);
        Prepare(go);
        if (life != 0f) Object.Destroy(go, life > 0f ? life : Duration(go));
        return go;
    }

    /// <summary>Stops emitting and lets the particles already out fade, then destroys.</summary>
    public static void Stop(GameObject fx, float after = 1.2f)
    {
        if (fx == null) return;
        foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>())
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        Object.Destroy(fx, after);
    }

    private static void Prepare(GameObject go)
    {
        foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true))
        {
            mb.enabled = false;
            Object.Destroy(mb);
        }
        // Their own AudioSources (Play On Awake) are muted: the fight plays one sound per moment through Sound instead.
        foreach (var a in go.GetComponentsInChildren<AudioSource>(true))
        {
            a.Stop();
            a.enabled = false;
        }
        foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true)) Object.Destroy(rb);
        foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var collision = ps.collision;
            collision.enabled = false;
        }
        foreach (var r in go.GetComponentsInChildren<Renderer>(true))
        {
            r.sortingLayerName = SortingLayer;
            r.sortingOrder = SortingOrder;
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = ToUrp(mats[i]);
            r.sharedMaterials = mats;
            if (r is ParticleSystemRenderer psr && psr.trailMaterial != null) psr.trailMaterial = ToUrp(psr.trailMaterial);
            // 3D shells (sphere-mesh particles of the Nuke/Mega blasts) read as a flat white disc from the 2D camera.
            if (r is ParticleSystemRenderer shell && shell.renderMode == ParticleSystemRenderMode.Mesh
                && shell.mesh != null && shell.mesh.name == "Sphere") shell.enabled = false;
        }
    }

    private static float Duration(GameObject go)
    {
        float longest = 0.5f;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            if (main.loop) return 3f;
            longest = Mathf.Max(longest, main.startDelay.constantMax + main.duration + main.startLifetime.constantMax);
        }
        return Mathf.Min(longest + 0.2f, 6f);
    }

    /// <summary>
    /// The same look on URP's particle shader. Built-in "Particles/Standard Unlit" keeps its blend factors in
    /// _SrcBlend/_DstBlend and its mode in _Mode (0 opaque, 1 cutout, 2 fade, 3 transparent, 4 additive, 5 subtractive,
    /// 6 modulate); URP's shader reads the same factors.
    /// </summary>
    private static Material ToUrp(Material source)
    {
        if (source == null || source.shader == null) return source;
        // Built-in pipeline (this project today): ETFX's own shaders already render; a URP shader would be pink.
        if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null) return source;
        string shaderName = source.shader.name;
        if (shaderName.StartsWith("Universal Render Pipeline") || shaderName.StartsWith("Sprites") || shaderName.Contains("TextMeshPro"))
            return source;
        if (Converted.TryGetValue(source, out var done) && done != null) return done;
        if (urpParticles == null) urpParticles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (urpParticles == null) return source;

        var m = new Material(urpParticles) { name = source.name + " (URP)", hideFlags = HideFlags.DontSave };
        if (source.HasProperty("_MainTex"))
        {
            m.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
            m.SetTextureScale("_BaseMap", source.GetTextureScale("_MainTex"));
            m.SetTextureOffset("_BaseMap", source.GetTextureOffset("_MainTex"));
        }
        var color = source.HasProperty("_Color") ? source.GetColor("_Color")
            : source.HasProperty("_TintColor") ? source.GetColor("_TintColor") * 2f : Color.white;
        m.SetColor("_BaseColor", color);

        float mode = source.HasProperty("_Mode") ? source.GetFloat("_Mode") : 4f;
        var src = UnityEngine.Rendering.BlendMode.SrcAlpha;
        var dst = UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha;
        float blend = 0f; // URP: 0 alpha, 1 premultiply, 2 additive, 3 multiply
        if (mode >= 4f && mode < 5f) { dst = UnityEngine.Rendering.BlendMode.One; blend = 2f; }
        else if (mode >= 3f && mode < 4f) { src = UnityEngine.Rendering.BlendMode.One; blend = 1f; m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); }
        else if (mode >= 6f) { src = UnityEngine.Rendering.BlendMode.DstColor; dst = UnityEngine.Rendering.BlendMode.Zero; blend = 3f; m.EnableKeyword("_ALPHAMODULATE_ON"); }
        if (source.HasProperty("_SrcBlend") && mode < 6f && mode != 3f)
        {
            src = (UnityEngine.Rendering.BlendMode)(int)source.GetFloat("_SrcBlend");
            dst = (UnityEngine.Rendering.BlendMode)(int)source.GetFloat("_DstBlend");
        }

        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", blend);
        m.SetFloat("_SrcBlend", (float)src);
        m.SetFloat("_DstBlend", (float)dst);
        if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)dst);
        m.SetFloat("_ZWrite", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        if (mode >= 1f && mode < 2f && source.HasProperty("_Cutoff"))
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", source.GetFloat("_Cutoff"));
            m.EnableKeyword("_ALPHATEST_ON");
        }
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        Converted[source] = m;
        return m;
    }
}
