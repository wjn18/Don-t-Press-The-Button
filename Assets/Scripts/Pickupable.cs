using UnityEngine;

/// <summary>
/// 可被玩家拾取、放下或交换的物体。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class Pickupable : MonoBehaviour
{
    [SerializeField] Vector3 holdLocalOffset = Vector3.zero;
    [SerializeField] Vector3 holdLocalScale = Vector3.one;
    [SerializeField] float interactRadius = 1f;
    [SerializeField] Color gizmoColor = new Color(0.95f, 0.75f, 0.2f, 0.85f);

    Rigidbody2D rb;
    Collider2D bodyCollider;
    Transform sceneParent;
    Vector3 worldLocalScale;

    public bool IsHeld { get; private set; }
    public PlayerPickup Holder { get; private set; }
    public float InteractRadius => interactRadius;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        sceneParent = transform.parent;
        worldLocalScale = transform.localScale;
    }

    void OnValidate()
    {
        interactRadius = Mathf.Max(0.1f, interactRadius);

        holdLocalScale.x = Mathf.Max(0.01f, holdLocalScale.x);
        holdLocalScale.y = Mathf.Max(0.01f, holdLocalScale.y);
        holdLocalScale.z = Mathf.Max(0.01f, holdLocalScale.z);
    }

    public bool IsWithinInteractRange(Vector2 playerPosition)
    {
        float sqrDistance = ((Vector2)transform.position - playerPosition).sqrMagnitude;
        return sqrDistance <= interactRadius * interactRadius;
    }
    public void AttachTo(PlayerPickup holder, Transform holdPoint)
    {
        IsHeld = true;
        Holder = holder;

        worldLocalScale = transform.localScale;

        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = false;
        bodyCollider.enabled = false;

        transform.SetParent(holdPoint);
        transform.localPosition = holdLocalOffset;
        transform.localRotation = Quaternion.identity;
        transform.localScale = holdLocalScale;
    }

    public void PlaceAt(Vector2 worldPosition)
    {
        IsHeld = false;
        Holder = null;

        transform.SetParent(sceneParent);
        transform.position = worldPosition;
        transform.rotation = Quaternion.identity;
        transform.localScale = worldLocalScale;

        bodyCollider.enabled = true;
        rb.simulated = true;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
