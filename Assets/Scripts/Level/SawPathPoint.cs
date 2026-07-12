using UnityEngine;

/// <summary>
/// 电锯路径点标记，仅用于 Scene 视图可视化。
/// </summary>
public class SawPathPoint : MonoBehaviour
{
    [SerializeField] Color gizmoColor = new Color(1f, 0.35f, 0.35f, 0.9f);
    [SerializeField] float gizmoRadius = 0.12f;

    void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawWireSphere(transform.position, gizmoRadius);
    }
}
