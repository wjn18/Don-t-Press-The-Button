using UnityEngine;
using TMPro;

/// <summary>
/// Coin counter HUD. The UI hierarchy lives in the prefab; this component only updates it.
/// </summary>
public class CoinCounterUI : MonoBehaviour
{
    [Header("Display")]
    [SerializeField] TMP_Text countText;
    [SerializeField] RectTransform countRect;
    [SerializeField] CanvasGroup canvasGroup;

    [Header("Animation")]
    [SerializeField] float collectPopScale = 0.22f;
    [SerializeField] float collectPopDuration = 0.18f;

    int coinCount;
    float popTimer;

    void Awake()
    {
        ResolveReferences();
        SetVisible(true);
        RefreshText();
    }

    void OnValidate()
    {
        ResolveReferences();
    }

    void OnEnable()
    {
        EventBus.Subscribe<CoinCollectedEvent>(OnCoinCollected);
    }

    void OnDisable()
    {
        EventBus.Unsubscribe<CoinCollectedEvent>(OnCoinCollected);
    }

    void Update()
    {
        if (countRect == null)
            return;

        if (popTimer <= 0f)
        {
            countRect.localScale = Vector3.one;
            return;
        }

        popTimer = Mathf.Max(0f, popTimer - Time.unscaledDeltaTime);
        var t = popTimer / collectPopDuration;
        var scale = 1f + Mathf.Sin(t * Mathf.PI) * collectPopScale;
        countRect.localScale = new Vector3(scale, scale, 1f);
    }

    void ResolveReferences()
    {
        if (countText == null)
            countText = GetComponentInChildren<TMP_Text>(true);
        if (countRect == null && countText != null)
            countRect = countText.GetComponent<RectTransform>();
        if (canvasGroup == null)
            canvasGroup = GetComponent<CanvasGroup>();
    }

    void OnCoinCollected(CoinCollectedEvent evt)
    {
        coinCount += Mathf.Max(1, evt.Value);
        popTimer = collectPopDuration;
        RefreshText();
    }

    void RefreshText()
    {
        if (countText != null)
            countText.text = coinCount.ToString();
    }

    void SetVisible(bool visible)
    {
        if (canvasGroup == null)
            return;

        canvasGroup.alpha = visible ? 1f : 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }
}
