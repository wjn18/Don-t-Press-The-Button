using UnityEngine;

/// <summary>
/// 梯子段：玩家进入触发区后可上下攀爬。middle / top / bottom 可纵向拼接。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class Ladder : MonoBehaviour
{
    [SerializeField] Vector2 triggerSize = new Vector2(0.65f, 1f);
    [SerializeField] Vector2 triggerOffset = Vector2.zero;
    [SerializeField] Color gizmoColor = new Color(0.4f, 0.75f, 1f, 0.35f);

    BoxCollider2D trigger;

    public Bounds ClimbBounds => trigger != null ? trigger.bounds : new Bounds(transform.position, triggerSize);
    public float CenterX => transform.position.x;

    void Reset()
    {
        EnsureTrigger();
    }

    void OnValidate()
    {
        EnsureTrigger();
    }

    void Awake()
    {
        EnsureTrigger();
    }

    void EnsureTrigger()
    {
        trigger = GetComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = triggerSize;
        trigger.offset = triggerOffset;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponent<PlayerController>();
        player?.RegisterLadder(this);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        var player = other.GetComponent<PlayerController>();
        player?.UnregisterLadder(this);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = gizmoColor;
        var previousMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube((Vector3)triggerOffset, triggerSize);
        Gizmos.matrix = previousMatrix;
    }
}
