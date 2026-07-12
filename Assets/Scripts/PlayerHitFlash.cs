using UnityEngine;

/// <summary>
/// 受击无敌期间让角色 Sprite 闪烁，挂在带 SpriteRenderer 的子物体上（如 PlayerAnimator）。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerHitFlash : MonoBehaviour
{
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] float blinkInterval = 0.08f;

    PlayerHealth playerHealth;
    PlayerDeath playerDeath;
    float nextBlinkTime;
    bool isFlashing;
    bool spriteVisible = true;

    void Awake()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        playerHealth = GetComponentInParent<PlayerHealth>();
        playerDeath = GetComponentInParent<PlayerDeath>();
    }

    void OnDisable()
    {
        SetSpriteVisible(true);
        isFlashing = false;
    }

    void Update()
    {
        if (spriteRenderer == null)
            return;

        bool shouldFlash = ShouldFlash();
        if (!shouldFlash)
        {
            if (isFlashing)
            {
                SetSpriteVisible(true);
                isFlashing = false;
            }

            return;
        }

        if (!isFlashing)
        {
            isFlashing = true;
            spriteVisible = true;
            SetSpriteVisible(false);
            nextBlinkTime = Time.time + blinkInterval;
            return;
        }

        if (Time.time < nextBlinkTime)
            return;

        spriteVisible = !spriteVisible;
        SetSpriteVisible(spriteVisible);
        nextBlinkTime = Time.time + blinkInterval;
    }

    bool ShouldFlash()
    {
        if (playerDeath != null && playerDeath.IsDying)
            return true;

        return playerHealth != null && playerHealth.IsInvincible;
    }

    void SetSpriteVisible(bool visible)
    {
        spriteRenderer.enabled = visible;
    }
}
