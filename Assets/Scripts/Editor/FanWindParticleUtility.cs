#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class FanWindParticleUtility
{
    [MenuItem("Tools/机关/为 Fan 添加风粒子")]
    public static void AddWindParticlesToSelection()
    {
        var fan = Selection.activeGameObject != null
            ? Selection.activeGameObject.GetComponentInParent<Fan>()
            : null;

        if (fan == null)
        {
            EditorUtility.DisplayDialog("添加风粒子", "请先选中带有 Fan 组件的对象或 Fan 预制体。", "确定");
            return;
        }

        if (PrefabUtility.IsPartOfPrefabAsset(fan.gameObject))
        {
            AddWindParticlesToPrefabAsset(AssetDatabase.GetAssetPath(fan.gameObject));
            return;
        }

        AddWindParticlesToInstance(fan);

        if (fan.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(fan.gameObject.scene);
    }

    public static void AddWindParticlesToPrefabAsset(string prefabPath)
    {
        if (string.IsNullOrEmpty(prefabPath))
            return;

        var prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var fan = prefabRoot.GetComponent<Fan>();
            if (fan == null || fan.GetComponentInChildren<FanWindParticles>() != null)
                return;

            var windParticles = FanWindParticles.Create(fan.transform, fan.gameObject.layer, registerUndo: false);
            FanWindParticles.AssignToFan(fan, windParticles);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
            AssetDatabase.SaveAssets();
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    public static FanWindParticles AddWindParticlesToInstance(Fan fan)
    {
        if (fan == null)
            return null;

        var existing = fan.GetComponentInChildren<FanWindParticles>();
        if (existing != null)
            return existing;

        var windParticles = FanWindParticles.Create(fan.transform, fan.gameObject.layer, registerUndo: true);
        FanWindParticles.AssignToFan(fan, windParticles);
        return windParticles;
    }
}
#endif
