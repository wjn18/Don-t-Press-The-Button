using System.Collections;
using UnityEngine;

/// <summary>
/// 全屏黑幕淡入淡出，用于死亡重生等过渡。
/// 挂在 LevelUICanvas 根物体上，引用子物体 FadeOverlay 的 CanvasGroup。
/// </summary>
public class ScreenFade : MonoBehaviour
{
    static ScreenFade instance;

    [SerializeField] CanvasGroup canvasGroup;

    public static ScreenFade Instance
    {
        get
        {
            if (instance != null)
                return instance;

            instance = FindObjectOfType<ScreenFade>();
            if (instance == null)
                Debug.LogError("[ScreenFade] 场景中未找到 LevelUICanvas（请放置 Assets/Prefab/LevelUICanvas.prefab）。");

            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        ResolveCanvasGroup();

        if (canvasGroup != null)
            canvasGroup.alpha = 0f;
    }

    void ResolveCanvasGroup()
    {
        if (canvasGroup == null)
            canvasGroup = GetComponentInChildren<CanvasGroup>(true);
    }

    public IEnumerator FadeTo(float targetAlpha, float duration)
    {
        ResolveCanvasGroup();
        if (canvasGroup == null)
            yield break;

        float startAlpha = canvasGroup.alpha;
        if (duration <= 0f)
        {
            canvasGroup.alpha = targetAlpha;
            yield break;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
            yield return null;
        }

        canvasGroup.alpha = targetAlpha;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
