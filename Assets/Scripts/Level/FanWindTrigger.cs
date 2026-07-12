using UnityEngine;

/// <summary>
/// 挂在 WindZone 子物体上，把触发器事件转发给父级 Fan。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class FanWindTrigger : MonoBehaviour
{
    Fan fan;

    public void Initialize(Fan owner)
    {
        fan = owner;
    }

    void OnTriggerStay2D(Collider2D other)
    {
        if (fan == null)
            return;

        var rb = other.attachedRigidbody;
        if (rb != null)
            fan.RegisterWindTarget(rb);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (fan == null)
            return;

        var rb = other.attachedRigidbody;
        if (rb != null)
            fan.UnregisterWindTarget(rb);
    }
}
