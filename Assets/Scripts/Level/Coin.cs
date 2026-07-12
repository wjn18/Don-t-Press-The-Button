using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Collectible coin. The player collects it by entering the trigger.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Coin : MonoBehaviour
{
    [SerializeField] int value = 1;
    [SerializeField] Sprite faceSprite;
    [SerializeField] Sprite sideSprite;
    [SerializeField] float animationFrameSeconds = 0.16f;
    [SerializeField] AudioClip collectSound;
    [SerializeField] bool destroyOnCollect = true;

    public UnityEvent onCollected;

    SpriteRenderer spriteRenderer;
    bool collected;
    float animationTimer;
    bool showingSideSprite;

    public int Value => value;

    void Reset()
    {
        EnsureTriggerCollider();
    }

    void OnValidate()
    {
        value = Mathf.Max(1, value);
        animationFrameSeconds = Mathf.Max(0.02f, animationFrameSeconds);
        CacheComponents();
        ApplyCurrentSprite();
        EnsureTriggerCollider();
    }

    void Awake()
    {
        CacheComponents();
        ApplyCurrentSprite();
    }

    void Update()
    {
        if (collected || spriteRenderer == null || faceSprite == null || sideSprite == null)
            return;

        animationTimer += Time.deltaTime;
        if (animationTimer < animationFrameSeconds)
            return;

        animationTimer -= animationFrameSeconds;
        showingSideSprite = !showingSideSprite;
        ApplyCurrentSprite();
    }

    void CacheComponents()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void ApplyCurrentSprite()
    {
        if (spriteRenderer == null)
            return;

        var nextSprite = showingSideSprite ? sideSprite : faceSprite;
        if (nextSprite != null)
            spriteRenderer.sprite = nextSprite;
    }

    void EnsureTriggerCollider()
    {
        var collider = GetComponent<Collider2D>();
        if (collider != null)
            collider.isTrigger = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other.GetComponent<PlayerController>() == null)
            return;

        Collect(other.gameObject);
    }

    public void Collect()
    {
        Collect(null);
    }

    public void Collect(GameObject collector)
    {
        if (collected)
            return;

        collected = true;
        onCollected?.Invoke();
        EventBus.Raise(new CoinCollectedEvent(this, value, transform.position, collector));

        if (collectSound != null)
            AudioSource.PlayClipAtPoint(collectSound, transform.position);

        if (destroyOnCollect)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }
}
