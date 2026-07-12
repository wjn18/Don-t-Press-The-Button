using UnityEngine;

public enum SawPathMode
{
    Loop,
    PingPong
}

/// <summary>
/// 沿路径点移动的电锯。挂在 Body 上，根物体 PathPoints 保持不动。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class MovingSaw : MonoBehaviour
{
    [Header("路径")]
    [SerializeField] Transform[] waypoints;
    [SerializeField] SawPathMode pathMode = SawPathMode.PingPong;
    [SerializeField] bool startAtFirstPoint = true;

    [Header("移动")]
    [SerializeField] float moveSpeed = 3f;
    [SerializeField] float arrivalThreshold = 0.02f;
    [SerializeField] float waitAtPoint;

    [Header("伤害")]
    [Tooltip("伤害量，以半颗心为单位。1 = 半颗心，2 = 一整颗心。")]
    [SerializeField] int damageHalfHearts = 1;

    [Header("表现")]
    [SerializeField] Transform visual;
    [SerializeField] float rotationSpeed = 540f;
    [SerializeField] float triggerRadius = 0.42f;

    int currentIndex;
    int stepDirection = 1;
    float waitTimer;
    bool isMoving;

    void OnValidate()
    {
        moveSpeed = Mathf.Max(0.01f, moveSpeed);
        arrivalThreshold = Mathf.Max(0.001f, arrivalThreshold);
        waitAtPoint = Mathf.Max(0f, waitAtPoint);
        rotationSpeed = Mathf.Max(0f, rotationSpeed);
        triggerRadius = Mathf.Max(0.05f, triggerRadius);
        damageHalfHearts = Mathf.Max(1, damageHalfHearts);
        ApplyColliderSettings();
    }

    void Awake()
    {
        ApplyColliderSettings();

        if (startAtFirstPoint && waypoints != null && waypoints.Length > 0 && waypoints[0] != null)
            transform.position = waypoints[0].position;

        currentIndex = 0;
        stepDirection = 1;
        isMoving = HasValidPath();
    }

    void Update()
    {
        if (visual != null && rotationSpeed > 0f)
            visual.Rotate(0f, 0f, -rotationSpeed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        if (!isMoving)
            return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        MoveAlongPath();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    void TryDamagePlayer(Collider2D other)
    {
        var health = other.GetComponent<PlayerHealth>();
        if (health != null)
        {
            health.TakeDamage(damageHalfHearts, transform.position);
            return;
        }

        var death = other.GetComponent<PlayerDeath>();
        if (death != null)
            death.Kill(transform.position);
    }

    void MoveAlongPath()
    {
        var target = waypoints[currentIndex];
        if (target == null)
        {
            AdvanceIndex();
            return;
        }

        transform.position = Vector2.MoveTowards(
            transform.position,
            target.position,
            moveSpeed * Time.fixedDeltaTime);

        if (((Vector2)transform.position - (Vector2)target.position).sqrMagnitude > arrivalThreshold * arrivalThreshold)
            return;

        transform.position = target.position;
        waitTimer = waitAtPoint;
        AdvanceIndex();
    }

    void AdvanceIndex()
    {
        if (waypoints == null || waypoints.Length <= 1)
            return;

        if (pathMode == SawPathMode.Loop)
        {
            currentIndex = (currentIndex + 1) % waypoints.Length;
            return;
        }

        int nextIndex = currentIndex + stepDirection;
        if (nextIndex >= 0 && nextIndex < waypoints.Length)
        {
            currentIndex = nextIndex;
            return;
        }

        stepDirection = -stepDirection;
        currentIndex += stepDirection;
    }

    bool HasValidPath()
    {
        if (waypoints == null || waypoints.Length < 2)
            return false;

        int validCount = 0;
        foreach (var point in waypoints)
        {
            if (point != null)
                validCount++;
        }

        return validCount >= 2;
    }

    void ApplyColliderSettings()
    {
        var rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;

        if (GetComponent<CircleCollider2D>() is CircleCollider2D circle)
        {
            circle.isTrigger = true;
            circle.radius = triggerRadius;
        }
    }

    void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length == 0)
            return;

        Gizmos.color = pathMode == SawPathMode.Loop
            ? new Color(1f, 0.55f, 0.2f, 0.95f)
            : new Color(0.35f, 0.75f, 1f, 0.95f);

        for (int i = 0; i < waypoints.Length; i++)
        {
            var point = waypoints[i];
            if (point == null)
                continue;

            Gizmos.DrawWireSphere(point.position, 0.12f);

            Transform next = pathMode == SawPathMode.Loop
                ? waypoints[(i + 1) % waypoints.Length]
                : i + 1 < waypoints.Length ? waypoints[i + 1] : i > 0 ? waypoints[i - 1] : null;

            if (next != null)
                Gizmos.DrawLine(point.position, next.position);
        }
    }
}
