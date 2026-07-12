using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 运行时创建心形 Image，并根据 PlayerHealth 刷新显示。
/// 将本组件挂在 LevelUICanvas 下的任意 HUD 面板即可。
/// </summary>
public class HealthUI : MonoBehaviour
{
    [Header("心形 Sprite")]
    [SerializeField] Sprite heartFull;
    [SerializeField] Sprite heartHalf;
    [SerializeField] Sprite heartEmpty;

    [Header("布局")]
    [SerializeField] RectTransform heartContainer;
    [SerializeField] float heartSize = 64f;
    [SerializeField] float heartSpacing = 8f;

    Image[] heartImages;
    PlayerHealth trackedHealth;

    void Start()
    {
        if (!HasHeartSprites())
            return;

        if (!BindToPlayer())
            return;

        BuildHeartImages(trackedHealth.HeartSlotCount);
        Refresh();
    }

    void OnDestroy()
    {
        if (trackedHealth != null)
            trackedHealth.OnChanged -= Refresh;
    }

    bool HasHeartSprites()
    {
        if (heartFull != null && heartHalf != null && heartEmpty != null)
            return true;

        Debug.LogError("[HealthUI] 请在 Inspector 中指定心形 Sprite（Full / Half / Empty）。");
        return false;
    }

    void BuildHeartImages(int heartCount)
    {
        var container = heartContainer != null ? heartContainer : transform as RectTransform;
        if (container == null)
        {
            Debug.LogError("[HealthUI] 需要挂在带 RectTransform 的 UI 物体上，或指定 Heart Container。");
            return;
        }

        heartImages = new Image[heartCount];
        for (int i = 0; i < heartCount; i++)
        {
            var heartObject = new GameObject($"Heart_{i + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            heartObject.transform.SetParent(container, false);

            var rect = heartObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(heartSize, heartSize);
            rect.anchoredPosition = new Vector2(i * (heartSize + heartSpacing), 0f);

            var image = heartObject.GetComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            image.sprite = heartFull;
            heartImages[i] = image;
        }
    }

    bool BindToPlayer()
    {
        trackedHealth = FindObjectOfType<PlayerHealth>();
        if (trackedHealth == null)
        {
            Debug.LogWarning("[HealthUI] 场景中未找到 PlayerHealth。");
            return false;
        }

        trackedHealth.OnChanged += Refresh;
        return true;
    }

    void Refresh()
    {
        if (trackedHealth == null || heartImages == null || heartImages.Length == 0)
            return;

        int max = trackedHealth.MaxHalfHearts;
        int current = trackedHealth.CurrentHalfHearts;
        int slotCount = heartImages.Length;

        for (int i = 0; i < slotCount; i++)
        {
            if (heartImages[i] == null)
                continue;

            int filledInSlot = GetFilledInSlot(max, current, slotCount, i);
            heartImages[i].sprite = filledInSlot >= 2
                ? heartFull
                : filledInSlot == 1
                    ? heartHalf
                    : heartEmpty;
        }
    }

    static int GetSlotMaxHalfHearts(int maxHalfHearts, int slotCount, int slotIndex)
    {
        int remaining = maxHalfHearts;
        for (int i = slotCount - 1; i >= 0; i--)
        {
            int cap = i == 0 ? remaining : Mathf.Min(2, remaining);
            if (i == slotIndex)
                return cap;
            remaining -= cap;
        }

        return 0;
    }

    static int GetFilledInSlot(int maxHalfHearts, int currentHalfHearts, int slotCount, int slotIndex)
    {
        int lostRemaining = maxHalfHearts - currentHalfHearts;
        for (int i = 0; i < slotCount; i++)
        {
            int cap = GetSlotMaxHalfHearts(maxHalfHearts, slotCount, i);
            int loseHere = Mathf.Min(cap, lostRemaining);
            if (i == slotIndex)
                return cap - loseHere;
            lostRemaining -= loseHere;
        }

        return 0;
    }
}
