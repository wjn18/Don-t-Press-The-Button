using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 关卡场景根节点，绑定关卡数据并缓存出生点/终点。
/// </summary>
public class LevelRoot : MonoBehaviour
{
    [Header("关卡数据")]
    public LevelDefinition definition;
    public GameObject playerPrefab;

    public LevelSpawnPoint SpawnPoint { get; private set; }
    public LevelGoal Goal { get; private set; }
    public LevelKillLine KillLine { get; private set; }

    void OnValidate()
    {
        RefreshMarkers();
    }

    void Awake()
    {
        RefreshMarkers();
    }

    public void RefreshMarkers()
    {
        SpawnPoint = GetComponentInChildren<LevelSpawnPoint>(true);
        Goal = GetComponentInChildren<LevelGoal>(true);
        KillLine = GetComponentInChildren<LevelKillLine>(true);
    }

    public List<string> Validate()
    {
        RefreshMarkers();
        var errors = new List<string>();

        if (definition == null)
            errors.Add("未绑定 LevelDefinition。");

        if (SpawnPoint == null)
            errors.Add("场景中缺少 LevelSpawnPoint（出生点）。");
        else if (GetComponentsInChildren<LevelSpawnPoint>(true).Length > 1)
            errors.Add("场景中存在多个 LevelSpawnPoint，请只保留一个。");

        if (Goal == null)
            errors.Add("场景中缺少 LevelGoal（终点）。");
        else if (GetComponentsInChildren<LevelGoal>(true).Length > 1)
            errors.Add("场景中存在多个 LevelGoal，请只保留一个。");

        if (definition != null && !string.IsNullOrEmpty(definition.scenePath))
        {
            var scene = gameObject.scene;
            if (scene.IsValid() && scene.path != definition.scenePath)
                errors.Add($"LevelDefinition 绑定的场景路径与当前场景不一致。\n当前：{scene.path}\n配置：{definition.scenePath}");
        }

        if (playerPrefab == null)
            errors.Add("未指定 Player Prefab（默认：Assets/Prefab/Player.prefab）。");

        if (FindComponentInScene<LevelUICanvas>(gameObject.scene) == null)
            errors.Add("场景中缺少 LevelUICanvas（请放置 Assets/Prefab/LevelUICanvas.prefab）。");
        else if (FindComponentsInScene<LevelUICanvas>(gameObject.scene).Count > 1)
            errors.Add("场景中存在多个 LevelUICanvas，请只保留一个。");

        if (FindComponentInScene<ScreenFade>(gameObject.scene) == null)
            errors.Add("LevelUICanvas 上缺少 ScreenFade 组件。");

        return errors;
    }

    public bool IsValid => Validate().Count == 0;

    static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        var components = FindComponentsInScene<T>(scene);
        return components.Count > 0 ? components[0] : null;
    }

    static List<T> FindComponentsInScene<T>(Scene scene) where T : Component
    {
        var components = new List<T>();
        if (!scene.IsValid())
            return components;

        foreach (var rootObject in scene.GetRootGameObjects())
            components.AddRange(rootObject.GetComponentsInChildren<T>(true));

        return components;
    }
}
