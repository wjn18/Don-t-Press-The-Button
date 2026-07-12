using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 风扇气流粒子：沿 Fan 本地 +Y 方向飘动，随 Fan 旋转与开关同步。
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class FanWindParticles : MonoBehaviour
{
    public const string DefaultTexturePath = "Assets/Art/Pixel Adventure 1/Traps/Sand Mud Ice/Ice Particle.png";

    [SerializeField] Texture2D particleTexture;
    [SerializeField] Color particleColor = new Color(0.78f, 0.94f, 1f, 0.55f);
    [SerializeField] float emissionRate = 28f;

    static readonly Dictionary<Texture2D, Material> MaterialsByTexture = new Dictionary<Texture2D, Material>();

    ParticleSystem ps;
    ParticleSystemRenderer psRenderer;
    bool fanEmitting;

    void Reset()
    {
        ApplyDefaultModuleSetup();
    }

    void Awake()
    {
        CacheComponents();
        SyncSerializedFields();
    }

    void OnValidate()
    {
        emissionRate = Mathf.Max(0f, emissionRate);
        CacheComponents();
        EnsureTexture();
        SyncSerializedFields();

        if (!Application.isPlaying && ps != null && emissionRate > 0f && !ps.isPlaying)
            ps.Play();
    }

    void CacheComponents()
    {
        if (ps == null)
            ps = GetComponent<ParticleSystem>();
        if (psRenderer == null)
            psRenderer = GetComponent<ParticleSystemRenderer>();
    }

    public static FanWindParticles Create(Transform fanTransform, int layer, bool registerUndo)
    {
        var go = new GameObject("WindParticles");
#if UNITY_EDITOR
        if (registerUndo)
            UnityEditor.Undo.RegisterCreatedObjectUndo(go, "Add Fan Wind Particles");
#endif
        go.transform.SetParent(fanTransform, false);
        go.layer = layer;
        go.AddComponent<ParticleSystem>();
        var particles = go.AddComponent<FanWindParticles>();
        particles.ApplyDefaultModuleSetup();
        return particles;
    }

#if UNITY_EDITOR
    public static void AssignToFan(Fan fan, FanWindParticles particles)
    {
        var fanSo = new UnityEditor.SerializedObject(fan);
        fanSo.FindProperty("windParticles").objectReferenceValue = particles;
        fanSo.ApplyModifiedPropertiesWithoutUndo();
        UnityEditor.EditorUtility.SetDirty(fan);
    }
#endif

    public void ApplyLayout(Vector2 zoneOffset, Vector2 zoneSize)
    {
        transform.localPosition = zoneOffset - Vector2.up * (zoneSize.y * 0.42f);
        transform.localRotation = Quaternion.identity;

        CacheComponents();

        if (ps == null)
            return;

        var shape = ps.shape;
        shape.scale = new Vector3(
            Mathf.Max(0.1f, zoneSize.x * 0.9f),
            Mathf.Max(0.08f, zoneSize.y * 0.18f),
            0.01f);
    }

    public void SetEmitting(bool emitting)
    {
        fanEmitting = emitting;
        CacheComponents();

        if (ps == null)
            return;

        ApplyEmissionRate();

        if (emitting)
        {
            if (!ps.isPlaying)
                ps.Play();
        }
        else if (ps.isPlaying)
        {
            ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
    }

    void EnsureTexture()
    {
#if UNITY_EDITOR
        if (particleTexture == null)
        {
            particleTexture = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(DefaultTexturePath);
            if (particleTexture != null)
                UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }

    void SyncSerializedFields()
    {
        if (ps == null)
            return;

        var main = ps.main;
        main.startColor = particleColor;

        var colorOverLifetime = ps.colorOverLifetime;
        if (colorOverLifetime.enabled)
            colorOverLifetime.color = CreateColorGradient();

        if (psRenderer != null)
        {
            psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            psRenderer.alignment = ParticleSystemRenderSpace.View;
            var material = GetMaterial(particleTexture);
            if (material != null)
                psRenderer.material = material;
        }

        ApplyEmissionRate();
        SyncSorting();
    }

    void ApplyEmissionRate()
    {
        if (ps == null)
            return;

        var emission = ps.emission;
        emission.rateOverTime = Application.isPlaying && !fanEmitting ? 0f : emissionRate;
    }

    /// <summary>
    /// 仅在首次创建组件时调用，写入一套默认粒子模块。之后请在 Inspector 里直接调 Particle System。
    /// </summary>
    public void ApplyDefaultModuleSetup()
    {
        CacheComponents();
        EnsureTexture();

        if (ps == null)
            return;

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.08f);
        main.maxParticles = 64;
        main.gravityModifier = 0f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.rotation = Vector3.zero;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(2.8f, 4.2f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var limitVelocity = ps.limitVelocityOverLifetime;
        limitVelocity.enabled = false;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, 0.35f),
            new Keyframe(0.35f, 1f),
            new Keyframe(1f, 0.15f)));

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.08f;
        noise.frequency = 1.2f;
        noise.scrollSpeed = 0.35f;
        noise.damping = true;

        SyncSerializedFields();
    }

    Gradient CreateColorGradient()
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(particleColor, 0f),
                new GradientColorKey(new Color(particleColor.r, particleColor.g, particleColor.b, 1f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(particleColor.a, 0f),
                new GradientAlphaKey(0f, 1f)
            });
        return gradient;
    }

    void SyncSorting()
    {
        if (psRenderer == null)
            return;

        var fanRenderer = GetComponentInParent<Fan>()?.GetComponentInChildren<SpriteRenderer>();
        if (fanRenderer == null)
            return;

        psRenderer.sortingLayerID = fanRenderer.sortingLayerID;
        psRenderer.sortingOrder = fanRenderer.sortingOrder + 1;
    }

    static Material GetMaterial(Texture2D texture)
    {
        if (texture != null && MaterialsByTexture.TryGetValue(texture, out var cached))
            return cached;

        var shader = FindParticleShader();
        if (shader == null)
        {
            Debug.LogError("[FanWindParticles] Could not find a particle shader. Wind particles will use Unity's error material.");
            return null;
        }

        var material = new Material(shader);

        if (texture != null)
        {
            if (material.HasProperty("_BaseMap"))
                material.SetTexture("_BaseMap", texture);
            else
                material.mainTexture = texture;

            MaterialsByTexture[texture] = material;
        }

        return material;
    }

    static Shader FindParticleShader()
    {
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader != null)
            return shader;

        shader = Shader.Find("Particles/Standard Unlit");
        if (shader != null)
            return shader;

        return Shader.Find("Sprites/Default");
    }
}
