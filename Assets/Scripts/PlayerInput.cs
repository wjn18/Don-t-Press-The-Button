using System;
using UnityEngine;

[Flags]
public enum PlayerInputBlock
{
    None = 0,
    MoveLeft = 1 << 0,
    MoveRight = 1 << 1,
    Jump = 1 << 2,
    Dash = 1 << 3,
    Interact = 1 << 4,
    All = MoveLeft | MoveRight | Jump | Dash | Interact
}

/// <summary>
/// 全局玩家输入。所有脚本从这里读取输入，不要直接调用 Unity Input API。
/// </summary>
[DefaultExecutionOrder(-1000)]
public class PlayerInput : MonoBehaviour
{
    static PlayerInput instance;

    public static PlayerInput Instance
    {
        get
        {
            if (instance == null)
                CreateInstance();
            return instance;
        }
    }

    public static float Horizontal => Instance.GetFilteredHorizontal();
    public static float MovementIntent => Instance.GetMovementIntent();
    public static bool JumpHeld => !IsInputBlocked(PlayerInputBlock.Jump) && Instance.jumpHeld;
    public static bool JumpPressed => !IsInputBlocked(PlayerInputBlock.Jump) && Instance.jumpPressed;
    public static bool JumpButtonPressed => !IsInputBlocked(PlayerInputBlock.Jump) && Instance.jumpButtonPressed;
    public static bool DashPressed => !IsInputBlocked(PlayerInputBlock.Dash) && Instance.dashPressed;
    public static bool DownDashPressed => !IsInputBlocked(PlayerInputBlock.Dash) && Instance.downDashPressed;
    public static bool InteractPressed => !IsInputBlocked(PlayerInputBlock.Interact) && Instance.interactPressed;
    public static float VerticalClimbIntent => Instance.GetVerticalClimbIntent();
    public static bool IsEnabled => Instance.blockedMask == PlayerInputBlock.None;
    public static PlayerInputBlock BlockedMask => Instance.blockedMask;
    public static PlayerInputUsage Usage => Instance.usage;

    float horizontal;
    float previousHorizontal;
    bool moveLeftPressedLatch;
    bool moveRightPressedLatch;
    bool jumpHeld;
    bool jumpPressed;
    bool jumpButtonPressed;
    bool dashPressed;
    bool downDashPressed;
    bool interactPressed;
    PlayerInputBlock blockedMask;
    readonly PlayerInputUsage usage = new PlayerInputUsage();

    public static void ApplyLevelConfig(LevelDefinition definition)
    {
        if (definition == null)
        {
            ResetLevelConfig();
            return;
        }

        SetBlocked(definition.GetEffectiveBlockMask());
        Instance.usage.Configure(definition);
    }

    public static void ResetLevelConfig()
    {
        SetBlocked(PlayerInputBlock.None);
        Instance.usage.Configure(null);
    }

    public static void SetBlocked(PlayerInputBlock mask)
    {
        Instance.blockedMask = mask;
        Instance.ClearBlocked(mask);
    }

    public static void SetEnabled(bool enabled)
    {
        SetBlocked(enabled ? PlayerInputBlock.None : PlayerInputBlock.All);
    }

    public static bool CanUse(PlayerInputBlock flag) => !IsInputBlocked(flag);

    public static bool TryConsume(PlayerInputBlock flag) => Instance.usage.TryConsume(flag);

    public static bool ConsumeMoveLeftPressed()
    {
        if (!Instance.moveLeftPressedLatch)
            return false;

        Instance.moveLeftPressedLatch = false;
        return true;
    }

    public static bool ConsumeMoveRightPressed()
    {
        if (!Instance.moveRightPressedLatch)
            return false;

        Instance.moveRightPressedLatch = false;
        return true;
    }

    public static void ClearMovePressLatches()
    {
        Instance.moveLeftPressedLatch = false;
        Instance.moveRightPressedLatch = false;
    }

    public static int GetRemainingUses(PlayerInputBlock flag) => Instance.usage.GetRemaining(flag);

    public static int GetMaxUses(PlayerInputBlock flag) => Instance.usage.GetMax(flag);

    static bool IsBlocked(PlayerInputBlock flag) => (Instance.blockedMask & flag) != 0;

    static bool IsInputBlocked(PlayerInputBlock flag) =>
        IsBlocked(flag) || !Instance.usage.CanUse(flag);

    float GetMovementIntent()
    {
        var value = horizontal;
        if (value < 0f && IsBlocked(PlayerInputBlock.MoveLeft))
            value = 0f;
        if (value > 0f && IsBlocked(PlayerInputBlock.MoveRight))
            value = 0f;
        return value;
    }

    float GetFilteredHorizontal()
    {
        var value = GetMovementIntent();
        if (value < 0f && !usage.CanUse(PlayerInputBlock.MoveLeft))
            value = 0f;
        if (value > 0f && !usage.CanUse(PlayerInputBlock.MoveRight))
            value = 0f;
        return value;
    }

    float GetVerticalClimbIntent()
    {
        bool up = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool down = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

        if (up)
            return 1f;
        if (down)
            return -1f;
        return 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        _ = Instance;
    }

    static void CreateInstance()
    {
        var inputObject = new GameObject(nameof(PlayerInput));
        instance = inputObject.AddComponent<PlayerInput>();
        DontDestroyOnLoad(inputObject);
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        previousHorizontal = horizontal;
        horizontal = Input.GetAxisRaw("Horizontal");

        if (horizontal < 0f && previousHorizontal >= 0f)
            moveLeftPressedLatch = true;
        if (horizontal > 0f && previousHorizontal <= 0f)
            moveRightPressedLatch = true;

        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            moveLeftPressedLatch = true;
        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            moveRightPressedLatch = true;

        jumpHeld = Input.GetButton("Jump")
            || Input.GetKey(KeyCode.W)
            || Input.GetKey(KeyCode.UpArrow);

        jumpButtonPressed = Input.GetButtonDown("Jump");

        jumpPressed = jumpButtonPressed
            || Input.GetKeyDown(KeyCode.W)
            || Input.GetKeyDown(KeyCode.UpArrow);

        dashPressed = Input.GetKeyDown(KeyCode.LeftShift)
            || Input.GetKeyDown(KeyCode.K);

        downDashPressed = Input.GetKeyDown(KeyCode.S)
            || Input.GetKeyDown(KeyCode.DownArrow);

        interactPressed = Input.GetKeyDown(KeyCode.E);
    }

    void ClearBlocked(PlayerInputBlock mask)
    {
        if ((mask & PlayerInputBlock.MoveLeft) != 0 && horizontal < 0f)
            horizontal = 0f;

        if ((mask & PlayerInputBlock.MoveRight) != 0 && horizontal > 0f)
            horizontal = 0f;

        if ((mask & PlayerInputBlock.Jump) != 0)
        {
            jumpHeld = false;
            jumpPressed = false;
            jumpButtonPressed = false;
        }

        if ((mask & PlayerInputBlock.Dash) != 0)
        {
            dashPressed = false;
            downDashPressed = false;
        }

        if ((mask & PlayerInputBlock.Interact) != 0)
            interactPressed = false;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
