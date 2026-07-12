using UnityEngine;

/// <summary>
/// 反向行走蘑菇：玩家触碰后被迫沿来向的反方向行走（解谜用，非推开效果）。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ReverseWalkMushroom : MonoBehaviour
{
    [SerializeField] Vector2 triggerSize = new Vector2(0.55f, 0.55f);
    [SerializeField] float approachEpsilon = 0.05f;
    [Tooltip("勾选后按持续时间结束强制行走；不勾选则一直走，直到玩家主动打断。")]
    [SerializeField] bool limitForceWalkDuration = true;
    [Tooltip("限制模式下，强制反向行走的持续时间（秒）。")]
    [SerializeField] float forceWalkDuration = 1.2f;
    [Tooltip("强制反向行走的速度。")]
    [SerializeField] float forceWalkSpeed = 6f;
    [SerializeField] float retriggerCooldown = 0.25f;

    float cooldownTimer;

    void Reset()
    {
        EnsureTriggerCollider();
    }

    void OnValidate()
    {
        if (limitForceWalkDuration)
            forceWalkDuration = Mathf.Max(0.1f, forceWalkDuration);
        forceWalkSpeed = Mathf.Max(0.01f, forceWalkSpeed);
        retriggerCooldown = Mathf.Max(0f, retriggerCooldown);
        EnsureTriggerCollider();
    }

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    void EnsureTriggerCollider()
    {
        var collider = GetComponent<Collider2D>();
        if (collider == null)
        {
            var box = gameObject.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = triggerSize;
            return;
        }

        if (collider is BoxCollider2D boxCollider)
        {
            boxCollider.isTrigger = true;
            boxCollider.size = triggerSize;
        }
        else
        {
            collider.isTrigger = true;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryApplyForce(other);
    }

    void TryApplyForce(Collider2D other)
    {
        if (cooldownTimer > 0f)
            return;

        var player = other.GetComponent<PlayerController>();
        if (player == null)
            return;

        player.SetForcedWalk(
            ResolveForceDirection(player, other),
            forceWalkSpeed,
            limitForceWalkDuration,
            forceWalkDuration);
        cooldownTimer = retriggerCooldown;
    }

    int ResolveForceDirection(PlayerController player, Collider2D other)
    {
        float deltaX = other.transform.position.x - transform.position.x;
        if (Mathf.Abs(deltaX) > approachEpsilon)
            return deltaX > 0f ? 1 : -1;

        var rb = other.attachedRigidbody;
        if (rb != null && Mathf.Abs(rb.velocity.x) > 0.1f)
            return rb.velocity.x > 0f ? -1 : 1;

        return -player.FacingDirection;
    }
}
