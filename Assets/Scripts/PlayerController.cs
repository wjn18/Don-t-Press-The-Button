using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 2D 平台跳跃主角控制器：左右移动、跳跃、冲刺。
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerDeath))]
public class PlayerController : MonoBehaviour
{
    [Header("移动")]
    [SerializeField] float moveSpeed = 6f;
    [SerializeField] float acceleration = 30f;
    [SerializeField] float deceleration = 40f;

    [Header("跳跃")]
    [SerializeField] float jumpForce = 12f;
    [SerializeField] float coyoteTime = 0.12f;
    [SerializeField] float jumpBufferTime = 0.1f;

    [Header("冲刺")]
    [SerializeField] float dashSpeed = 15f;
    [SerializeField] float dashDuration = 0.18f;
    [SerializeField] float dashCooldown = 0.45f;
    [SerializeField] bool allowAirDash = true;
    [SerializeField] float downDashSpeed = 18f;
    [Tooltip("关闭碰撞体可穿墙，但结束时容易与地面重叠并被物理引擎顶起。一般保持关闭。")]
    [SerializeField] bool disableColliderDuringDash = false;

    enum DashType
    {
        None,
        Horizontal,
        Downward
    }

    [Header("地面检测")]
    [SerializeField] Transform groundCheck;
    [SerializeField] Vector2 groundCheckSize = new Vector2(0.55f, 0.08f);
    [SerializeField] LayerMask groundLayer = ~0;

    [Header("朝向")]
    [SerializeField] bool flipSpriteOnMove = true;

    [Header("外力弹射")]
    [SerializeField] float launchControlLockDuration = 0.12f;

    [Header("爬梯")]
    [SerializeField] float climbSpeed = 4.5f;
    [SerializeField] float climbSnapXSpeed = 14f;
    [SerializeField] float climbHorizontalSpeedFactor = 0.35f;
    [SerializeField] float climbTopBottomPadding = 0.35f;

    Rigidbody2D rb;
    Collider2D bodyCollider;
    PlayerDeath playerDeath;

    float coyoteCounter;
    float jumpBufferCounter;
    float dashCooldownCounter;
    float dashTimeCounter;

    bool isDashing;
    int facingDirection = 1;
    int dashDirection;
    float lastMoveIntent;
    float launchControlLockTimer;
    DashType dashType = DashType.None;
    int forcedWalkDirection;
    float forcedWalkTimer;
    float forcedWalkSpeed;
    bool forcedWalkHasDurationLimit;
    bool forcedWalkStartedThisFrame;
    float gravityDirection = -1f;
    float baseGravityScale;
    OneWayPlatform droppingThroughPlatform;
    readonly List<Ladder> overlappingLadders = new List<Ladder>();
    bool isClimbing;

    public bool IsGrounded { get; private set; }
    public bool IsClimbing => isClimbing;
    public bool IsDashing => isDashing;
    public bool IsForceWalking => forcedWalkDirection != 0;
    public int FacingDirection => facingDirection;
    public float GravityDirection => gravityDirection;

    public void RegisterLadder(Ladder ladder)
    {
        if (ladder == null || overlappingLadders.Contains(ladder))
            return;

        overlappingLadders.Add(ladder);
    }

    public void UnregisterLadder(Ladder ladder)
    {
        if (ladder == null)
            return;

        overlappingLadders.Remove(ladder);
        if (overlappingLadders.Count == 0)
            ExitClimbing();
    }

    public void SetForcedWalk(int direction, float speed, bool limitDuration, float duration)
    {
        if (direction == 0)
        {
            ClearForcedWalk();
            return;
        }

        if (limitDuration && duration <= 0f)
        {
            ClearForcedWalk();
            return;
        }

        if (isDashing)
            EndDash();

        forcedWalkDirection = direction > 0 ? 1 : -1;
        forcedWalkSpeed = speed > 0f ? speed : moveSpeed;
        forcedWalkHasDurationLimit = limitDuration;
        forcedWalkTimer = limitDuration ? Mathf.Max(forcedWalkTimer, duration) : 0f;
        forcedWalkStartedThisFrame = true;
        facingDirection = forcedWalkDirection;
        ApplyFacingVisual();
        rb.velocity = new Vector2(forcedWalkDirection * forcedWalkSpeed, rb.velocity.y);
        PlayerInput.ClearMovePressLatches();
    }

    public void ClearForcedWalk()
    {
        forcedWalkDirection = 0;
        forcedWalkTimer = 0f;
        forcedWalkSpeed = 0f;
        forcedWalkHasDurationLimit = false;
    }

    public void Bounce(Vector2 velocity)
    {
        if (isDashing)
            EndDash();

        rb.velocity = velocity;
        launchControlLockTimer = launchControlLockDuration;
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
    }

    public void BounceVertical(float verticalVelocity)
    {
        Bounce(new Vector2(rb.velocity.x, verticalVelocity));
    }

    public void OnMapFlipped(bool flipped)
    {
        if (isDashing)
            EndDash();

        ExitClimbing();
        ClearForcedWalk();

        gravityDirection = flipped ? 1f : -1f;
        rb.gravityScale = -gravityDirection * baseGravityScale;

        // 玩家会随地图一起旋转 180°，子节点世界坐标会自动翻到重力侧；勿再翻转 local Y（会与旋转抵消）。
        if (groundCheck != null)
        {
            var local = groundCheck.localPosition;
            local.y = -Mathf.Abs(local.y);
            groundCheck.localPosition = local;
        }

        var pickup = GetComponent<PlayerPickup>();
        pickup?.OnMapFlipped(flipped);

        rb.velocity = new Vector2(rb.velocity.x, -rb.velocity.y);
        launchControlLockTimer = 0f;
        ClearDropThroughPlatform();
        ApplyFacingVisual();
    }

    public void ResetState()
    {
        if (isDashing)
            EndDash();

        rb.velocity = Vector2.zero;
        coyoteCounter = 0f;
        jumpBufferCounter = 0f;
        dashCooldownCounter = 0f;
        dashTimeCounter = 0f;
        lastMoveIntent = 0f;
        launchControlLockTimer = 0f;
        forcedWalkDirection = 0;
        forcedWalkTimer = 0f;
        forcedWalkSpeed = 0f;
        forcedWalkHasDurationLimit = false;
        ClearDropThroughPlatform();
        ExitClimbing();
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        playerDeath = GetComponent<PlayerDeath>();
        baseGravityScale = Mathf.Abs(rb.gravityScale);

        if (groundCheck == null)
        {
            var checkObj = new GameObject("GroundCheck");
            checkObj.transform.SetParent(transform);
            checkObj.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            groundCheck = checkObj.transform;
        }
    }

    void Update()
    {
        if (playerDeath != null && playerDeath.IsDying)
            return;

        UpdateTimers();
        TryInterruptForcedWalk();
        TryStartDash();
        TryDropThroughOneWayPlatform();
        BufferJump();
        UpdateFacing();
    }

    void LateUpdate()
    {
        if (forcedWalkStartedThisFrame)
            PlayerInput.ClearMovePressLatches();

        forcedWalkStartedThisFrame = false;
    }

    void FixedUpdate()
    {
        if (playerDeath != null && playerDeath.IsDying)
            return;

        CheckGrounded();
        UpdateDropThroughState();

        if (isDashing)
        {
            if (dashType == DashType.Downward)
            {
                ApplyDownDash();
                if (IsGrounded)
                    EndDash();
                return;
            }

            dashTimeCounter -= Time.fixedDeltaTime;
            ApplyDash();
            if (dashTimeCounter <= 0f)
                EndDash();
            return;
        }

        if (HandleClimbing())
            return;

        if (!HasLaunchControlLock())
            ApplyHorizontalMovement();

        TryJump();
    }

    bool HasLaunchControlLock()
    {
        if (launchControlLockTimer <= 0f)
            return false;

        launchControlLockTimer -= Time.fixedDeltaTime;
        return true;
    }

    void UpdateTimers()
    {
        if (dashCooldownCounter > 0f)
            dashCooldownCounter -= Time.deltaTime;

        if (forcedWalkHasDurationLimit && forcedWalkTimer > 0f)
        {
            forcedWalkTimer -= Time.deltaTime;
            if (forcedWalkTimer <= 0f)
                ClearForcedWalk();
        }
    }

    void CheckGrounded()
    {
        IsGrounded = HasSolidGroundOverlap();

        if (IsGrounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.fixedDeltaTime;
    }

    bool HasSolidGroundOverlap()
    {
        var hits = Physics2D.OverlapBoxAll(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        );

        foreach (var hit in hits)
        {
            if (hit == null || hit.isTrigger || hit.attachedRigidbody == rb)
                continue;

            return true;
        }

        return false;
    }

    void ApplyHorizontalMovement()
    {
        if (forcedWalkDirection != 0)
        {
            // 蘑菇强制移动不受该方向输入禁用或次数限制影响。
            rb.velocity = new Vector2(forcedWalkDirection * forcedWalkSpeed, rb.velocity.y);
            return;
        }

        float intent = PlayerInput.MovementIntent;

        if (intent < 0f && lastMoveIntent >= 0f)
        {
            if (!PlayerInput.CanUse(PlayerInputBlock.MoveLeft))
                intent = 0f;
            else
                PlayerInput.TryConsume(PlayerInputBlock.MoveLeft);
        }
        else if (intent > 0f && lastMoveIntent <= 0f)
        {
            if (!PlayerInput.CanUse(PlayerInputBlock.MoveRight))
                intent = 0f;
            else
                PlayerInput.TryConsume(PlayerInputBlock.MoveRight);
        }

        lastMoveIntent = intent;

        float targetSpeed = intent * moveSpeed;
        float speedDiff = targetSpeed - rb.velocity.x;
        float accelRate = Mathf.Abs(targetSpeed) > 0.01f ? acceleration : deceleration;
        float movement = speedDiff * accelRate;

        rb.AddForce(movement * Vector2.right, ForceMode2D.Force);
    }

    void TryInterruptForcedWalk()
    {
        if (forcedWalkDirection == 0 || forcedWalkStartedThisFrame)
            return;

        PlayerInputBlock interruptFlag;
        if (PlayerInput.ConsumeMoveLeftPressed())
            interruptFlag = PlayerInputBlock.MoveLeft;
        else if (PlayerInput.ConsumeMoveRightPressed())
            interruptFlag = PlayerInputBlock.MoveRight;
        else
            return;

        if (!PlayerInput.CanUse(interruptFlag))
            return;

        if (!PlayerInput.TryConsume(interruptFlag))
            return;

        ClearForcedWalk();
        lastMoveIntent = interruptFlag == PlayerInputBlock.MoveLeft ? -1f : 1f;
    }

    void BufferJump()
    {
        if (PlayerInput.JumpPressed)
            jumpBufferCounter = jumpBufferTime;

        if (jumpBufferCounter > 0f)
            jumpBufferCounter -= Time.deltaTime;
    }

    void TryJump()
    {
        if (jumpBufferCounter <= 0f)
            return;

        if (coyoteCounter <= 0f)
            return;

        if (!PlayerInput.CanUse(PlayerInputBlock.Jump))
            return;

        rb.velocity = new Vector2(rb.velocity.x, -gravityDirection * jumpForce);
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        PlayerInput.TryConsume(PlayerInputBlock.Jump);
    }

    void TryDropThroughOneWayPlatform()
    {
        if (isClimbing || isDashing || forcedWalkDirection != 0 || !IsGrounded || !PlayerInput.DownDashPressed)
            return;

        var platform = FindOneWayPlatformBelow();
        if (platform == null || bodyCollider == null)
            return;

        droppingThroughPlatform = platform;
        platform.BeginDropThrough(bodyCollider);
        rb.velocity = new Vector2(rb.velocity.x, gravityDirection * 2f);
    }

    void UpdateDropThroughState()
    {
        if (droppingThroughPlatform == null || bodyCollider == null)
            return;

        droppingThroughPlatform.UpdateDropThrough(bodyCollider, gravityDirection);
        if (!droppingThroughPlatform.IsIgnoring(bodyCollider))
            droppingThroughPlatform = null;
    }

    OneWayPlatform FindOneWayPlatformBelow()
    {
        if (groundCheck == null)
            return null;

        var hits = Physics2D.OverlapBoxAll(
            groundCheck.position,
            groundCheckSize,
            0f,
            groundLayer
        );

        OneWayPlatform closestPlatform = null;
        float closestDistance = float.MaxValue;

        foreach (var hit in hits)
        {
            if (hit == null || hit.isTrigger)
                continue;

            var platform = hit.GetComponent<OneWayPlatform>();
            if (platform == null)
                continue;

            float distance = Mathf.Abs(hit.bounds.center.y - groundCheck.position.y);
            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestPlatform = platform;
            }
        }

        return closestPlatform;
    }

    void ClearDropThroughPlatform()
    {
        if (droppingThroughPlatform == null || bodyCollider == null)
        {
            droppingThroughPlatform = null;
            return;
        }

        droppingThroughPlatform.EndDropThrough(bodyCollider);
        droppingThroughPlatform = null;
    }

    bool HandleClimbing()
    {
        UpdateClimbingState();

        if (isClimbing)
        {
            ApplyClimbingMovement();
            TryJumpFromLadder();
            return true;
        }

        // 在梯子触发区内但未进入攀爬（例如刚碰到梯子就按空格），仍应能跳离
        if (overlappingLadders.Count > 0)
            TryJumpFromLadder();

        return false;
    }

    void UpdateClimbingState()
    {
        if (overlappingLadders.Count == 0)
        {
            ExitClimbing();
            return;
        }

        if (isClimbing)
        {
            float climbDownIntent = PlayerInput.VerticalClimbIntent * -gravityDirection;
            if (IsGrounded && climbDownIntent < -0.01f)
                ExitClimbing();
            return;
        }

        float verticalIntent = PlayerInput.VerticalClimbIntent * -gravityDirection;
        if (Mathf.Abs(verticalIntent) > 0.01f)
            EnterClimbing();
    }

    void EnterClimbing()
    {
        if (isClimbing)
            return;

        if (isDashing)
            EndDash();

        ClearForcedWalk();
        ClearDropThroughPlatform();
        isClimbing = true;
        rb.gravityScale = 0f;
        coyoteCounter = 0f;
        rb.velocity = new Vector2(rb.velocity.x, 0f);
    }

    void ExitClimbing()
    {
        if (!isClimbing)
            return;

        isClimbing = false;
        rb.gravityScale = -gravityDirection * baseGravityScale;
    }

    void ApplyClimbingMovement()
    {
        GetCombinedLadderBounds(out float minY, out float maxY, out float centerX);

        float verticalIntent = PlayerInput.VerticalClimbIntent;
        float climbVelocityY = verticalIntent * climbSpeed * -gravityDirection;
        float horizontalIntent = PlayerInput.MovementIntent;
        float horizontalVelocity = horizontalIntent * moveSpeed * climbHorizontalSpeedFactor;

        float newX = Mathf.MoveTowards(
            rb.position.x,
            centerX,
            climbSnapXSpeed * Time.fixedDeltaTime
        );
        newX += horizontalVelocity * Time.fixedDeltaTime;

        float newY = Mathf.Clamp(
            rb.position.y + climbVelocityY * Time.fixedDeltaTime,
            minY,
            maxY
        );

        if (Mathf.Approximately(newY, maxY) && verticalIntent * -gravityDirection > 0.01f)
            climbVelocityY = 0f;
        if (Mathf.Approximately(newY, minY) && verticalIntent * -gravityDirection < -0.01f)
            climbVelocityY = 0f;

        rb.MovePosition(new Vector2(newX, newY));
        rb.velocity = new Vector2(horizontalVelocity, climbVelocityY);
    }

    void TryJumpFromLadder()
    {
        if (jumpBufferCounter <= 0f || !PlayerInput.CanUse(PlayerInputBlock.Jump))
            return;

        ExitClimbing();
        rb.velocity = new Vector2(rb.velocity.x, -gravityDirection * jumpForce);
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        PlayerInput.TryConsume(PlayerInputBlock.Jump);
    }

    void GetCombinedLadderBounds(out float minY, out float maxY, out float centerX)
    {
        var bounds = overlappingLadders[0].ClimbBounds;
        for (int i = 1; i < overlappingLadders.Count; i++)
            bounds.Encapsulate(overlappingLadders[i].ClimbBounds);

        minY = bounds.min.y + climbTopBottomPadding;
        maxY = bounds.max.y - climbTopBottomPadding;
        centerX = bounds.center.x;
    }

    void TryStartDash()
    {
        if (isClimbing || isDashing || dashCooldownCounter > 0f)
            return;

        if (!IsGrounded && PlayerInput.DownDashPressed)
        {
            if (!PlayerInput.CanUse(PlayerInputBlock.Dash))
                return;

            StartDownDash();
            return;
        }

        if (!PlayerInput.DashPressed)
            return;

        if (!allowAirDash && !IsGrounded)
            return;

        if (!PlayerInput.CanUse(PlayerInputBlock.Dash))
            return;

        StartDash();
    }

    void StartDownDash()
    {
        PlayerInput.TryConsume(PlayerInputBlock.Dash);

        isDashing = true;
        dashType = DashType.Downward;
        dashCooldownCounter = dashCooldown;

        if (disableColliderDuringDash && bodyCollider != null)
            bodyCollider.enabled = false;
    }

    void StartDash()
    {
        PlayerInput.TryConsume(PlayerInputBlock.Dash);

        isDashing = true;
        dashType = DashType.Horizontal;
        dashTimeCounter = dashDuration;
        dashCooldownCounter = dashCooldown;

        dashDirection = Mathf.RoundToInt(PlayerInput.Horizontal);
        if (dashDirection == 0)
            dashDirection = facingDirection;

        facingDirection = dashDirection >= 0 ? 1 : -1;
        ApplyFacingVisual();

        if (disableColliderDuringDash && bodyCollider != null)
            bodyCollider.enabled = false;
    }

    void ApplyDash()
    {
        float dashY = IsGrounded ? 0f : rb.velocity.y;
        rb.velocity = new Vector2(dashDirection * dashSpeed, dashY);
    }

    void ApplyDownDash()
    {
        rb.velocity = new Vector2(rb.velocity.x, gravityDirection * downDashSpeed);
    }

    void EndDash()
    {
        if (dashType == DashType.Downward && IsGrounded)
            rb.velocity = new Vector2(rb.velocity.x, 0f);

        isDashing = false;
        dashType = DashType.None;

        if (disableColliderDuringDash && bodyCollider != null)
            bodyCollider.enabled = true;
    }

    void UpdateFacing()
    {
        if (isDashing || forcedWalkDirection != 0 || !flipSpriteOnMove || Mathf.Abs(PlayerInput.Horizontal) < 0.01f)
            return;

        facingDirection = PlayerInput.Horizontal > 0f ? 1 : -1;
        ApplyFacingVisual();
    }

    void ApplyFacingVisual()
    {
        var scale = transform.localScale;
        // 地图反转后玩家 Transform 已旋转 180°，水平翻转需取反才能与移动方向一致。
        int visualFacing = gravityDirection > 0f ? -facingDirection : facingDirection;
        scale.x = Mathf.Abs(scale.x) * visualFacing;
        transform.localScale = scale;
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null)
            return;

        Gizmos.color = IsGrounded ? Color.green : Color.red;
        Gizmos.DrawWireCube(groundCheck.position, groundCheckSize);
    }
}
