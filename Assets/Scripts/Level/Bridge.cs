using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(BoxCollider2D))]
public class Bridge : MonoBehaviour
{
    [Header("Move")]
    [SerializeField] Vector2 moveDirection = Vector2.right;
    [SerializeField] float moveDistance = 2f;
    [SerializeField] float moveSpeed = 3f;
    [SerializeField] float arrivalThreshold = 0.01f;

    Rigidbody2D rb;
    Vector2 startPosition;
    Vector2 targetPosition;
    bool isPressed;

    public bool IsPressed => isPressed;

    SpriteRenderer spriteRenderer;
    BoxCollider2D boxCollider2D;

    void OnValidate()
    {
        moveDistance = Mathf.Max(0f, moveDistance);
        moveSpeed = Mathf.Max(0.01f, moveSpeed);
        arrivalThreshold = Mathf.Max(0.001f, arrivalThreshold);
        ApplyRigidbodySettings();
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        ApplyRigidbodySettings();
        startPosition = rb.position;
        targetPosition = GetPressedPosition();

        spriteRenderer = GetComponent<SpriteRenderer>();
        boxCollider2D = GetComponent<BoxCollider2D>();
        ApplySpriteRendererSettings();
    }

    private void ApplySpriteRendererSettings()
    {
        var size = boxCollider2D.size;
        size.x = spriteRenderer.size.x;
        size.y = spriteRenderer.size.y * 0.5f;
        boxCollider2D.size = size;
    }

    void FixedUpdate()
    {
        var destination = isPressed ? targetPosition : startPosition;
        var nextPosition = Vector2.MoveTowards(rb.position, destination, moveSpeed * Time.fixedDeltaTime);
        rb.MovePosition(nextPosition);

        if ((rb.position - destination).sqrMagnitude <= arrivalThreshold * arrivalThreshold)
            rb.MovePosition(destination);
    }

    public void Press()
    {
        SetPressed(true);
    }

    public void Release()
    {
        SetPressed(false);
    }

    public void SetPressed(bool pressed)
    {
        isPressed = pressed;
    }

    Vector2 GetPressedPosition()
    {
        if (moveDistance <= 0f)
            return startPosition;

        var direction = moveDirection.sqrMagnitude > 0f ? moveDirection.normalized : Vector2.right;
        return startPosition + direction * moveDistance;
    }

    void ApplyRigidbodySettings()
    {
        var body = GetComponent<Rigidbody2D>();
        if (body == null)
            return;

        body.bodyType = RigidbodyType2D.Kinematic;
        body.simulated = true;
        body.useFullKinematicContacts = true;
        body.gravityScale = 0f;
        body.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void OnDrawGizmosSelected()
    {
        var from = Application.isPlaying ? startPosition : (Vector2)transform.position;
        var direction = moveDirection.sqrMagnitude > 0f ? moveDirection.normalized : Vector2.right;
        var to = from + direction * Mathf.Max(0f, moveDistance);

        Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.95f);
        Gizmos.DrawLine(from, to);
        Gizmos.DrawWireSphere(from, 0.08f);
        Gizmos.DrawWireSphere(to, 0.12f);
    }
}
