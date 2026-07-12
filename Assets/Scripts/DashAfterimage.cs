using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 冲刺残影：冲刺期间每隔一段时间生成一张与玩家当前 Sprite 相同的半透明副本，并逐渐淡出消失。
/// 挂在 Player 根物体上，自动寻找子物体中的 SpriteRenderer。
/// </summary>
public class DashAfterimage : MonoBehaviour
{
    [Header("生成频率")]
    [Tooltip("两张残影之间的间隔（秒）。越小残影越密集。")]
    [SerializeField] float spawnInterval = 0.04f;

    [Header("外观")]
    [Tooltip("残影颜色，Alpha 控制初始透明度。")]
    [SerializeField] Color color = new Color(0.4f, 0.8f, 1f, 0.6f);
    [Tooltip("残影完全消失需要的时间（秒）。")]
    [SerializeField] float fadeDuration = 0.15f;
    [Tooltip("残影使用的排序层 Order（比角色小则在角色后面）。")]
    [SerializeField] int sortingOrderOffset = -1;

    [Header("引用（留空则自动查找）")]
    [SerializeField] PlayerController player;
    [SerializeField] SpriteRenderer sourceRenderer;

    float spawnTimer;
    readonly List<AfterimageInstance> active = new();
    readonly Stack<AfterimageInstance> pool = new();

    void Awake()
    {
        if (player == null)
            player = GetComponent<PlayerController>();

        if (sourceRenderer == null)
            sourceRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    void Update()
    {
        if (player == null || sourceRenderer == null)
            return;

        if (player.IsDashing)
        {
            spawnTimer -= Time.deltaTime;
            if (spawnTimer <= 0f)
            {
                Spawn();
                spawnTimer = spawnInterval;
            }
        }
        else
        {
            spawnTimer = 0f;
        }

        FadeAll();
    }

    void Spawn()
    {
        var inst = pool.Count > 0 ? pool.Pop() : CreateInstance();
        inst.Activate(
            sourceRenderer.sprite,
            sourceRenderer.transform.position,
            sourceRenderer.transform.rotation,
            sourceRenderer.transform.lossyScale,
            color,
            fadeDuration,
            sourceRenderer.sortingLayerID,
            sourceRenderer.sortingOrder + sortingOrderOffset);

        active.Add(inst);
    }

    void FadeAll()
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var inst = active[i];
            inst.Tick(Time.deltaTime);

            if (inst.IsDone)
            {
                inst.Deactivate();
                pool.Push(inst);
                active.RemoveAt(i);
            }
        }
    }

    AfterimageInstance CreateInstance()
    {
        var go = new GameObject("Afterimage");
        go.transform.SetParent(null);
        var sr = go.AddComponent<SpriteRenderer>();
        return new AfterimageInstance(go, sr);
    }

    void OnDestroy()
    {
        foreach (var inst in active)
            Destroy(inst.Go);

        while (pool.Count > 0)
            Destroy(pool.Pop().Go);
    }

    class AfterimageInstance
    {
        public GameObject Go { get; }
        public bool IsDone => elapsed >= fadeDuration;

        SpriteRenderer sr;
        float fadeDuration;
        float elapsed;
        Color startColor;

        public AfterimageInstance(GameObject go, SpriteRenderer sr)
        {
            Go = go;
            this.sr = sr;
        }

        public void Activate(
            Sprite sprite,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale,
            Color color,
            float duration,
            int sortingLayerID,
            int sortingOrder)
        {
            Go.transform.position = position;
            Go.transform.rotation = rotation;
            Go.transform.localScale = scale;

            sr.sprite = sprite;
            sr.color = color;
            sr.sortingLayerID = sortingLayerID;
            sr.sortingOrder = sortingOrder;

            startColor = color;
            fadeDuration = duration;
            elapsed = 0f;
            Go.SetActive(true);
        }

        public void Deactivate()
        {
            Go.SetActive(false);
        }

        public void Tick(float dt)
        {
            elapsed += dt;
            float t = Mathf.Clamp01(elapsed / fadeDuration);
            var c = startColor;
            c.a = Mathf.Lerp(startColor.a, 0f, t);
            sr.color = c;
        }
    }
}
