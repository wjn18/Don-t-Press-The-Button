using System.Collections;
using UnityEngine;

/// <summary>
/// 单向易碎平台：可从下方跳上并站立；玩家站在上面后开始抖动，短暂延迟后掉落。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class CrumblingPlatform : OneWayPlatform
{
    enum State
    {
        Idle,
        Shaking,
        Falling
    }

    [SerializeField] float crumbleDelay = 0.8f;
    [SerializeField] float shakeIntensity = 0.04f;
    [SerializeField] float shakeFrequency = 28f;
    [SerializeField] float fallGravityScale = 2.5f;
    [SerializeField] float destroyDelayAfterFall = 2f;

    Rigidbody2D rb;
    Vector3 restPosition;
    State state = State.Idle;
    Coroutine crumbleRoutine;

    void Reset()
    {
        EnsureComponents();
        EnsureRigidbody();
    }

    void OnValidate()
    {
        EnsureComponents();
        EnsureRigidbody();
    }

    void Awake()
    {
        EnsureComponents();
        EnsureRigidbody();
    }

    void EnsureRigidbody()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.simulated = true;
        rb.gravityScale = 0f;
        rb.constraints = RigidbodyConstraints2D.FreezeRotation;
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        TryBeginCrumble(collision);
    }

    void OnCollisionStay2D(Collision2D collision)
    {
        TryBeginCrumble(collision);
    }

    void TryBeginCrumble(Collision2D collision)
    {
        if (state != State.Idle)
            return;

        var player = collision.collider.GetComponent<PlayerController>();
        if (player == null)
            return;

        if (!IsPlayerStandingOnTop(player, collision.collider))
            return;

        BeginCrumble();
    }

    bool IsPlayerStandingOnTop(PlayerController player, Collider2D playerCollider)
    {
        if (!player.IsGrounded)
            return false;

        var playerBounds = playerCollider.bounds;
        var platformBounds = Collider.bounds;
        float platformTop = platformBounds.max.y;

        if (playerBounds.min.y < platformTop - 0.1f)
            return false;

        if (playerBounds.min.y > platformTop + 0.12f)
            return false;

        if (playerBounds.max.x <= platformBounds.min.x + 0.02f)
            return false;

        if (playerBounds.min.x >= platformBounds.max.x - 0.02f)
            return false;

        return true;
    }

    void BeginCrumble()
    {
        state = State.Shaking;
        restPosition = transform.position;
        crumbleRoutine = StartCoroutine(CrumbleSequence());
    }

    IEnumerator CrumbleSequence()
    {
        float elapsed = 0f;

        while (elapsed < crumbleDelay)
        {
            elapsed += Time.deltaTime;
            float shake = Mathf.Sin(elapsed * shakeFrequency * Mathf.PI * 2f) * shakeIntensity;
            transform.position = restPosition + new Vector3(shake, 0f, 0f);
            yield return null;
        }

        transform.position = restPosition;
        StartFall();
    }

    void StartFall()
    {
        state = State.Falling;
        Collider.enabled = false;
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = fallGravityScale;
        Destroy(gameObject, destroyDelayAfterFall);
    }

    void OnDisable()
    {
        if (crumbleRoutine != null)
        {
            StopCoroutine(crumbleRoutine);
            crumbleRoutine = null;
        }
    }
}
