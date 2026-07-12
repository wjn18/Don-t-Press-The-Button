using UnityEngine;

/// <summary>
/// 关卡 HUD 根 Canvas。每个关卡场景应有一个实例，ScreenFade、HealthUI 等挂在其子物体上。
/// </summary>
[RequireComponent(typeof(Canvas))]
public class LevelUICanvas : MonoBehaviour
{
    static LevelUICanvas instance;

    public static LevelUICanvas Instance => instance;

    public Canvas Canvas { get; private set; }

    void Awake()
    {
        if (instance != null && instance != this)
            Debug.LogWarning("[LevelUICanvas] 场景中存在多个 LevelUICanvas，请只保留一个。");

        instance = this;
        Canvas = GetComponent<Canvas>();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
