using UnityEngine;

/// <summary>
/// 单向平台：可从下方跳上并站立；玩家站在上面时按下方向键可穿过。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(PlatformEffector2D))]
public class OneWayPlatform : MonoBehaviour
{
    [SerializeField] Vector2 colliderSize = new Vector2(1f, 0.18f);
    [SerializeField] Vector2 colliderOffset = new Vector2(0f, 0.38f);
    [SerializeField] Color gizmoColor = new Color(0.95f, 0.65f, 0.25f, 0.9f);

    BoxCollider2D boxCollider;
    PlatformEffector2D effector;
    Collider2D ignoredPlayerCollider;

    public Collider2D Collider => boxCollider;

    void Reset()
    {
        EnsureComponents();
    }

    void OnValidate()
    {
        EnsureComponents();
    }

    void Awake()
    {
        EnsureComponents();
    }

    protected void EnsureComponents()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        boxCollider.usedByEffector = true;
        boxCollider.isTrigger = false;
        boxCollider.size = colliderSize;
        boxCollider.offset = colliderOffset;

        effector = GetComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 180f;
    }

    public bool IsIgnoring(Collider2D playerCollider)
    {
        return ignoredPlayerCollider == playerCollider;
    }

    public void BeginDropThrough(Collider2D playerCollider)
    {
        if (playerCollider == null || boxCollider == null)
            return;

        ignoredPlayerCollider = playerCollider;
        Physics2D.IgnoreCollision(boxCollider, playerCollider, true);
    }

    public void UpdateDropThrough(Collider2D playerCollider, float gravityDirection)
    {
        if (ignoredPlayerCollider != playerCollider || boxCollider == null)
            return;

        if (HasClearedPlatform(playerCollider, gravityDirection))
            EndDropThrough(playerCollider);
    }

    public void EndDropThrough(Collider2D playerCollider)
    {
        if (ignoredPlayerCollider != playerCollider || boxCollider == null)
            return;

        Physics2D.IgnoreCollision(boxCollider, playerCollider, false);
        ignoredPlayerCollider = null;
    }

    bool HasClearedPlatform(Collider2D playerCollider, float gravityDirection)
    {
        var playerBounds = playerCollider.bounds;
        var platformBounds = boxCollider.bounds;

        if (gravityDirection < 0f)
            return playerBounds.max.y < platformBounds.min.y + 0.02f;

        return playerBounds.min.y > platformBounds.max.y - 0.02f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        var previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(colliderOffset, colliderSize);
        Gizmos.matrix = previousMatrix;
    }
}
