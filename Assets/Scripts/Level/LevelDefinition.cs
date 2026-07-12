using UnityEngine;

/// <summary>
/// 关卡元数据，策划在 Project 窗口或关卡编辑器里配置。
/// </summary>
[CreateAssetMenu(fileName = "LevelDefinition", menuName = "DontPressButton/Level Definition")]
public class LevelDefinition : ScriptableObject
{
    public const int InputUnlimited = -1;
    public const int InputDisabled = 0;

    [Header("基础信息")]
    public string levelId = "001";
    public string displayName = "新关卡";
    [TextArea(2, 5)] public string description;

    [Header("场景")]
    [Tooltip("关卡场景路径，例如 Assets/Levels/Level_001.unity")]
    public string scenePath;

    [Header("玩法目标")]
    public int sortOrder;
    [Tooltip("0 表示不限时")]
    public float timeLimitSeconds;
    [Tooltip("0 表示不要求")]
    public int targetCoinCount;

    [Header("玩家输入")]
    [Tooltip("开启后，下方各项输入配置才会在本关生效")]
    public bool configurePlayerInput;
    [Tooltip("-1 = 无限制，0 = 禁用，> 0 = 限次")]
    public int moveLeftInputLimit = InputUnlimited;
    [Tooltip("-1 = 无限制，0 = 禁用，> 0 = 限次")]
    public int moveRightInputLimit = InputUnlimited;
    [Tooltip("-1 = 无限制，0 = 禁用，> 0 = 限次")]
    public int jumpInputLimit = InputUnlimited;
    [Tooltip("-1 = 无限制，0 = 禁用，> 0 = 限次")]
    public int dashInputLimit = InputUnlimited;

    public string SceneFileName =>
        string.IsNullOrEmpty(scenePath)
            ? string.Empty
            : System.IO.Path.GetFileNameWithoutExtension(scenePath);

    public int GetInputLimit(PlayerInputBlock flag)
    {
        return flag switch
        {
            PlayerInputBlock.MoveLeft => moveLeftInputLimit,
            PlayerInputBlock.MoveRight => moveRightInputLimit,
            PlayerInputBlock.Jump => jumpInputLimit,
            PlayerInputBlock.Dash => dashInputLimit,
            _ => InputUnlimited
        };
    }

    public PlayerInputBlock GetEffectiveBlockMask()
    {
        if (!configurePlayerInput)
            return PlayerInputBlock.None;

        var mask = PlayerInputBlock.None;
        if (moveLeftInputLimit == InputDisabled)
            mask |= PlayerInputBlock.MoveLeft;
        if (moveRightInputLimit == InputDisabled)
            mask |= PlayerInputBlock.MoveRight;
        if (jumpInputLimit == InputDisabled)
            mask |= PlayerInputBlock.Jump;
        if (dashInputLimit == InputDisabled)
            mask |= PlayerInputBlock.Dash;
        return mask;
    }

    public bool HasConfiguredInputRules()
    {
        if (!configurePlayerInput)
            return false;

        return moveLeftInputLimit != InputUnlimited
            || moveRightInputLimit != InputUnlimited
            || jumpInputLimit != InputUnlimited
            || dashInputLimit != InputUnlimited;
    }

    public void ApplyInputRestrictions()
    {
        PlayerInput.ApplyLevelConfig(this);
    }

    public string DescribeInputConfig()
    {
        if (!configurePlayerInput || !HasConfiguredInputRules())
            return "无";

        var parts = new System.Collections.Generic.List<string>();
        AppendInputConfig(parts, "向左走", moveLeftInputLimit);
        AppendInputConfig(parts, "向右走", moveRightInputLimit);
        AppendInputConfig(parts, "跳跃", jumpInputLimit);
        AppendInputConfig(parts, "冲刺", dashInputLimit);
        return parts.Count > 0 ? string.Join("、", parts) : "无";
    }

    static void AppendInputConfig(System.Collections.Generic.List<string> parts, string label, int limit)
    {
        if (limit == InputDisabled)
            parts.Add($"{label}：禁用");
        else if (limit > 0)
            parts.Add($"{label}：{limit} 次");
    }
}
