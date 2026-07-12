using UnityEngine;

/// <summary>
/// 弹簧垫：玩家触碰后沿本地 Y 轴方向反弹。旋转物体即可横放或倒放。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class SpringPad : MonoBehaviour
{
    [SerializeField] Color gizmoColor = new Color(0.35f, 0.9f, 0.45f, 0.9f);
    [SerializeField] Vector2 triggerSize = new Vector2(1f, 0.35f);
    [SerializeField] float bounceVelocity = 14f;
    [Tooltip("沿弹簧法线方向压入的速度需超过此值才触发，避免横向走过时误弹。")]
    [SerializeField] float approachSpeedThreshold = 1f;
    [Tooltip("沿弹簧法线方向离开的速度超过此值时不触发，避免弹起后重复弹射。")]
    [SerializeField] float leaveSpeedThreshold = 0.5f;
    [SerializeField] Animator springAnimator;

    void Reset()
    {
        EnsureTriggerCollider();
    }

    void OnValidate()
    {
        EnsureTriggerCollider();
    }

    void Awake()
    {
        if (springAnimator == null)
            springAnimator = GetComponentInChildren<Animator>();
    }

    Vector2 BounceDirection => ((Vector2)transform.up).normalized;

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
        var player = other.GetComponent<PlayerController>();
        if (player == null)
            return;

        var rb = other.attachedRigidbody;
        if (rb == null)
            return;

        var bounceDir = BounceDirection;
        float parallelSpeed = Vector2.Dot(rb.velocity, bounceDir);

        // 必须沿弹簧法线反方向压入（地面弹簧即从上落下），横向走过时 parallelSpeed≈0 不会触发。
        if (parallelSpeed > -approachSpeedThreshold)
            return;

        if (parallelSpeed > leaveSpeedThreshold)
            return;

        float launchSpeed = bounceVelocity;

        var perpendicular = rb.velocity - parallelSpeed * bounceDir;
        var launchVelocity = perpendicular + bounceDir * launchSpeed;

        springAnimator?.SetTrigger("Bounce");
        player.Bounce(launchVelocity);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;

        var previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.zero, triggerSize);
        Gizmos.DrawLine(Vector3.zero, Vector3.up * 0.55f);
        Gizmos.matrix = previousMatrix;
    }
}
