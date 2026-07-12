using UnityEngine;

public enum BeePathMode
{
    Loop,
    PingPong
}

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Bee : MonoBehaviour
{
    enum BeeState
    {
        Patrol,
        Chase
    }

    [Header("Patrol")]
    [SerializeField] Transform[] waypoints;
    [SerializeField] BeePathMode pathMode = BeePathMode.PingPong;
    [SerializeField] bool startAtFirstPoint = true;
    [SerializeField] float patrolSpeed = 2f;
    [SerializeField] float arrivalThreshold = 0.03f;
    [SerializeField] float waitAtPoint = 0.2f;

    [Header("Vision")]
    [SerializeField] float visionRange = 4f;
    [SerializeField] float maxChaseDistance = 6f;
    [SerializeField] float chaseSpeed = 4f;

    [Header("Vision Display")]
    [SerializeField] bool showVisionRange = true;
    [SerializeField] Color visionRangeColor = new Color(1f, 0.85f, 0.2f, 0.16f);
    [SerializeField] Color alertedVisionRangeColor = new Color(1f, 0.1f, 0.05f, 0.45f);
    [SerializeField] float visionLineWidth = 0.04f;
    [SerializeField] int visionLineSegments = 96;
    [SerializeField] LineRenderer visionRangeRenderer;

    [Header("Damage")]
    [SerializeField] int damageHalfHearts = 1;

    [Header("Visual")]
    [SerializeField] SpriteRenderer visualRenderer;
    [SerializeField] Sprite[] flyingSprites;
    [SerializeField] Sprite restSprite;
    [SerializeField] float frameRate = 12f;
    [SerializeField] float triggerRadius = 0.35f;
    [SerializeField] bool spriteFacesRightByDefault;

    PlayerController target;
    BeeState state;
    Vector2 chaseOrigin;
    int currentIndex;
    int stepDirection = 1;
    float waitTimer;
    float frameTimer;
    int frameIndex;
    Vector2 lastPosition;

    void Reset()
    {
        visualRenderer = GetComponentInChildren<SpriteRenderer>();
        ApplyColliderSettings();
    }

    void OnValidate()
    {
        patrolSpeed = Mathf.Max(0.01f, patrolSpeed);
        chaseSpeed = Mathf.Max(0.01f, chaseSpeed);
        visionRange = Mathf.Max(0.1f, visionRange);
        maxChaseDistance = Mathf.Max(visionRange, maxChaseDistance);
        arrivalThreshold = Mathf.Max(0.001f, arrivalThreshold);
        waitAtPoint = Mathf.Max(0f, waitAtPoint);
        damageHalfHearts = Mathf.Max(1, damageHalfHearts);
        frameRate = Mathf.Max(1f, frameRate);
        triggerRadius = Mathf.Max(0.05f, triggerRadius);
        visionLineWidth = Mathf.Max(0.005f, visionLineWidth);
        visionLineSegments = Mathf.Max(12, visionLineSegments);
        ApplyColliderSettings();
        UpdateVisionRangeRenderer();
    }

    void Awake()
    {
        ApplyColliderSettings();
        EnsureVisionRangeRenderer();
        UpdateVisionRangeRenderer();

        if (startAtFirstPoint && waypoints != null && waypoints.Length > 0 && waypoints[0] != null)
            transform.position = waypoints[0].position;

        lastPosition = transform.position;
        currentIndex = 0;
        stepDirection = 1;
        state = BeeState.Patrol;
    }

    void Update()
    {
        AcquireTargetIfNeeded();
        AnimateVisual();
        UpdateFacing();
        UpdateVisionRangeRenderer();
        lastPosition = transform.position;
    }

    void FixedUpdate()
    {
        if (state == BeeState.Chase)
        {
            ChaseTarget();
            return;
        }

        if (CanSeeTarget())
        {
            BeginChase();
            return;
        }

        Patrol();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other);
    }

    void AcquireTargetIfNeeded()
    {
        if (target == null)
            target = FindObjectOfType<PlayerController>();
    }

    bool CanSeeTarget()
    {
        if (target == null)
            return false;

        float sqrVision = visionRange * visionRange;
        return ((Vector2)target.transform.position - (Vector2)transform.position).sqrMagnitude <= sqrVision;
    }

    void BeginChase()
    {
        chaseOrigin = transform.position;
        state = BeeState.Chase;
    }

    void ChaseTarget()
    {
        if (target == null)
        {
            EndChase();
            return;
        }

        Vector2 targetPosition = target.transform.position;
        float sqrMax = maxChaseDistance * maxChaseDistance;
        if (((Vector2)transform.position - chaseOrigin).sqrMagnitude > sqrMax
            || (targetPosition - chaseOrigin).sqrMagnitude > sqrMax)
        {
            EndChase();
            return;
        }

        transform.position = Vector2.MoveTowards(
            transform.position,
            targetPosition,
            chaseSpeed * Time.fixedDeltaTime);
    }

    void EndChase()
    {
        state = BeeState.Patrol;
        waitTimer = 0f;
        currentIndex = FindNearestWaypointIndex();
    }

    void Patrol()
    {
        if (!HasValidPath())
            return;

        if (waitTimer > 0f)
        {
            waitTimer -= Time.fixedDeltaTime;
            return;
        }

        Transform targetPoint = waypoints[currentIndex];
        if (targetPoint == null)
        {
            AdvanceIndex();
            return;
        }

        transform.position = Vector2.MoveTowards(
            transform.position,
            targetPoint.position,
            patrolSpeed * Time.fixedDeltaTime);

        if (((Vector2)transform.position - (Vector2)targetPoint.position).sqrMagnitude > arrivalThreshold * arrivalThreshold)
            return;

        transform.position = targetPoint.position;
        waitTimer = waitAtPoint;
        AdvanceIndex();
    }

    void AdvanceIndex()
    {
        if (waypoints == null || waypoints.Length <= 1)
            return;

        if (pathMode == BeePathMode.Loop)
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

    int FindNearestWaypointIndex()
    {
        if (waypoints == null || waypoints.Length == 0)
            return 0;

        int nearest = 0;
        float nearestSqrDistance = float.PositiveInfinity;
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
                continue;

            float sqrDistance = ((Vector2)waypoints[i].position - (Vector2)transform.position).sqrMagnitude;
            if (sqrDistance < nearestSqrDistance)
            {
                nearest = i;
                nearestSqrDistance = sqrDistance;
            }
        }

        return nearest;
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

    void AnimateVisual()
    {
        if (visualRenderer == null || flyingSprites == null || flyingSprites.Length == 0)
            return;

        frameTimer += Time.deltaTime;
        float frameDuration = 1f / frameRate;
        if (frameTimer < frameDuration)
            return;

        frameTimer -= frameDuration;
        frameIndex = (frameIndex + 1) % flyingSprites.Length;
        if (flyingSprites[frameIndex] != null)
            visualRenderer.sprite = flyingSprites[frameIndex];
    }

    void UpdateFacing()
    {
        if (visualRenderer == null)
            return;

        float deltaX = transform.position.x - lastPosition.x;
        if (Mathf.Abs(deltaX) > 0.001f)
            visualRenderer.flipX = spriteFacesRightByDefault ? deltaX < 0f : deltaX > 0f;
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

    void ApplyColliderSettings()
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.simulated = true;
            rb.gravityScale = 0f;
        }

        if (GetComponent<CircleCollider2D>() is CircleCollider2D circle)
        {
            circle.isTrigger = true;
            circle.radius = triggerRadius;
        }
        else if (GetComponent<Collider2D>() is Collider2D bodyCollider)
        {
            bodyCollider.isTrigger = true;
        }
    }

    void EnsureVisionRangeRenderer()
    {
        if (visionRangeRenderer != null)
            return;

        var displayObject = new GameObject("VisionRange");
        displayObject.transform.SetParent(transform, false);
        visionRangeRenderer = displayObject.AddComponent<LineRenderer>();
        visionRangeRenderer.useWorldSpace = false;
        visionRangeRenderer.loop = true;
        visionRangeRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        visionRangeRenderer.receiveShadows = false;
        visionRangeRenderer.sortingOrder = 2;

        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
            visionRangeRenderer.material = new Material(shader);
    }

    void UpdateVisionRangeRenderer()
    {
        if (visionRangeRenderer == null)
            return;

        visionRangeRenderer.enabled = showVisionRange;
        if (!showVisionRange)
            return;

        Color displayColor = state == BeeState.Chase ? alertedVisionRangeColor : visionRangeColor;
        visionRangeRenderer.startColor = displayColor;
        visionRangeRenderer.endColor = displayColor;
        visionRangeRenderer.startWidth = visionLineWidth;
        visionRangeRenderer.endWidth = visionLineWidth;
        visionRangeRenderer.positionCount = visionLineSegments;

        for (int i = 0; i < visionLineSegments; i++)
        {
            float angle = i / (float)visionLineSegments * Mathf.PI * 2f;
            visionRangeRenderer.SetPosition(i, new Vector3(
                Mathf.Cos(angle) * visionRange,
                Mathf.Sin(angle) * visionRange,
                0f));
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, visionRange);

        Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.35f);
        Gizmos.DrawWireSphere(Application.isPlaying && state == BeeState.Chase ? chaseOrigin : (Vector2)transform.position, maxChaseDistance);

        if (waypoints == null || waypoints.Length == 0)
            return;

        Gizmos.color = new Color(1f, 0.65f, 0.15f, 0.95f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            Transform point = waypoints[i];
            if (point == null)
                continue;

            Gizmos.DrawWireSphere(point.position, 0.12f);

            if (i + 1 < waypoints.Length && waypoints[i + 1] != null)
                Gizmos.DrawLine(point.position, waypoints[i + 1].position);
            else if (pathMode == BeePathMode.Loop && waypoints.Length > 1 && waypoints[0] != null)
                Gizmos.DrawLine(point.position, waypoints[0].position);
        }
    }
}
