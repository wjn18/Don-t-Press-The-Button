using UnityEditor;
using UnityEngine;

/// <summary>
/// 关卡输入限制的配置 UI（数据存在 LevelDefinition，每关独立）。
/// </summary>
public static class LevelInputRestrictionUI
{
    static readonly string[] InputModeLabels = { "无限制", "禁用", "限次" };

    public static void DrawSettingsGUI(LevelDefinition definition)
    {
        if (definition == null)
        {
            EditorGUILayout.HelpBox("请先绑定 LevelDefinition，才能配置本关输入限制。", MessageType.Warning);
            return;
        }

        var serializedObject = new SerializedObject(definition);
        DrawRestrictionSection(serializedObject, definition);
    }

    public static void DrawRestrictionSection(SerializedObject serializedObject, LevelDefinition definition = null)
    {
        serializedObject.Update();

        EditorGUILayout.LabelField("玩家输入配置（本关独立）", EditorStyles.boldLabel);

        var configureProp = serializedObject.FindProperty("configurePlayerInput");
        EditorGUILayout.PropertyField(configureProp, new GUIContent("启用本关输入配置"));
        EditorGUILayout.HelpBox("每项可选：无限制、禁用，或限制使用次数。", MessageType.None);

        using (new EditorGUI.DisabledScope(!configureProp.boolValue))
        {
            EditorGUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("输入", EditorStyles.miniLabel, GUILayout.Width(56f));
                EditorGUILayout.LabelField("模式", EditorStyles.miniLabel, GUILayout.Width(72f));
                EditorGUILayout.LabelField("次数", EditorStyles.miniLabel, GUILayout.Width(48f));
            }

            DrawInputLimitRow(serializedObject.FindProperty("moveLeftInputLimit"), "向左走");
            DrawInputLimitRow(serializedObject.FindProperty("moveRightInputLimit"), "向右走");
            DrawInputLimitRow(serializedObject.FindProperty("jumpInputLimit"), "跳跃");
            DrawInputLimitRow(serializedObject.FindProperty("dashInputLimit"), "冲刺");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("全部无限制"))
                    SetAllLimits(serializedObject, LevelDefinition.InputUnlimited);

                if (GUILayout.Button("全部禁用"))
                    SetAllLimits(serializedObject, LevelDefinition.InputDisabled);
            }
        }

        var changed = serializedObject.ApplyModifiedProperties();
        definition ??= serializedObject.targetObject as LevelDefinition;

        if (changed && Application.isPlaying && definition != null)
        {
            if (IsMatchingActiveLevel(definition))
                ApplyDefinitionToPlayerInput(definition);
            else
                ApplyActiveLevel();
        }

        if (definition == null)
            return;

        DrawInputConfigHelp(definition, configureProp.boolValue);
    }

    static void DrawInputLimitRow(SerializedProperty limitProp, string label)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(label, GUILayout.Width(56f));

            var current = limitProp.intValue;
            var mode = ToMode(current);
            var newMode = EditorGUILayout.Popup(mode, InputModeLabels, GUILayout.Width(72f));

            if (newMode != mode)
            {
                limitProp.intValue = newMode switch
                {
                    1 => LevelDefinition.InputDisabled,
                    2 => current > 0 ? current : 1,
                    _ => LevelDefinition.InputUnlimited
                };
                current = limitProp.intValue;
            }

            using (new EditorGUI.DisabledScope(newMode != 2))
            {
                var count = current > 0 ? current : 1;
                var newCount = EditorGUILayout.IntField(count, GUILayout.Width(48f));
                if (newMode == 2 && newCount != count)
                    limitProp.intValue = Mathf.Max(1, newCount);
            }
        }
    }

    static int ToMode(int limit)
    {
        if (limit == LevelDefinition.InputDisabled)
            return 1;
        if (limit > 0)
            return 2;
        return 0;
    }

    static void SetAllLimits(SerializedObject serializedObject, int value)
    {
        serializedObject.FindProperty("moveLeftInputLimit").intValue = value;
        serializedObject.FindProperty("moveRightInputLimit").intValue = value;
        serializedObject.FindProperty("jumpInputLimit").intValue = value;
        serializedObject.FindProperty("dashInputLimit").intValue = value;
    }

    static void DrawInputConfigHelp(LevelDefinition definition, bool configureEnabled)
    {
        if (!configureEnabled)
            return;

        if (!definition.HasConfiguredInputRules())
        {
            EditorGUILayout.HelpBox("已启用配置，但所有输入均为无限制，玩家输入不受影响。", MessageType.Warning);
            return;
        }

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox($"进入 Play Mode 后生效：{definition.DescribeInputConfig()}", MessageType.None);
            return;
        }

        if (!IsMatchingActiveLevel(definition))
        {
            EditorGUILayout.HelpBox("当前运行的不是本关，修改只会保存到配置，不会影响正在进行的游戏。", MessageType.None);
            return;
        }

        var remaining = BuildRemainingSummary(definition);
        var hasUsageLimits = remaining != "无";
        var message = hasUsageLimits
            ? $"当前配置：{definition.DescribeInputConfig()}\n剩余：{remaining}"
            : $"当前配置：{definition.DescribeInputConfig()}";

        EditorGUILayout.HelpBox(message, MessageType.Info);
    }

    static string BuildRemainingSummary(LevelDefinition definition)
    {
        var parts = new System.Collections.Generic.List<string>();
        AppendRemaining(parts, "向左走", definition.moveLeftInputLimit, PlayerInputBlock.MoveLeft);
        AppendRemaining(parts, "向右走", definition.moveRightInputLimit, PlayerInputBlock.MoveRight);
        AppendRemaining(parts, "跳跃", definition.jumpInputLimit, PlayerInputBlock.Jump);
        AppendRemaining(parts, "冲刺", definition.dashInputLimit, PlayerInputBlock.Dash);
        return parts.Count > 0 ? string.Join("、", parts) : "无";
    }

    static void AppendRemaining(System.Collections.Generic.List<string> parts, string label, int limit, PlayerInputBlock flag)
    {
        if (limit <= 0)
            return;

        parts.Add($"{label} {PlayerInput.GetRemainingUses(flag)}/{limit}");
    }

    public static void ApplyActiveLevel()
    {
        if (!Application.isPlaying)
            return;

        var root = Object.FindObjectOfType<LevelRoot>();
        if (root?.definition == null)
        {
            PlayerInput.ResetLevelConfig();
            return;
        }

        ApplyDefinitionToPlayerInput(LevelCreationUtility.ResolveDefinition(root.definition));
    }

    static void ApplyDefinitionToPlayerInput(LevelDefinition definition)
    {
        if (definition == null)
            return;

        definition.ApplyInputRestrictions();
    }

    static bool IsMatchingActiveLevel(LevelDefinition definition)
    {
        if (definition == null)
            return false;

        var root = Object.FindObjectOfType<LevelRoot>();
        if (root?.definition == null)
            return false;

        var activeDefinition = LevelCreationUtility.ResolveDefinition(root.definition);
        var editedDefinition = LevelCreationUtility.ResolveDefinition(definition);

        if (activeDefinition == editedDefinition)
            return true;

        return activeDefinition.levelId == editedDefinition.levelId
            && activeDefinition.scenePath == editedDefinition.scenePath
            && !string.IsNullOrEmpty(editedDefinition.scenePath);
    }
}

#if UNITY_EDITOR
[InitializeOnLoad]
static class LevelInputRestrictionPlayModeHook
{
    static LevelInputRestrictionPlayModeHook()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode)
            EditorApplication.delayCall += LevelInputRestrictionUI.ApplyActiveLevel;
        else if (state == PlayModeStateChange.ExitingPlayMode)
            PlayerInput.ResetLevelConfig();
    }
}
#endif
