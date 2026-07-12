using UnityEngine;

/// <summary>
/// 2D 正交摄像机平滑跟随目标（通常为玩家）。
/// 目标 Rigidbody2D 建议开启 Interpolate，避免物理步进与渲染帧不同步导致抖动。
/// </summary>
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Vector3 offset = new Vector3(0f, 0f, -10f);
    [SerializeField] float smoothTime = 0.12f;
    [SerializeField] bool followX = true;
    [SerializeField] bool followY = true;

    Vector3 velocity;

    public Transform Target => target;

    public void SetTarget(Transform newTarget)
    {
        target = newTarget;
        velocity = Vector3.zero;
    }

    void LateUpdate()
    {
        if (target == null)
        {
            var player = FindObjectOfType<PlayerController>();
            if (player != null)
                SetTarget(player.transform);
            else
                return;
        }

        // 使用 transform.position，以读取 Rigidbody2D 插值后的渲染位置（勿用 rb.position）。
        var targetPosition = target.position;
        var current = transform.position;
        var desired = new Vector3(
            followX ? targetPosition.x + offset.x : current.x,
            followY ? targetPosition.y + offset.y : current.y,
            offset.z
        );

        transform.position = Vector3.SmoothDamp(
            current,
            desired,
            ref velocity,
            smoothTime,
            Mathf.Infinity,
            Time.deltaTime
        );
    }
}
