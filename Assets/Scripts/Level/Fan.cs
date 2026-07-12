using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 风扇：沿本地 +Y 方向持续吹出气流，可推动玩家与动态刚体。旋转物体即可改变吹风朝向。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Fan : MonoBehaviour
{
    [Header("状态")]
    [SerializeField] bool startActive = true;

    [Header("气流")]
    [SerializeField] Vector2 windZoneOffset = new Vector2(0f, 0.55f);
    [SerializeField] Vector2 windZoneSize = new Vector2(0.75f, 2.2f);
    [SerializeField] float windForce = 28f;
    [SerializeField] float maxWindSpeed = 11f;
    [SerializeField] LayerMask affectLayers = ~0;

    [Header("表现")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Animator fanAnimator;
    [SerializeField] Sprite offSprite;
    [SerializeField] FanWindTrigger windTriggerRelay;
    [SerializeField] FanWindParticles windParticles;

    [Header("事件")]
    public UnityEvent onActivated;
    public UnityEvent onDeactivated;

    static readonly int IsOnHash = Animator.StringToHash("IsOn");

    readonly HashSet<Rigidbody2D> windTargets = new HashSet<Rigidbody2D>();

    bool isActive;
    BoxCollider2D windTrigger;

    public bool IsActive => isActive;

    void Reset()
    {
        EnsureRigidbody();
        EnsureWindTrigger();
        EnsureVisual();
        EnsureWindParticles();
    }

    void OnValidate()
    {
        windForce = Mathf.Max(0f, windForce);
        maxWindSpeed = Mathf.Max(0.01f, maxWindSpeed);
        windZoneSize.x = Mathf.Max(0.1f, windZoneSize.x);
        windZoneSize.y = Mathf.Max(0.1f, windZoneSize.y);
        SyncWindTrigger();
        SyncWindParticles();
    }

    void Awake()
    {
        EnsureRigidbody();
        ResolveWindTrigger();
        EnsureVisual();
        EnsureWindParticles();
        SetActive(startActive, invokeEvents: false);
    }

    void FixedUpdate()
    {
        if (!isActive)
            return;

        windTargets.RemoveWhere(rb => rb == null);

        var windDir = WindDirection;
        foreach (var target in windTargets)
            ApplyWind(target, windDir);
    }

    public void SetActive(bool active)
    {
        SetActive(active, invokeEvents: true);
    }

    public void Activate()
    {
        SetActive(true);
    }

    public void Deactivate()
    {
        SetActive(false);
    }

    public void ToggleActive()
    {
        SetActive(!isActive);
    }

    void SetActive(bool active, bool invokeEvents)
    {
        if (isActive == active)
            return;

        isActive = active;

        if (windTrigger != null)
            windTrigger.enabled = active;

        if (!active)
            windTargets.Clear();

        UpdateVisual();
        SyncWindParticles();

        if (!invokeEvents)
            return;

        if (isActive)
            onActivated?.Invoke();
        else
            onDeactivated?.Invoke();
    }

    void UpdateVisual()
    {
        if (fanAnimator != null)
        {
            fanAnimator.SetBool(IsOnHash, isActive);
            return;
        }

        if (spriteRenderer == null)
            return;

        if (!isActive && offSprite != null)
            spriteRenderer.sprite = offSprite;
    }

    void EnsureRigidbody()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;
    }

    void EnsureVisual()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (fanAnimator == null)
            fanAnimator = GetComponentInChildren<Animator>();
    }

    void EnsureWindTrigger()
    {
        ResolveWindTrigger();

        if (windTriggerRelay != null)
            return;

#if UNITY_EDITOR
        var zoneObject = new GameObject("WindZone");
        zoneObject.transform.SetParent(transform, false);
        zoneObject.layer = gameObject.layer;
        zoneObject.transform.localPosition = windZoneOffset;
        windTriggerRelay = zoneObject.AddComponent<FanWindTrigger>();
        windTrigger = zoneObject.AddComponent<BoxCollider2D>();
        windTrigger.isTrigger = true;
        SyncWindTrigger();
#endif
    }

    void ResolveWindTrigger()
    {
        if (windTriggerRelay == null)
            windTriggerRelay = GetComponentInChildren<FanWindTrigger>();

        if (windTriggerRelay == null)
        {
            windTrigger = null;
            return;
        }

        windTrigger = windTriggerRelay.GetComponent<BoxCollider2D>();
        SyncWindTrigger();
    }

    void SyncWindTrigger()
    {
        if (windTriggerRelay == null)
            return;

        windTriggerRelay.Initialize(this);

        if (windTrigger == null)
            windTrigger = windTriggerRelay.GetComponent<BoxCollider2D>();

        if (windTrigger == null)
            return;

        windTrigger.isTrigger = true;
        windTrigger.offset = Vector2.zero;
        windTrigger.size = windZoneSize;
        windTriggerRelay.transform.localPosition = windZoneOffset;
    }

    void EnsureWindParticles()
    {
        if (windParticles == null)
            windParticles = GetComponentInChildren<FanWindParticles>();

#if UNITY_EDITOR
        if (windParticles == null && !Application.isPlaying && !UnityEditor.PrefabUtility.IsPartOfPrefabAsset(gameObject))
        {
            windParticles = FanWindParticles.Create(transform, gameObject.layer, registerUndo: true);
            FanWindParticles.AssignToFan(this, windParticles);
        }
#endif

        if (windParticles == null && Application.isPlaying)
            windParticles = FanWindParticles.Create(transform, gameObject.layer, registerUndo: false);

        SyncWindParticles();
    }

    void SyncWindParticles()
    {
        if (windParticles == null)
            return;

        windParticles.ApplyLayout(windZoneOffset, windZoneSize);

        if (Application.isPlaying)
            windParticles.SetEmitting(isActive);
    }

    Vector2 WindDirection => ((Vector2)transform.up).normalized;

    internal void RegisterWindTarget(Rigidbody2D rb)
    {
        if (!isActive || rb == null || !CanAffect(rb))
            return;

        windTargets.Add(rb);
    }

    internal void UnregisterWindTarget(Rigidbody2D rb)
    {
        if (rb == null)
            return;

        windTargets.Remove(rb);
    }

    bool CanAffect(Rigidbody2D rb)
    {
        if (rb.bodyType == RigidbodyType2D.Static)
            return false;

        var collider = rb.GetComponent<Collider2D>();
        if (collider != null && ((1 << collider.gameObject.layer) & affectLayers.value) == 0)
            return false;

        if (rb.GetComponent<PlayerController>() != null)
            return true;

        if (rb.GetComponent<Pickupable>() != null)
            return true;

        return rb.bodyType == RigidbodyType2D.Dynamic;
    }

    void ApplyWind(Rigidbody2D rb, Vector2 windDir)
    {
        rb.AddForce(windDir * windForce, ForceMode2D.Force);

        float alongSpeed = Vector2.Dot(rb.velocity, windDir);
        if (alongSpeed > maxWindSpeed)
            rb.velocity -= windDir * (alongSpeed - maxWindSpeed);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = isActive ? new Color(0.45f, 0.85f, 1f, 0.85f) : new Color(0.55f, 0.55f, 0.55f, 0.65f);

        var matrix = transform.localToWorldMatrix;
        Gizmos.matrix = matrix;
        Gizmos.DrawWireCube(windZoneOffset, windZoneSize);

        var start = (Vector3)windZoneOffset;
        var end = start + Vector3.up * Mathf.Min(windZoneSize.y * 0.45f, 0.9f);
        Gizmos.DrawLine(start, end);
        Gizmos.matrix = Matrix4x4.identity;
    }
}
