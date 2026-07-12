using UnityEngine;

/// <summary>
/// 进入关卡场景时初始化玩家位置。
/// </summary>
[RequireComponent(typeof(LevelRoot))]
public class LevelBootstrap : MonoBehaviour
{
    LevelRoot levelRoot;

    void Awake()
    {
        levelRoot = GetComponent<LevelRoot>();
        levelRoot.RefreshMarkers();
        EnsureMapFlipController();
        SetupPlayer();
        SetupCamera();
        ApplyInputRestrictions();
    }

    void ApplyInputRestrictions()
    {
        if (levelRoot.definition != null)
            levelRoot.definition.ApplyInputRestrictions();
        else
            PlayerInput.ResetLevelConfig();
    }

    static void EnsureMapFlipController()
    {
        if (FindObjectOfType<MapFlipController>() != null)
            return;

        var levelRoot = FindObjectOfType<LevelRoot>();
        if (levelRoot != null)
            levelRoot.gameObject.AddComponent<MapFlipController>();
    }

    void SetupPlayer()
    {
        if (levelRoot.SpawnPoint == null)
        {
            Debug.LogWarning("[LevelBootstrap] 未找到出生点，跳过玩家初始化。");
            return;
        }

        var existingPlayer = FindObjectOfType<PlayerController>();
        if (existingPlayer != null)
        {
            EnsurePlayerComponents(existingPlayer);
            existingPlayer.transform.position = levelRoot.SpawnPoint.Position;
            return;
        }

        if (levelRoot.playerPrefab == null)
        {
            Debug.LogWarning("[LevelBootstrap] 未指定 playerPrefab，且场景中没有玩家。");
            return;
        }

        var playerObject = Instantiate(levelRoot.playerPrefab, levelRoot.SpawnPoint.Position, Quaternion.identity);
        var player = playerObject.GetComponent<PlayerController>();
        if (player != null)
            EnsurePlayerComponents(player);
    }

    static void EnsurePlayerComponents(PlayerController player)
    {
        if (player.GetComponent<PlayerDeath>() == null)
            player.gameObject.AddComponent<PlayerDeath>();

        if (player.GetComponent<PlayerHealth>() == null)
            player.gameObject.AddComponent<PlayerHealth>();

        if (player.GetComponent<PlayerPickup>() == null)
            player.gameObject.AddComponent<PlayerPickup>();

        var playerAnimation = player.GetComponentInChildren<PlayerAnimation>();
        if (playerAnimation != null && playerAnimation.GetComponent<PlayerHitFlash>() == null)
            playerAnimation.gameObject.AddComponent<PlayerHitFlash>();
    }

    void SetupCamera()
    {
        var follow = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (follow == null)
            follow = FindObjectOfType<CameraFollow>();
        if (follow == null)
            return;

        follow.transform.rotation = Quaternion.identity;

        var player = FindObjectOfType<PlayerController>();
        if (player != null)
            follow.SetTarget(player.transform);
    }
}
