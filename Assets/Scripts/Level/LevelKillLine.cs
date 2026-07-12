using UnityEngine;

/// <summary>
/// 死亡线：玩家 Y 坐标低于此线时视为掉出地图。
/// 放在 LevelRoot 下，在 Scene 视图中拖动调整高度。
/// </summary>
public class LevelKillLine : MonoBehaviour
{
    [SerializeField] Color gizmoColor = new Color(1f, 0.25f, 0.25f, 0.9f);
    [SerializeField] float gizmoWidth = 30f;

    public float Y => transform.position.y;

    void OnDrawGizmos()
    {
        DrawLine(gizmoColor);
    }

    void OnDrawGizmosSelected()
    {
        DrawLine(Color.white);
    }

    void DrawLine(Color color)
    {
        Gizmos.color = color;
        var center = transform.position;
        Gizmos.DrawLine(
            new Vector3(center.x - gizmoWidth * 0.5f, center.y, center.z),
            new Vector3(center.x + gizmoWidth * 0.5f, center.y, center.z));
    }
}
