using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(LevelRoot))]
public class LevelRootEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var root = (LevelRoot)target;
        LevelCreationUtility.BindSceneDefinitionToAsset(root);
        LevelCreationUtility.EnsureGoalMarker(root);
        root.RefreshMarkers();

        DrawDefaultInspector();

        EditorGUILayout.Space(8f);
        LevelItemConfigUI.DrawAddButtons();

        if (root.definition != null)
        {
            EditorGUILayout.Space(8f);
            LevelInputRestrictionUI.DrawSettingsGUI(root.definition);
        }

        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("关卡检查", EditorStyles.boldLabel);

        DrawMarkerField("出生点", root.SpawnPoint);
        DrawMarkerField("终点", root.Goal);

        var errors = root.Validate();
        if (errors.Count == 0)
        {
            EditorGUILayout.HelpBox("关卡配置有效，可以交给程序打包或运行测试。", MessageType.Info);
        }
        else
        {
            foreach (var error in errors)
                EditorGUILayout.HelpBox(error, MessageType.Warning);
        }

        EditorGUILayout.Space(4f);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("选中出生点"))
                SelectMarker(root.SpawnPoint);

            if (GUILayout.Button("选中终点"))
                SelectMarker(root.Goal);

            if (GUILayout.Button("添加出生点") && root.SpawnPoint == null)
                CreateMarker<LevelSpawnPoint>(root.transform, "SpawnPoint", new Vector3(-2f, 0f, 0f));

            if (GUILayout.Button("添加终点") && root.Goal == null)
                LevelCreationUtility.EnsureGoalMarker(root);
        }

        EditorGUILayout.Space(4f);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("应用默认 Player Prefab"))
                LevelCreationUtility.ApplyDefaultPrefabs(root);

            if (GUILayout.Button("设置默认 Map Prefab"))
                LevelCreationUtility.EnsureDefaultMapInOpenScene();

            if (GUILayout.Button("设置默认 Goal Prefab") && root.Goal == null)
                LevelCreationUtility.EnsureGoalMarker(root);

            if (GUILayout.Button("设置 Level UI Canvas")
                && Object.FindObjectOfType<LevelUICanvas>() == null)
                LevelCreationUtility.EnsureLevelUICanvasInScene();
        }

        if (GUILayout.Button("修复关卡缺失项"))
            ShowRepairResult(LevelCreationUtility.RepairOpenScene(), LevelCreationUtility.ValidateOpenScene());

        if (root.definition != null && GUILayout.Button("打开关卡编辑器窗口"))
            LevelEditorWindow.ShowWindow();
    }

    static void ShowRepairResult(List<string> repairMessages, List<string> remainingErrors)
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

    static void DrawMarkerField(string label, Component marker)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField(label, marker != null ? marker.name : "未配置", EditorStyles.helpBox);
            GUI.enabled = marker != null;
            if (GUILayout.Button("定位", GUILayout.Width(60f)))
                SelectMarker(marker);
            GUI.enabled = true;
        }
    }

    static void SelectMarker(Component marker)
    {
        if (marker == null)
            return;

        Selection.activeGameObject = marker.gameObject;
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    static void CreateMarker<T>(Transform parent, string objectName, Vector3 localPosition) where T : Component
    {
        var markerObject = new GameObject(objectName);
        Undo.RegisterCreatedObjectUndo(markerObject, $"Create {objectName}");
        markerObject.transform.SetParent(parent, false);
        markerObject.transform.localPosition = localPosition;
        markerObject.AddComponent<T>();
        Selection.activeGameObject = markerObject;
    }
}
