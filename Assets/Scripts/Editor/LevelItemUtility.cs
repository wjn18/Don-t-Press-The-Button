using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 从 Assets/Prefab/Item 读取机关 Prefab，并生成到场景 Map/Items 下。
/// </summary>
public static class LevelItemUtility
{
    public const string ItemPrefabsFolder = "Assets/Prefab/Item";

    static readonly Dictionary<string, string> DisplayNameMap = new Dictionary<string, string>
    {
        { "Bridge", "桥" },
        { "Coin", "金币" },
        { "CrumblingPlatform", "易碎平台" },
        { "Fan", "风扇" },
        { "LadderBottom", "梯子（底）" },
        { "LadderMiddle", "梯子（中）" },
        { "LadderTop", "梯子（顶）" },
        { "MapFlipPad", "地图翻转垫" },
        { "OneWayPlatform", "单向平台" },
        { "PressurePlate", "压力按钮" },
        { "ReverseWalkMushroom", "反向行走蘑菇" },
        { "Rock", "石头" },
        { "Saw", "电锯" },
        { "Spring", "弹簧垫" },
    };

    public static string GetDisplayName(GameObject prefab)
    {
        if (prefab == null)
            return string.Empty;

        return DisplayNameMap.TryGetValue(prefab.name, out var displayName)
            ? displayName
            : prefab.name;
    }

    public static IReadOnlyList<GameObject> GetCatalogPrefabs()
    {
        var results = new List<GameObject>();
        if (!AssetDatabase.IsValidFolder(ItemPrefabsFolder))
            return results;

        foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { ItemPrefabsFolder }))
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
            if (prefab != null)
                results.Add(prefab);
        }

        results.Sort((a, b) => string.Compare(a.name, b.name, System.StringComparison.Ordinal));
        return results;
    }

    public static bool SpawnItem(GameObject prefab)
    {
        if (prefab == null)
            return false;

        var itemsParent = FindOrEnsureItemsParent();
        if (itemsParent == null)
        {
            EditorUtility.DisplayDialog("添加失败", "当前场景缺少 LevelRoot/Map。", "确定");
            return false;
        }

        var instance = PrefabUtility.InstantiatePrefab(prefab, itemsParent) as GameObject;
        if (instance == null)
            return false;

        instance.transform.position = GetSpawnPosition();
        Undo.RegisterCreatedObjectUndo(instance, $"Add {prefab.name}");
        Selection.activeGameObject = instance;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        return true;
    }

    public static Transform FindOrEnsureItemsParent()
    {
        var levelRoot = Object.FindObjectOfType<LevelRoot>();
        if (levelRoot == null)
            return null;

        var map = levelRoot.transform.Find("Map");
        if (map == null)
            return null;

        var items = map.Find("Items");
        if (items != null)
            return items;

        var itemsObject = new GameObject("Items");
        Undo.RegisterCreatedObjectUndo(itemsObject, "Create Items Folder");
        itemsObject.transform.SetParent(map, false);
        itemsObject.transform.localPosition = Vector3.zero;
        return itemsObject.transform;
    }

    static Vector3 GetSpawnPosition()
    {
        var root = Object.FindObjectOfType<LevelRoot>();
        if (root?.SpawnPoint != null)
            return root.SpawnPoint.Position;

        if (SceneView.lastActiveSceneView != null)
            return SceneView.lastActiveSceneView.pivot;

        return Vector3.zero;
    }
}
