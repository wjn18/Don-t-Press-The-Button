using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 压力按钮：玩家站上或石头等重物压在上面时按下，离开后弹起。
/// 松开/按下的平台轮廓请在 Inspector 里分别拖入两个 PolygonCollider2D。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PressurePlate : MonoBehaviour
{
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Sprite releasedSprite;
    [SerializeField] Sprite pressedSprite;
    [SerializeField] PolygonCollider2D releasedPlatformCollider;
    [SerializeField] PolygonCollider2D pressedPlatformCollider;
    public UnityEvent onPressed;
    public UnityEvent onReleased;

    readonly HashSet<Collider2D> occupants = new HashSet<Collider2D>();

    public bool IsPressed { get; private set; }

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (releasedSprite == null && spriteRenderer != null)
            releasedSprite = spriteRenderer.sprite;

        ApplyPlatformColliderState();
        UpdateSprite();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsActivator(other))
            return;

        if (!occupants.Add(other))
            return;

        UpdatePressedState();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!occupants.Remove(other))
            return;

        UpdatePressedState();
    }

    void UpdatePressedState()
    {
        occupants.RemoveWhere(collider => collider == null);

        bool shouldPress = occupants.Count > 0;
        if (shouldPress == IsPressed)
            return;

        IsPressed = shouldPress;
        UpdateSprite();
        ApplyPlatformColliderState();

        if (IsPressed)
            onPressed?.Invoke();
        else
            onReleased?.Invoke();
    }

    void UpdateSprite()
    {
        if (spriteRenderer == null)
            return;

        var targetSprite = IsPressed ? pressedSprite : releasedSprite;
        if (targetSprite != null)
            spriteRenderer.sprite = targetSprite;
    }

    void ApplyPlatformColliderState()
    {
        foreach (var polygon in GetComponentsInChildren<PolygonCollider2D>(true))
        {
            if (!polygon.isTrigger)
                polygon.enabled = false;
        }

        var activeCollider = IsPressed ? pressedPlatformCollider : releasedPlatformCollider;
        if (activeCollider != null)
            activeCollider.enabled = true;
    }

    static bool IsActivator(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() != null)
            return true;

        if (other.GetComponent<Pickupable>() != null)
            return true;

        var rb = other.attachedRigidbody;
        return rb != null
               && rb.bodyType == RigidbodyType2D.Dynamic
               && other.GetComponent<PlayerController>() == null;
    }
}
