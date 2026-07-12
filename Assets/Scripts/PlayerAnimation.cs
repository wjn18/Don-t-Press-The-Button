using UnityEngine;

/// <summary>
/// 根据 PlayerController 与 Rigidbody2D 状态驱动 Animator 参数。
/// Animator 需包含：Speed (float)、IsGrounded (bool)、IsDashing (bool)、VerticalSpeed (float)、IsClimbing (bool)、Hit (trigger)
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerAnimation : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int IsDashingHash = Animator.StringToHash("IsDashing");
    static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    static readonly int IsClimbingHash = Animator.StringToHash("IsClimbing");
    static readonly int HitHash = Animator.StringToHash("Hit");

    [SerializeField] PlayerController player;
    [SerializeField] PlayerDeath playerDeath;
    [SerializeField] Rigidbody2D rb;

    [Header("Walk 动画")]
    [SerializeField] float walkSpeedThreshold = 0.1f;
    [SerializeField] bool syncWalkAnimSpeed = true;
    [SerializeField] float referenceWalkSpeed = 6f;

    [Header("Climb 动画")]
    [SerializeField] float referenceClimbSpeed = 4.5f;

    Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();

        if (player == null)
            player = GetComponent<PlayerController>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (playerDeath == null)
            playerDeath = GetComponentInParent<PlayerDeath>();
    }

    public void PlayHit()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(HitHash);
        animator.SetTrigger(HitHash);
        animator.speed = 1f;
    }

    public void ResetToIdle()
    {
        if (animator == null)
            return;

        animator.ResetTrigger(HitHash);
        animator.Play("Idle", 0, 0f);
        animator.speed = 1f;
    }

    void Update()
    {
        if (animator == null || rb == null || player == null)
            return;

        if (playerDeath != null && playerDeath.IsDying)
            return;

        float horizontalSpeed = Mathf.Abs(rb.velocity.x);

        animator.SetFloat(SpeedHash, horizontalSpeed);
        animator.SetBool(IsGroundedHash, player.IsGrounded && !player.IsClimbing);
        animator.SetBool(IsDashingHash, player.IsDashing);
        animator.SetBool(IsClimbingHash, player.IsClimbing);
        animator.SetFloat(
            VerticalSpeedHash,
            player.IsClimbing ? Mathf.Abs(rb.velocity.y) : rb.velocity.y
        );

        UpdateAnimSpeed(horizontalSpeed);
    }

    void UpdateAnimSpeed(float horizontalSpeed)
    {
        if (!syncWalkAnimSpeed || referenceWalkSpeed <= 0f)
        {
            animator.speed = 1f;
            return;
        }

        var state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("Hit"))
        {
            animator.speed = 1f;
            return;
        }

        if (state.IsName("Climb"))
        {
            float climbSpeed = Mathf.Abs(rb.velocity.y);
            if (climbSpeed > walkSpeedThreshold && referenceClimbSpeed > 0f)
                animator.speed = Mathf.Clamp(climbSpeed / referenceClimbSpeed, 0.5f, 2f);
            else
                animator.speed = 0f;
            return;
        }

        if (state.IsName("Walk") && horizontalSpeed > walkSpeedThreshold)
            animator.speed = Mathf.Clamp(horizontalSpeed / referenceWalkSpeed, 0.5f, 2f);
        else
            animator.speed = 1f;
    }
}
