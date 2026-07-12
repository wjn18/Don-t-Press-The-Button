using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class LevelCreationUtility
{
    public const string LevelsFolder = "Assets/Levels";
    public const string DefinitionsFolder = "Assets/LevelData/Definitions";
    public const string DatabaseFolder = "Assets/LevelData";
    public const string DatabaseAssetPath = DatabaseFolder + "/LevelDatabase.asset";
    public const string MapPrefabPath = "Assets/Prefab/Map.prefab";
    public const string PlayerPrefabPath = "Assets/Prefab/Player.prefab";
    public const string GoalPrefabPath = "Assets/Prefab/Goal.prefab";
    public const string KillLinePrefabPath = "Assets/Prefab/LevelKillLine.prefab";
    public const string LevelUICanvasPrefabPath = "Assets/Prefab/LevelUICanvas.prefab";
    public const string ScreenFadePrefabPath = LevelUICanvasPrefabPath;
    public const float DefaultGoalLocalX = 8f;

    public static LevelDatabase GetOrCreateDatabase()
    {
        var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabaseAssetPath);
        if (database != null)
            return database;

        EnsureFolder(DatabaseFolder);
        database = ScriptableObject.CreateInstance<LevelDatabase>();
        AssetDatabase.CreateAsset(database, DatabaseAssetPath);
        AssetDatabase.SaveAssets();
        return database;
    }

    public static LevelDefinition CreateNewLevel(LevelDatabase database, string levelId, string displayName)
    {
        if (database == null)
            throw new System.ArgumentNullException(nameof(database));

        EnsureFolder(LevelsFolder);
        EnsureFolder(DefinitionsFolder);

        var safeId = SanitizeFileName(levelId);
        var scenePath = $"{LevelsFolder}/Level_{safeId}.unity";
        var definitionPath = $"{DefinitionsFolder}/Level_{safeId}.asset";

        if (HasLevelAssetConflict(database, levelId, scenePath, definitionPath))
        {
            if (!TryResolveLevelAssetConflict(database, levelId, scenePath, definitionPath))
                return null;
        }

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateMainCamera();
        InstantiateLevelUICanvasPrefab();

        var rootObject = new GameObject("LevelRoot");
        var root = rootObject.AddComponent<LevelRoot>();
        rootObject.AddComponent<LevelBootstrap>();
        var flipController = rootObject.AddComponent<MapFlipController>();
        ApplyDefaultPrefabs(root);

        CreateSpawnPoint(rootObject.transform);
        InstantiateGoalPrefab(rootObject.transform, new Vector3(DefaultGoalLocalX, 0f, 0f));
        InstantiateKillLinePrefab(rootObject.transform, new Vector3(0f, -12f, 0f));

        var mapObject = InstantiateMapPrefab(rootObject.transform);
        EnsureItemsFolder(mapObject != null ? mapObject.transform : null);
        ConfigureMapFlipController(flipController, mapObject != null ? mapObject.transform : null);

        var definition = ScriptableObject.CreateInstance<LevelDefinition>();
        definition.levelId = levelId;
        definition.displayName = displayName;
        definition.sortOrder = database.levels.Count;
        definition.scenePath = scenePath;

        root.definition = definition;

        AssetDatabase.CreateAsset(definition, definitionPath);
        AssetDatabase.SaveAssets();

        var definitionAsset = AssetDatabase.LoadAssetAtPath<LevelDefinition>(definitionPath);
        root.definition = definitionAsset;

        EditorSceneManager.SaveScene(scene, scenePath);
        database.levels.Add(definitionAsset);

        EditorUtility.SetDirty(database);
        AssetDatabase.SaveAssets();
        AddSceneToBuildSettings(scenePath);

        Selection.activeGameObject = rootObject;
        EditorGUIUtility.PingObject(definitionAsset);

        return definitionAsset;
    }

    public static void OpenLevelScene(LevelDefinition definition)
    {
        if (definition == null || string.IsNullOrEmpty(definition.scenePath))
            return;

        if (!File.Exists(definition.scenePath))
        {
            EditorUtility.DisplayDialog("打开失败", $"场景不存在：{definition.scenePath}", "确定");
            return;
        }

        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            EditorSceneManager.OpenScene(definition.scenePath);
            BindSceneDefinitionToAsset();
        }
    }

    public static bool BindSceneDefinitionToAsset(LevelRoot root = null)
    {
        if (Application.isPlaying)
            return false;

        root ??= Object.FindObjectOfType<LevelRoot>();
        if (root == null || root.definition == null)
            return false;

        if (IsExternalAsset(root.definition))
            return false;

        var asset = FindDefinitionAsset(root.definition);
        if (asset == null)
            return false;

        Undo.RecordObject(root, "Bind Level Definition Asset");
        root.definition = asset;
        EditorUtility.SetDirty(root);
        if (root.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(root.gameObject.scene);

        return true;
    }

    public static LevelDefinition ResolveDefinition(LevelDefinition definition)
    {
        if (definition == null)
            return null;

        if (IsExternalAsset(definition))
            return definition;

        return FindDefinitionAsset(definition) ?? definition;
    }

    static bool IsExternalAsset(LevelDefinition definition)
    {
        var path = AssetDatabase.GetAssetPath(definition);
        return !string.IsNullOrEmpty(path) && !path.EndsWith(".unity");
    }

    static LevelDefinition FindDefinitionAsset(LevelDefinition embedded)
    {
        if (embedded == null)
            return null;

        var expectedPath = $"{DefinitionsFolder}/Level_{SanitizeFileName(embedded.levelId)}.asset";
        var asset = AssetDatabase.LoadAssetAtPath<LevelDefinition>(expectedPath);
        if (asset != null)
            return asset;

        var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabaseAssetPath);
        if (database == null)
            return null;

        return database.levels.Find(level =>
            level != null
            && level.levelId == embedded.levelId
            && level.scenePath == embedded.scenePath);
    }

    public static List<string> ValidateDefinition(LevelDefinition definition)
    {
        var errors = new List<string>();
        if (definition == null)
        {
            errors.Add("未选择关卡。");
            return errors;
        }

        if (string.IsNullOrWhiteSpace(definition.levelId))
            errors.Add("Level Id 不能为空。");

        if (string.IsNullOrEmpty(definition.scenePath))
        {
            errors.Add("未配置 scenePath。");
            return errors;
        }

        if (!File.Exists(definition.scenePath))
        {
            errors.Add($"场景文件不存在：{definition.scenePath}");
            return errors;
        }

        var openedTemporarily = false;
        Scene loadedScene = default;

        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.path == definition.scenePath)
            {
                loadedScene = scene;
                break;
            }
        }

        if (!loadedScene.IsValid())
        {
            loadedScene = EditorSceneManager.OpenScene(definition.scenePath, OpenSceneMode.Additive);
            openedTemporarily = true;
        }

        try
        {
            var root = FindLevelRootInScene(loadedScene);
            if (root == null)
                errors.Add("场景中缺少 LevelRoot。");
            else
                errors.AddRange(root.Validate());
        }
        finally
        {
            if (openedTemporarily && loadedScene.IsValid())
                EditorSceneManager.CloseScene(loadedScene, true);
        }

        return errors;
    }

    public static List<string> ValidateOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = FindLevelRootInScene(scene);
        if (root == null)
            return new List<string> { "当前场景缺少 LevelRoot。" };

        return root.Validate();
    }

    public static List<string> RepairDefinition(LevelDefinition definition)
    {
        var messages = new List<string>();
        if (definition == null)
        {
            messages.Add("未选择关卡，无法修复。");
            return messages;
        }

        if (string.IsNullOrEmpty(definition.scenePath))
        {
            messages.Add("未配置 scenePath，无法定位要修复的场景。");
            return messages;
        }

        if (!File.Exists(definition.scenePath))
        {
            messages.Add($"场景文件不存在，无法修复：{definition.scenePath}");
            return messages;
        }

        var openedTemporarily = false;
        Scene loadedScene = default;

        for (var i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.path == definition.scenePath)
            {
                loadedScene = scene;
                break;
            }
        }

        if (!loadedScene.IsValid())
        {
            loadedScene = EditorSceneManager.OpenScene(definition.scenePath, OpenSceneMode.Additive);
            openedTemporarily = true;
        }

        var previousActiveScene = SceneManager.GetActiveScene();
        try
        {
            SceneManager.SetActiveScene(loadedScene);
            messages.AddRange(RepairScene(loadedScene, definition));
            if (messages.Count > 0)
                EditorSceneManager.SaveScene(loadedScene);
        }
        finally
        {
            if (previousActiveScene.IsValid())
                SceneManager.SetActiveScene(previousActiveScene);

            if (openedTemporarily && loadedScene.IsValid())
                EditorSceneManager.CloseScene(loadedScene, true);
        }

        AssetDatabase.SaveAssets();
        if (messages.Count == 0)
            messages.Add("没有发现可自动修复的缺失项。");

        return messages;
    }

    public static List<string> RepairOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        var root = FindLevelRootInScene(scene);
        var definition = root != null && root.definition != null
            ? ResolveDefinition(root.definition)
            : FindDefinitionForScene(scene.path);

        var messages = RepairScene(scene, definition);
        if (messages.Count > 0)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
        }
        else
        {
            messages.Add("没有发现可自动修复的缺失项。");
        }

        return messages;
    }

    static List<string> RepairScene(Scene scene, LevelDefinition definition)
    {
        var messages = new List<string>();
        if (!scene.IsValid())
        {
            messages.Add("场景无效，无法修复。");
            return messages;
        }

        var root = FindLevelRootInScene(scene);
        if (root == null)
        {
            var rootObject = new GameObject("LevelRoot");
            root = rootObject.AddComponent<LevelRoot>();
            rootObject.AddComponent<LevelBootstrap>();
            rootObject.AddComponent<MapFlipController>();
            root.definition = definition;
            ApplyDefaultPrefabs(root);
            messages.Add("已创建 LevelRoot，并添加 LevelBootstrap / MapFlipController。");
        }

        if (root.definition == null && definition != null)
        {
            Undo.RecordObject(root, "Bind Level Definition");
            root.definition = definition;
            EditorUtility.SetDirty(root);
            messages.Add("已绑定 LevelDefinition。");
        }

        if (root.GetComponent<LevelBootstrap>() == null)
        {
            Undo.AddComponent<LevelBootstrap>(root.gameObject);
            messages.Add("已添加 LevelBootstrap。");
        }

        var flipController = root.GetComponent<MapFlipController>();
        if (flipController == null)
        {
            flipController = Undo.AddComponent<MapFlipController>(root.gameObject);
            messages.Add("已添加 MapFlipController。");
        }

        if (root.playerPrefab == null)
        {
            ApplyDefaultPrefabs(root);
            messages.Add("已应用默认 Player Prefab。");
        }

        root.RefreshMarkers();
        if (root.SpawnPoint == null)
        {
            CreateSpawnPoint(root.transform);
            messages.Add("已创建 SpawnPoint。");
        }

        root.RefreshMarkers();
        if (root.Goal == null)
        {
            EnsureGoalMarker(root);
            messages.Add("已创建 Goal。");
        }

        root.RefreshMarkers();
        if (root.KillLine == null)
        {
            InstantiateKillLinePrefab(root.transform, root.transform.TransformPoint(new Vector3(0f, -12f, 0f)));
            messages.Add("已创建 LevelKillLine。");
        }

        if (FindComponentInScene<Grid>(scene) == null)
        {
            var mapObject = InstantiateMapPrefab(root.transform);
            EnsureItemsFolder(mapObject != null ? mapObject.transform : null);
            ConfigureMapFlipController(flipController, mapObject != null ? mapObject.transform : null);
            messages.Add("已创建默认 Map。");
        }

        var canvas = FindComponentInScene<LevelUICanvas>(scene);
        if (canvas == null)
        {
            canvas = InstantiateLevelUICanvasPrefab(scene);
            if (canvas != null)
                messages.Add("已创建 LevelUICanvas。");
            else
                messages.Add("未找到 LevelUICanvas 预制体，无法自动创建。");
        }

        if (FindComponentInScene<ScreenFade>(scene) == null && canvas != null)
        {
            Undo.AddComponent<ScreenFade>(canvas.gameObject);
            if (canvas.GetComponent<CanvasGroup>() == null)
                Undo.AddComponent<CanvasGroup>(canvas.gameObject);
            messages.Add("已在 LevelUICanvas 上添加 ScreenFade。");
        }

        if (FindComponentInScene<Camera>(scene) == null)
        {
            CreateMainCamera();
            messages.Add("已创建 Main Camera。");
        }

        root.RefreshMarkers();
        if (messages.Count > 0)
            EditorSceneManager.MarkSceneDirty(scene);

        return messages;
    }

    static LevelRoot FindLevelRootInScene(Scene scene)
    {
        if (!scene.IsValid())
            return null;

        foreach (var root in Object.FindObjectsOfType<LevelRoot>(true))
        {
            if (root.gameObject.scene == scene)
                return root;
        }

        return null;
    }

    static T FindComponentInScene<T>(Scene scene) where T : Component
    {
        if (!scene.IsValid())
            return null;

        foreach (var rootObject in scene.GetRootGameObjects())
        {
            var component = rootObject.GetComponentInChildren<T>(true);
            if (component != null)
                return component;
        }

        return null;
    }

    static LevelDefinition FindDefinitionForScene(string scenePath)
    {
        if (string.IsNullOrEmpty(scenePath))
            return null;

        var database = AssetDatabase.LoadAssetAtPath<LevelDatabase>(DatabaseAssetPath);
        return database != null
            ? database.levels.Find(level => level != null && level.scenePath == scenePath)
            : null;
    }

    public static void AddSceneToBuildSettings(string scenePath)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        if (scenes.Any(scene => scene.path == scenePath))
            return;

        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    public static void AddAllLevelsToBuildSettings(LevelDatabase database)
    {
        if (database == null)
            return;

        foreach (var level in database.OrderedLevels)
        {
            if (!string.IsNullOrEmpty(level.scenePath))
                AddSceneToBuildSettings(level.scenePath);
        }
    }

    public static GameObject LoadDefaultMapPrefab() =>
        AssetDatabase.LoadAssetAtPath<GameObject>(MapPrefabPath);

    public static GameObject LoadDefaultPlayerPrefab() =>
        AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);

    public static GameObject LoadDefaultGoalPrefab() =>
        AssetDatabase.LoadAssetAtPath<GameObject>(GoalPrefabPath);

    public static GameObject LoadDefaultLevelUICanvasPrefab() =>
        AssetDatabase.LoadAssetAtPath<GameObject>(LevelUICanvasPrefabPath);

    public static GameObject LoadDefaultScreenFadePrefab() =>
        LoadDefaultLevelUICanvasPrefab();

    public static GameObject LoadDefaultKillLinePrefab() =>
        AssetDatabase.LoadAssetAtPath<GameObject>(KillLinePrefabPath);

    public static void ApplyDefaultPrefabs(LevelRoot root)
    {
        if (root == null)
            return;

        root.playerPrefab = LoadDefaultPlayerPrefab();
        EditorUtility.SetDirty(root);
    }

    public static void DeleteLevelAssets(string levelId)
    {
        var safeId = SanitizeFileName(levelId);
        DeleteAssetIfExists($"{LevelsFolder}/Level_{safeId}.unity");
        DeleteAssetIfExists($"{DefinitionsFolder}/Level_{safeId}.asset");
        AssetDatabase.SaveAssets();
    }

    public static void RemoveFromDatabase(LevelDatabase database, string levelId)
    {
        if (database == null)
            return;

        database.levels.RemoveAll(level => level == null || level.levelId == levelId);
        EditorUtility.SetDirty(database);
    }

    public static void CleanupDatabase(LevelDatabase database)
    {
        if (database == null)
            return;

        var removed = database.levels.RemoveAll(level => level == null);
        if (removed > 0)
        {
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
        }
    }

    static bool HasLevelAssetConflict(LevelDatabase database, string levelId, string scenePath, string definitionPath)
    {
        if (File.Exists(scenePath) || File.Exists(definitionPath))
            return true;

        return database.levels.Any(level => level != null && level.levelId == levelId);
    }

    static bool TryResolveLevelAssetConflict(
        LevelDatabase database,
        string levelId,
        string scenePath,
        string definitionPath)
    {
        var details = new List<string>();
        if (File.Exists(scenePath))
            details.Add($"场景文件：{scenePath}");
        if (File.Exists(definitionPath))
            details.Add($"配置文件：{definitionPath}");
        if (database.levels.Any(level => level != null && level.levelId == levelId))
            details.Add("LevelDatabase 列表里仍有相同 Level Id。");

        var message =
            "检测到同名关卡残留（通常是从列表删了，但文件还在）：\n\n" +
            string.Join("\n", details) +
            "\n\n是否删除这些残留并重新创建？";

        if (!EditorUtility.DisplayDialog("发现同名关卡残留", message, "删除残留并创建", "取消"))
            return false;

        DeleteLevelAssets(levelId);
        RemoveFromDatabase(database, levelId);
        return true;
    }

    static void DeleteAssetIfExists(string assetPath)
    {
        if (AssetDatabase.LoadAssetAtPath<Object>(assetPath) != null)
            AssetDatabase.DeleteAsset(assetPath);
        else if (File.Exists(assetPath))
            File.Delete(assetPath);
    }

    public static void EnsureDefaultMapInOpenScene()
    {
        if (Object.FindObjectOfType<Grid>() != null)
            return;

        var levelRoot = Object.FindObjectOfType<LevelRoot>();
        var parent = levelRoot != null ? levelRoot.transform : null;
        var mapObject = InstantiateMapPrefab(parent);
        EnsureItemsFolder(mapObject != null ? mapObject.transform : null);

        if (levelRoot != null)
        {
            var flipController = levelRoot.GetComponent<MapFlipController>();
            if (flipController == null)
                flipController = levelRoot.gameObject.AddComponent<MapFlipController>();

            ConfigureMapFlipController(flipController, mapObject != null ? mapObject.transform : null);
        }
    }

    public static void SetupGoalMarker(GameObject goalObject)
    {
        if (goalObject == null)
            return;

        if (goalObject.GetComponent<LevelGoal>() == null)
            goalObject.AddComponent<LevelGoal>();
    }

    public static LevelKillLine InstantiateKillLinePrefab(Transform parent, Vector3 worldPosition)
    {
        var prefab = LoadDefaultKillLinePrefab();
        GameObject instance;

        if (prefab == null)
        {
            Debug.LogWarning($"[LevelCreationUtility] 未找到 KillLine 预制体：{KillLinePrefabPath}，将创建空死亡线。");
            instance = new GameObject("LevelKillLine");
            instance.transform.SetParent(parent, false);
            instance.transform.position = worldPosition;
            instance.AddComponent<LevelKillLine>();
        }
        else
        {
            instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
            if (instance == null)
                return null;

            instance.transform.position = worldPosition;
        }

        Undo.RegisterCreatedObjectUndo(instance, "Create LevelKillLine");
        return instance.GetComponent<LevelKillLine>();
    }

    public static LevelGoal InstantiateGoalPrefab(Transform parent, Vector3 worldPosition)
    {
        var prefab = LoadDefaultGoalPrefab();
        if (prefab == null)
        {
            Debug.LogWarning($"[LevelCreationUtility] 未找到 Goal 预制体：{GoalPrefabPath}，将创建空终点。");
            var fallback = new GameObject("Goal");
            fallback.transform.SetParent(parent, false);
            fallback.transform.position = worldPosition;
            SetupGoalMarker(fallback);
            return fallback.GetComponent<LevelGoal>();
        }

        var instance = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
        if (instance == null)
            return null;

        instance.transform.position = worldPosition;
        Undo.RegisterCreatedObjectUndo(instance, "Create Goal");
        return instance.GetComponent<LevelGoal>();
    }

    public static LevelUICanvas InstantiateLevelUICanvasPrefab()
    {
        if (Object.FindObjectOfType<LevelUICanvas>() != null)
            return Object.FindObjectOfType<LevelUICanvas>();

        var prefab = LoadDefaultLevelUICanvasPrefab();
        if (prefab == null)
        {
            Debug.LogWarning($"[LevelCreationUtility] 未找到 LevelUICanvas 预制体：{LevelUICanvasPrefabPath}");
            return null;
        }

        var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
        if (instance == null)
            return null;

        Undo.RegisterCreatedObjectUndo(instance, "Create LevelUICanvas");
        return instance.GetComponent<LevelUICanvas>();
    }

    static LevelUICanvas InstantiateLevelUICanvasPrefab(Scene scene)
    {
        var existing = FindComponentInScene<LevelUICanvas>(scene);
        if (existing != null)
            return existing;

        var prefab = LoadDefaultLevelUICanvasPrefab();
        if (prefab == null)
        {
            Debug.LogWarning($"[LevelCreationUtility] 未找到 LevelUICanvas 预制体：{LevelUICanvasPrefabPath}");
            return null;
        }

        var instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
        if (instance == null)
            return null;

        Undo.RegisterCreatedObjectUndo(instance, "Create LevelUICanvas");
        return instance.GetComponent<LevelUICanvas>();
    }

    public static LevelUICanvas EnsureLevelUICanvasInScene()
    {
        var existing = Object.FindObjectOfType<LevelUICanvas>();
        if (existing != null)
            return existing;

        return InstantiateLevelUICanvasPrefab();
    }

    public static ScreenFade InstantiateScreenFadePrefab()
    {
        InstantiateLevelUICanvasPrefab();
        return Object.FindObjectOfType<ScreenFade>();
    }

    public static ScreenFade EnsureScreenFadeInScene()
    {
        EnsureLevelUICanvasInScene();
        return Object.FindObjectOfType<ScreenFade>();
    }

    public static LevelGoal EnsureGoalMarker(LevelRoot root)
    {
        if (root == null)
            return null;

        var goal = root.GetComponentInChildren<LevelGoal>(true);
        if (goal != null)
            return goal;

        var existing = root.transform.Find("Goal");
        if (existing != null)
        {
            var position = existing.position;
            Undo.DestroyObjectImmediate(existing.gameObject);
            return InstantiateGoalPrefab(root.transform, position);
        }

        var defaultPosition = root.transform.TransformPoint(new Vector3(DefaultGoalLocalX, 0f, 0f));
        return InstantiateGoalPrefab(root.transform, defaultPosition);
    }

    static void CreateSpawnPoint(Transform parent)
    {
        var spawnObject = new GameObject("SpawnPoint");
        spawnObject.transform.SetParent(parent, false);
        spawnObject.transform.position = new Vector3(-2f, 0f, 0f);
        spawnObject.AddComponent<LevelSpawnPoint>();
    }

    static void EnsureItemsFolder(Transform mapTransform)
    {
        if (mapTransform == null)
            return;

        if (mapTransform.Find("Items") != null)
            return;

        var itemsObject = new GameObject("Items");
        itemsObject.transform.SetParent(mapTransform, false);
        itemsObject.transform.localPosition = Vector3.zero;
    }

    static void ConfigureMapFlipController(MapFlipController controller, Transform mapTransform)
    {
        if (controller == null || mapTransform == null)
            return;

        var serialized = new SerializedObject(controller);
        var flipRootProperty = serialized.FindProperty("flipRoot");
        if (flipRootProperty != null)
        {
            flipRootProperty.objectReferenceValue = mapTransform;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void CreateMainCamera()
    {
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        cameraObject.AddComponent<AudioListener>();
        cameraObject.AddComponent<CameraFollow>();
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
    }

    static GameObject InstantiateMapPrefab(Transform parent = null)
    {
        var mapPrefab = LoadDefaultMapPrefab();
        if (mapPrefab == null)
        {
            Debug.LogWarning($"[LevelCreationUtility] 未找到 Map 预制体：{MapPrefabPath}");
            return null;
        }

        var instance = parent != null
            ? PrefabUtility.InstantiatePrefab(mapPrefab, parent) as GameObject
            : PrefabUtility.InstantiatePrefab(mapPrefab) as GameObject;

        if (instance != null && parent == null)
            Undo.RegisterCreatedObjectUndo(instance, "Create Map");

        return instance;
    }

    static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
            return;

        var parts = folderPath.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    static string SanitizeFileName(string value)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
            value = value.Replace(invalid, '_');

        return string.IsNullOrWhiteSpace(value) ? "NewLevel" : value.Trim();
    }
}
