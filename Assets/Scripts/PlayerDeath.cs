using System.Collections;
using UnityEngine;

/// <summary>
/// 检测玩家是否掉出地图，黑幕过渡后在出生点重生。
/// </summary>
[RequireComponent(typeof(PlayerController))]
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerDeath : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] float fallbackOffsetBelowSpawn = 15f;

    [Header("黑幕过渡")]
    [SerializeField] float fadeOutDuration = 0.45f;
    [SerializeField] float blackHoldDuration = 0.12f;
    [SerializeField] float fadeInDuration = 0.45f;

    [Header("受击击退")]
    [SerializeField] float knockbackHorizontalForce = 10f;
    [SerializeField] float knockbackUpForce = 9f;

    LevelRoot levelRoot;
    Rigidbody2D rb;
    PlayerHealth playerHealth;
    bool isDying;
    PlayerAnimation playerAnimation;

    public bool IsDying => isDying;

    void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerController>();

        rb = GetComponent<Rigidbody2D>();
        playerHealth = GetComponent<PlayerHealth>();
        playerAnimation = GetComponentInChildren<PlayerAnimation>();
    }

    public void ApplyKnockbackFrom(Vector2 source)
    {
        ApplyKnockback(source);
    }

    void Start()
    {
        levelRoot = FindObjectOfType<LevelRoot>();
    }

    void Update()
    {
        if (isDying)
            return;

        if (IsPastKillLine())
            Kill();
    }

    public void Kill()
    {
        Kill(null);
    }

    public void Kill(Vector2? knockbackSource)
    {
        if (isDying)
            return;

        StartCoroutine(DeathSequence(knockbackSource));
    }

    bool IsPastKillLine()
    {
        float killY = GetKillY();
        bool flipped = MapFlipController.Instance != null && MapFlipController.Instance.IsFlipped;
        const float margin = 0.05f;

        return flipped
            ? transform.position.y > killY + margin
            : transform.position.y < killY - margin;
    }

    float GetKillY()
    {
        if (levelRoot?.KillLine != null)
            return levelRoot.KillLine.Y;

        if (levelRoot?.SpawnPoint != null)
            return levelRoot.SpawnPoint.Position.y - fallbackOffsetBelowSpawn;

        return transform.position.y - 100f;
    }

    IEnumerator DeathSequence(Vector2? knockbackSource)
    {
        isDying = true;
        ApplyKnockback(knockbackSource);
        playerAnimation?.PlayHit();
        PlayerInput.SetEnabled(false);

        var fade = ScreenFade.Instance;
        if (fade != null)
        {
            yield return fade.FadeTo(1f, fadeOutDuration);

            if (blackHoldDuration > 0f)
                yield return new WaitForSeconds(blackHoldDuration);
        }

        PerformRespawn();

        if (fade != null)
            yield return fade.FadeTo(0f, fadeInDuration);

        if (levelRoot?.definition != null)
            levelRoot.definition.ApplyInputRestrictions();
        else
            PlayerInput.SetEnabled(true);

        isDying = false;
    }

    void PerformRespawn()
    {
        var spawnPoint = levelRoot?.SpawnPoint;
        if (spawnPoint == null)
        {
            Debug.LogWarning("[PlayerDeath] 未找到出生点，无法重生。");
            return;
        }

        transform.position = spawnPoint.Position;

        var pickup = player.GetComponent<PlayerPickup>();
        if (pickup != null)
            pickup.ClearHeld();

        player.ResetState();
        playerHealth?.ResetHealth();
        playerAnimation?.ResetToIdle();
    }

    void ApplyKnockback(Vector2? knockbackSource)
    {
        if (player == null || rb == null)
            return;

        if (!knockbackSource.HasValue)
            return;

        Vector2 away = (Vector2)transform.position - knockbackSource.Value;
        float horizontalDir = Mathf.Abs(away.x) > 0.05f
            ? Mathf.Sign(away.x)
            : -player.FacingDirection;

        float upVelocity = -player.GravityDirection * knockbackUpForce;
        player.Bounce(new Vector2(horizontalDir * knockbackHorizontalForce, upVelocity));
    }
}
