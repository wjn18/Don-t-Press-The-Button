using UnityEngine;

/// <summary>
/// 地图反转垫：玩家触碰后触发关卡上下翻转。
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class MapFlipPad : MonoBehaviour
{
    [SerializeField] Vector2 triggerSize = new Vector2(0.8f, 0.35f);
    [SerializeField] float retriggerCooldown = 0.5f;

    float cooldownTimer;

    void Reset()
    {
        EnsureTriggerCollider();
    }

    void OnValidate()
    {
        retriggerCooldown = Mathf.Max(0f, retriggerCooldown);
        EnsureTriggerCollider();
    }

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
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
        if (cooldownTimer > 0f)
            return;

        if (other.GetComponent<PlayerController>() == null)
            return;

        var controller = MapFlipController.Instance;
        if (controller == null || !controller.CanFlip)
            return;

        controller.ToggleFlip(transform);
        cooldownTimer = retriggerCooldown;
    }
}
