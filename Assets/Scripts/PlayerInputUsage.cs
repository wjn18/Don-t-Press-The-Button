using UnityEngine;

/// <summary>
/// 本关玩家输入剩余次数。由 LevelDefinition 初始化，通过 PlayerInput 对外访问。
/// </summary>
public class PlayerInputUsage
{
    bool enabled;
    int maxMoveLeft;
    int maxMoveRight;
    int maxJump;
    int maxDash;
    int remainingMoveLeft;
    int remainingMoveRight;
    int remainingJump;
    int remainingDash;

    public bool IsEnabled => enabled;

    public void Configure(LevelDefinition definition)
    {
        if (definition == null || !definition.configurePlayerInput)
        {
            enabled = false;
            return;
        }

        maxMoveLeft = GetPositiveLimit(definition.moveLeftInputLimit);
        maxMoveRight = GetPositiveLimit(definition.moveRightInputLimit);
        maxJump = GetPositiveLimit(definition.jumpInputLimit);
        maxDash = GetPositiveLimit(definition.dashInputLimit);

        enabled = maxMoveLeft > 0 || maxMoveRight > 0 || maxJump > 0 || maxDash > 0;
        remainingMoveLeft = maxMoveLeft;
        remainingMoveRight = maxMoveRight;
        remainingJump = maxJump;
        remainingDash = maxDash;
    }

    static int GetPositiveLimit(int limit) => limit > 0 ? limit : 0;

    public bool HasLimit(PlayerInputBlock flag)
    {
        if (!enabled)
            return false;

        return GetMax(flag) > 0;
    }

    public bool CanUse(PlayerInputBlock flag)
    {
        if (!enabled || !HasLimit(flag))
            return true;

        return GetRemaining(flag) > 0;
    }

    public bool TryConsume(PlayerInputBlock flag)
    {
        if (!CanUse(flag))
            return false;

        if (!HasLimit(flag))
            return true;

        SetRemaining(flag, GetRemaining(flag) - 1);
        return true;
    }

    public int GetRemaining(PlayerInputBlock flag)
    {
        return flag switch
        {
            PlayerInputBlock.MoveLeft => remainingMoveLeft,
            PlayerInputBlock.MoveRight => remainingMoveRight,
            PlayerInputBlock.Jump => remainingJump,
            PlayerInputBlock.Dash => remainingDash,
            _ => 0
        };
    }

    public int GetMax(PlayerInputBlock flag)
    {
        return flag switch
        {
            PlayerInputBlock.MoveLeft => maxMoveLeft,
            PlayerInputBlock.MoveRight => maxMoveRight,
            PlayerInputBlock.Jump => maxJump,
            PlayerInputBlock.Dash => maxDash,
            _ => 0
        };
    }

    void SetRemaining(PlayerInputBlock flag, int value)
    {
        switch (flag)
        {
            case PlayerInputBlock.MoveLeft:
                remainingMoveLeft = value;
                break;
            case PlayerInputBlock.MoveRight:
                remainingMoveRight = value;
                break;
            case PlayerInputBlock.Jump:
                remainingJump = value;
                break;
            case PlayerInputBlock.Dash:
                remainingDash = value;
                break;
        }
    }
}
