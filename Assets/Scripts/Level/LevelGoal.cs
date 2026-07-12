using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 关卡终点，玩家进入触发器后视为到达终点。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelGoal : MonoBehaviour
{
    [SerializeField] Color gizmoColor = new Color(1f, 0.85f, 0.2f, 0.9f);
    [SerializeField] Vector2 triggerSize = new Vector2(1f, 2f);
    public UnityEvent onGoalReached;

    public bool IsReached { get; private set; }

    void Reset()
    {
        EnsureTriggerCollider();
    }

    void OnValidate()
    {
        EnsureTriggerCollider();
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
        if (IsReached || other.GetComponent<PlayerController>() == null)
            return;

        IsReached = true;
        onGoalReached?.Invoke();
        Debug.Log($"[LevelGoal] 玩家到达终点：{name}");
    }

    void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireCube(transform.position, triggerSize);
    }
}
