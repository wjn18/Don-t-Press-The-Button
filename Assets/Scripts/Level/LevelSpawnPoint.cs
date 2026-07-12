using UnityEngine;

/// <summary>
/// 玩家出生点标记，策划在 Scene 视图中拖动摆放。
/// </summary>
public class LevelSpawnPoint : MonoBehaviour
{
    [SerializeField] Color gizmoColor = new Color(0.2f, 0.9f, 0.3f, 0.9f);
    [SerializeField] float gizmoRadius = 0.35f;

    public Vector3 Position => transform.position;

    void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, gizmoRadius);

        var top = transform.position + Vector3.up * gizmoRadius * 1.5f;
        Gizmos.DrawLine(transform.position, top);
        Gizmos.DrawLine(top + Vector3.left * 0.15f, top + Vector3.right * 0.15f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.white;
        Gizmos.DrawWireSphere(transform.position, gizmoRadius + 0.05f);
    }
}
