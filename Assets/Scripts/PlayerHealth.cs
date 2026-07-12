using System;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 玩家血量：以半颗心为单位存储与结算（1 滴血 = 半颗心）。
/// </summary>
[RequireComponent(typeof(PlayerDeath))]
public class PlayerHealth : MonoBehaviour
{
    [Tooltip("最大血量（半颗心为单位）。例如 3 = 一格半，6 = 三颗心。")]
    [FormerlySerializedAs("maxHearts")]
    [SerializeField] int maxHalfHearts = 3;
    [SerializeField] float invincibilityDuration = 1.2f;

    PlayerDeath playerDeath;
    PlayerAnimation playerAnimation;
    float invincibleUntil;
    int currentHalfHearts;

    public int MaxHalfHearts => maxHalfHearts;
    public int CurrentHalfHearts => currentHalfHearts;
    public int HeartSlotCount => (maxHalfHearts + 1) / 2;
    public bool IsInvincible => Time.time < invincibleUntil;

    public event Action OnChanged;

    void Awake()
    {
        playerDeath = GetComponent<PlayerDeath>();
        playerAnimation = GetComponentInChildren<PlayerAnimation>();
        ResetHealth();
    }

    public void ResetHealth()
    {
        currentHalfHearts = maxHalfHearts;
        invincibleUntil = 0f;
        OnChanged?.Invoke();
    }

    /// <summary>
    /// 造成伤害。halfHearts=1 扣半颗心，2 扣一整颗心。
    /// </summary>
    public bool TakeDamage(int halfHearts = 1, Vector2? knockbackSource = null)
    {
        if (playerDeath != null && playerDeath.IsDying)
            return false;

        if (IsInvincible || halfHearts <= 0)
            return false;

        currentHalfHearts = Mathf.Max(0, currentHalfHearts - halfHearts);
        invincibleUntil = Time.time + invincibilityDuration;
        OnChanged?.Invoke();

        if (currentHalfHearts <= 0)
        {
            playerDeath?.Kill(knockbackSource);
            return true;
        }

        playerAnimation?.PlayHit();

        if (knockbackSource.HasValue)
            playerDeath?.ApplyKnockbackFrom(knockbackSource.Value);

        return true;
    }

    /// <summary>
    /// 恢复生命。halfHearts=1 回半颗心，2 回一整颗心。
    /// </summary>
    public void Heal(int halfHearts = 2)
    {
        if (halfHearts <= 0)
            return;

        currentHalfHearts = Mathf.Min(maxHalfHearts, currentHalfHearts + halfHearts);
        OnChanged?.Invoke();
    }
}
