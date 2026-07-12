using TMPro;
using UnityEngine;

/// <summary>
/// Displays the remaining per-level input uses configured on PlayerInput.
/// </summary>
public class InputRemainingUI : MonoBehaviour
{
    const string UnlimitedText = "不限";

    [SerializeField] TMP_Text leftText;
    [SerializeField] TMP_Text rightText;
    [SerializeField] TMP_Text jumpText;
    [SerializeField] TMP_Text dashText;

    string lastLeft;
    string lastRight;
    string lastJump;
    string lastDash;

    void Awake()
    {
        ResolveReferences();
        Refresh(true);
    }

    void OnValidate()
    {
        ResolveReferences();
    }

    void OnEnable()
    {
        Refresh(true);
    }

    void Update()
    {
        Refresh(false);
    }

    void ResolveReferences()
    {
        leftText ??= FindText("Inputs/Left");
        rightText ??= FindText("Inputs/Right");
        jumpText ??= FindText("Inputs/Jump");
        dashText ??= FindText("Inputs/Rush");
    }

    TMP_Text FindText(string path)
    {
        var child = transform.Find(path);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }

    void Refresh(bool force)
    {
        SetText(leftText, ref lastLeft, "左", PlayerInputBlock.MoveLeft, force);
        SetText(rightText, ref lastRight, "右", PlayerInputBlock.MoveRight, force);
        SetText(jumpText, ref lastJump, "跳", PlayerInputBlock.Jump, force);
        SetText(dashText, ref lastDash, "冲刺", PlayerInputBlock.Dash, force);
    }

    void SetText(TMP_Text target, ref string cache, string label, PlayerInputBlock flag, bool force)
    {
        if (target == null)
            return;

        var text = $"{label}：{GetRemainingText(flag)}";
        if (!force && text == cache)
            return;

        cache = text;
        target.text = text;
    }

    string GetRemainingText(PlayerInputBlock flag)
    {
        if ((PlayerInput.BlockedMask & flag) != 0)
            return "0";

        var usage = PlayerInput.Usage;
        if (usage == null || !usage.HasLimit(flag))
            return UnlimitedText;

        return Mathf.Max(0, usage.GetRemaining(flag)).ToString();
    }
}
