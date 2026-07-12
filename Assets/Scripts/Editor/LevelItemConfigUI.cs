using UnityEditor;
using UnityEngine;

/// <summary>
/// 机关添加按钮 UI。
/// </summary>
public static class LevelItemConfigUI
{
    public static void DrawAddButtons()
    {
        EditorGUILayout.LabelField("添加机关", EditorStyles.boldLabel);

        var catalog = LevelItemUtility.GetCatalogPrefabs();
        if (catalog.Count == 0)
        {
            EditorGUILayout.HelpBox($"未在 {LevelItemUtility.ItemPrefabsFolder} 找到 Item Prefab。", MessageType.Warning);
            return;
        }

        var columns = Mathf.Max(1, Mathf.FloorToInt(EditorGUIUtility.currentViewWidth / 110f));
        var index = 0;
        while (index < catalog.Count)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for (var col = 0; col < columns && index < catalog.Count; col++, index++)
                {
                    var prefab = catalog[index];
                    var label = LevelItemUtility.GetDisplayName(prefab);
                    if (GUILayout.Button(new GUIContent(label, prefab.name)))
                        LevelItemUtility.SpawnItem(prefab);
                }
            }
        }
    }
}
