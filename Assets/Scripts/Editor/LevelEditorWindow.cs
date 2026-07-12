using System.Linq;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

public class LevelEditorWindow : EditorWindow
{
    LevelDatabase database;
    SerializedObject databaseSerializedObject;
    ReorderableList levelList;
    Vector2 scrollPosition;
    int selectedIndex = -1;

    [MenuItem("Window/关卡编辑器")]
    public static void ShowWindow()
    {
        var window = GetWindow<LevelEditorWindow>("关卡编辑器");
        window.minSize = new Vector2(420f, 520f);
        window.Show();
    }

    void OnEnable()
    {
        database = LevelCreationUtility.GetOrCreateDatabase();
        BindDatabase();
    }

    void BindDatabase()
    {
        if (database != null)
            LevelCreationUtility.CleanupDatabase(database);

        databaseSerializedObject = database != null ? new SerializedObject(database) : null;
        BuildLevelList();
    }

    void BuildLevelList()
    {
        if (databaseSerializedObject == null)
            return;

        var levelsProperty = databaseSerializedObject.FindProperty("levels");
        levelList = new ReorderableList(databaseSerializedObject, levelsProperty, true, true, true, true)
        {
            drawHeaderCallback = rect => EditorGUI.LabelField(rect, "关卡列表（可拖拽排序）"),
            drawElementCallback = DrawLevelListElement,
            onSelectCallback = list => selectedIndex = list.index,
            onAddCallback = list =>
            {
                CreateLevelPrompt();
                list.index = database.levels.Count - 1;
                selectedIndex = list.index;
            },
            onRemoveCallback = list =>
            {
                if (list.index < 0 || list.index >= database.levels.Count)
                    return;

                var level = database.levels[list.index];
                if (level == null)
                {
                    ReorderableList.defaultBehaviours.DoRemoveButton(list);
                    return;
                }

                var choice = EditorUtility.DisplayDialogComplex(
                    "移除关卡",
                    $"移除 {level.displayName} ({level.levelId})？\n\n" +
                    "仅从列表移除：场景/配置文件会留在 Project 里，之后用相同 Id 创建会冲突。\n" +
                    "移除并删除文件：彻底删除该关卡。",
                    "仅从列表移除",
                    "取消",
                    "移除并删除文件");

                if (choice == 1)
                    return;

                if (choice == 2)
                    LevelCreationUtility.DeleteLevelAssets(level.levelId);

                ReorderableList.defaultBehaviours.DoRemoveButton(list);
                selectedIndex = database.levels.Count == 0 ? -1 : Mathf.Clamp(list.index, 0, database.levels.Count - 1);
            },
            onReorderCallback = list =>
            {
                for (var i = 0; i < database.levels.Count; i++)
                {
                    if (database.levels[i] != null)
                        database.levels[i].sortOrder = i;
                }

                EditorUtility.SetDirty(database);
            }
        };
    }

    void DrawLevelListElement(Rect rect, int index, bool isActive, bool isFocused)
    {
        if (index < 0 || index >= database.levels.Count)
            return;

        var level = database.levels[index];
        if (level == null)
        {
            EditorGUI.LabelField(rect, "空引用");
            return;
        }

        var label = $"{level.sortOrder:00}. {level.displayName} ({level.levelId})";
        EditorGUI.LabelField(rect, label);
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("DontPressButton 关卡编辑器", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "策划工作流：\n1. 创建关卡场景（自动创建 LevelRoot / Map / Items 等默认层级）\n2. 用 Tile Palette 在 Map/Grid 上画地图\n3. 在 LevelRoot 上点机关按钮添加到 Items 下\n4. 拖动出生点/终点/死亡线，配置输入限制\n5. 点“检查当前场景”确认无误",
            MessageType.Info);

        EditorGUILayout.Space(6f);

        using (new EditorGUILayout.HorizontalScope())
        {
            var newDatabase = (LevelDatabase)EditorGUILayout.ObjectField("关卡数据库", database, typeof(LevelDatabase), false);
            if (newDatabase != database)
            {
                database = newDatabase ?? LevelCreationUtility.GetOrCreateDatabase();
                BindDatabase();
            }

            if (GUILayout.Button("新建数据库", GUILayout.Width(90f)))
            {
                database = LevelCreationUtility.GetOrCreateDatabase();
                BindDatabase();
            }
        }

        if (database == null || levelList == null)
            return;

        databaseSerializedObject.Update();
        levelList.DoLayoutList();
        databaseSerializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space(8f);
        DrawSelectedLevelPanel();
    }

    void DrawSelectedLevelPanel()
    {
        if (selectedIndex < 0 || selectedIndex >= database.levels.Count)
        {
            EditorGUILayout.HelpBox("选择一条关卡，或点击 + 创建新关卡。", MessageType.None);
            return;
        }

        var level = database.levels[selectedIndex];
        if (level == null)
            return;

        EditorGUILayout.LabelField("关卡详情", EditorStyles.boldLabel);

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        var levelEditor = Editor.CreateEditor(level);
        levelEditor.OnInspectorGUI();

        EditorGUILayout.Space(8f);

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("打开场景"))
                LevelCreationUtility.OpenLevelScene(level);

            if (GUILayout.Button("检查关卡"))
                ShowValidationResult(LevelCreationUtility.ValidateDefinition(level));

            if (GUILayout.Button("修复关卡"))
                ShowRepairResult(
                    LevelCreationUtility.RepairDefinition(level),
                    LevelCreationUtility.ValidateDefinition(level));

            if (GUILayout.Button("加入 Build Settings"))
                LevelCreationUtility.AddSceneToBuildSettings(level.scenePath);
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("检查当前打开场景"))
                ShowValidationResult(LevelCreationUtility.ValidateOpenScene());

            if (GUILayout.Button("修复当前场景"))
                ShowRepairResult(
                    LevelCreationUtility.RepairOpenScene(),
                    LevelCreationUtility.ValidateOpenScene());

            if (GUILayout.Button("全部加入 Build Settings"))
                LevelCreationUtility.AddAllLevelsToBuildSettings(database);
        }

        if (GUILayout.Button("清理无效列表引用"))
        {
            LevelCreationUtility.CleanupDatabase(database);
            BindDatabase();
        }

        EditorGUILayout.EndScrollView();
    }

    void CreateLevelPrompt()
    {
        var idInput = EditorInputDialog.Show("关卡 Id", "请输入唯一 Level Id", "001", this);
        if (string.IsNullOrWhiteSpace(idInput))
            return;

        var nameInput = EditorInputDialog.Show("关卡名称", "请输入显示名称", "新关卡", this);
        if (string.IsNullOrWhiteSpace(nameInput))
            return;

        var created = LevelCreationUtility.CreateNewLevel(database, idInput.Trim(), nameInput.Trim());
        if (created == null)
            return;

        BindDatabase();
        selectedIndex = database.levels.IndexOf(created);
        if (levelList != null)
            levelList.index = selectedIndex;

        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
    }

    static void ShowValidationResult(System.Collections.Generic.List<string> errors)
    {
        if (errors.Count == 0)
            EditorUtility.DisplayDialog("检查通过", "关卡配置没有问题。", "好的");
        else
            EditorUtility.DisplayDialog("发现问题", string.Join("\n\n", errors), "知道了");
    }

    static void ShowRepairResult(
        System.Collections.Generic.List<string> repairMessages,
        System.Collections.Generic.List<string> remainingErrors)
    {
        var message = "修复结果：\n" + string.Join("\n", repairMessages);
        if (remainingErrors.Count == 0)
        {
            EditorUtility.DisplayDialog("修复完成", message + "\n\n复查通过，关卡配置没有问题。", "好的");
            return;
        }

        EditorUtility.DisplayDialog(
            "修复完成，仍有问题",
            message + "\n\n仍需处理：\n" + string.Join("\n\n", remainingErrors),
            "知道了");
    }
}

/// <summary>
/// 简易输入框，居中显示在父窗口或 Unity 主窗口上。
/// </summary>
public class EditorInputDialog : EditorWindow
{
    const float WindowWidth = 360f;
    const float WindowHeight = 132f;

    string message = string.Empty;
    string input = string.Empty;
    bool confirmed;
    bool focused;

    public static string Show(string title, string message, string defaultValue, EditorWindow parent = null)
    {
        var window = CreateInstance<EditorInputDialog>();
        window.message = message;
        window.input = defaultValue;
        window.titleContent = new GUIContent(title);
        window.minSize = new Vector2(WindowWidth, WindowHeight);
        window.maxSize = new Vector2(WindowWidth, WindowHeight);
        window.position = GetCenteredRect(parent, WindowWidth, WindowHeight);
        window.ShowModalUtility();
        return window.confirmed ? window.input : null;
    }

    static Rect GetCenteredRect(EditorWindow parent, float width, float height)
    {
        var anchor = parent != null
            ? parent.position
            : EditorGUIUtility.GetMainWindowPosition();

        return new Rect(
            anchor.x + (anchor.width - width) * 0.5f,
            anchor.y + (anchor.height - height) * 0.5f,
            width,
            height);
    }

    void OnGUI()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField(message, EditorStyles.wordWrappedLabel);
        GUI.SetNextControlName("InputField");
        input = EditorGUILayout.TextField(input);

        if (!focused)
        {
            EditorGUI.FocusTextInControl("InputField");
            focused = true;
        }

        EditorGUILayout.Space(10f);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("取消", GUILayout.Width(72f)))
                Close();

            if (GUILayout.Button("确定", GUILayout.Width(72f)) ||
                (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Return))
            {
                confirmed = true;
                Close();
            }
        }

        EditorGUILayout.Space(6f);
    }
}
