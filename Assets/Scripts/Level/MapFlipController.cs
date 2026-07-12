using System.Collections;
using UnityEngine;

/// <summary>
/// 关卡地图反转：绕支点旋转地图内容，并同步翻转玩家重力（摄像机保持正常，Game 里可见天地颠倒）。
/// </summary>
[RequireComponent(typeof(LevelRoot))]
public class MapFlipController : MonoBehaviour
{
    static MapFlipController instance;

    [Tooltip("会随反转一起旋转的地图根节点（Tilemap / 机关等）。留空则自动查找场景中的 Grid。")]
    [SerializeField] Transform flipRoot;

    [Header("过渡")]
    [SerializeField] bool useFadeTransition = true;
    [SerializeField] float fadeOutDuration = 0.25f;
    [SerializeField] float blackHoldDuration = 0.05f;
    [SerializeField] float fadeInDuration = 0.25f;
    [SerializeField] float flipCooldown = 0.5f;

    bool isFlipped;
    bool isTransitioning;
    float cooldownTimer;

    public static MapFlipController Instance => instance;
    public bool IsFlipped => isFlipped;
    public float GravityDirection => isFlipped ? 1f : -1f;

    void Awake()
    {
        instance = this;
        if (flipRoot == null)
            flipRoot = FindFlipRootUnderLevelRoot();

        if (flipRoot == null)
            flipRoot = FindFlipRoot();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;
    }

    public bool CanFlip => !isTransitioning && cooldownTimer <= 0f;

    public void ToggleFlip(Transform pivot = null)
    {
        if (!CanFlip)
            return;

        StartCoroutine(FlipSequence(pivot));
    }

    IEnumerator FlipSequence(Transform pivot)
    {
        isTransitioning = true;
        PlayerInput.SetEnabled(false);

        var fade = ScreenFade.Instance;
        if (useFadeTransition && fade != null)
        {
            yield return fade.FadeTo(1f, fadeOutDuration);

            if (blackHoldDuration > 0f)
                yield return new WaitForSeconds(blackHoldDuration);
        }

        ApplyFlip(GetPivotPosition(pivot));

        if (useFadeTransition && fade != null)
            yield return fade.FadeTo(0f, fadeInDuration);

        if (FindObjectOfType<LevelRoot>()?.definition != null)
            FindObjectOfType<LevelRoot>().definition.ApplyInputRestrictions();
        else
            PlayerInput.SetEnabled(true);

        isTransitioning = false;
        cooldownTimer = flipCooldown;
    }

    Vector2 GetPivotPosition(Transform pivot)
    {
        if (pivot != null)
            return pivot.position;

        var player = FindObjectOfType<PlayerController>();
        return player != null ? (Vector2)player.transform.position : Vector2.zero;
    }

    void ApplyFlip(Vector2 pivot)
    {
        isFlipped = !isFlipped;
        var pivot3 = new Vector3(pivot.x, pivot.y, 0f);

        if (flipRoot != null)
            flipRoot.RotateAround(pivot3, Vector3.forward, 180f);

        var levelRoot = GetComponent<LevelRoot>();
        levelRoot?.RefreshMarkers();
        if (levelRoot != null)
        {
            RotateMarkerIfNeeded(levelRoot.SpawnPoint?.transform, pivot3);
            RotateMarkerIfNeeded(levelRoot.Goal?.transform, pivot3);
            RotateMarkerIfNeeded(levelRoot.KillLine?.transform, pivot3);
        }

        var player = FindObjectOfType<PlayerController>();
        if (player != null)
        {
            player.transform.RotateAround(pivot3, Vector3.forward, 180f);
            player.OnMapFlipped(isFlipped);
        }
    }

    static void RotateAroundPivot(Transform target, Vector3 pivot)
    {
        if (target != null)
            target.RotateAround(pivot, Vector3.forward, 180f);
    }

    void RotateMarkerIfNeeded(Transform marker, Vector3 pivot)
    {
        if (marker == null || flipRoot == null)
            return;

        if (marker.IsChildOf(flipRoot))
            return;

        RotateAroundPivot(marker, pivot);
    }

    static Transform FindFlipRootUnderLevelRoot()
    {
        var levelRoot = FindObjectOfType<LevelRoot>();
        if (levelRoot == null)
            return null;

        var map = levelRoot.transform.Find("Map");
        return map != null ? map : null;
    }

    static Transform FindFlipRoot()
    {
        var grid = FindObjectOfType<Grid>();
        if (grid == null)
            return null;

        return grid.transform.parent != null ? grid.transform.parent : grid.transform;
    }
}
