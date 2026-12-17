using UnityEngine;

/// <summary>
/// 可拾取物品：角色碰到 → 记入存档 → 弹出叙事文字 → 物品消失。
/// 已拾取过的物品在场景加载时会自动隐藏。
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class ItemPickup : MonoBehaviour
{
    [Header("身份")]
    public string itemId = "broken_string";
    public string itemName = "断裂的琴弦";
    [TextArea] public string[] lore = new string[0];

    [Header("引用")]
    public LorePopup popup;
    public Transform visual;

    [Header("合成（可选）")]
    public string requireItemId;      // 需要已持有的物品 id
    public string synthItemId;        // 合成得到的物品 id
    public string synthName;          // 合成后的名字
    [TextArea] public string[] synthLore = new string[0];

    [Header("浮动动画")]
    public float bobHeight = 0.15f;
    public float bobSpeed = 1.8f;
    [Header("脉冲发光")]
    public bool pulse = true;
    public float pulseScale = 0.12f;
    public float pulseSpeed = 2.6f;
    public float glowAlpha = 0.55f;

    Vector3 basePos;
    Vector3 baseScale;
    SpriteRenderer sr;
    bool taken;

    void Start()
    {
        basePos = visual != null ? visual.localPosition : Vector3.zero;
        baseScale = visual != null ? visual.localScale : Vector3.one;
        sr = visual != null ? visual.GetComponent<SpriteRenderer>() : null;

        // 已经捡过了 → 直接不出现
        if (GameState.HasItem(itemId))
        {
            gameObject.SetActive(false);
            return;
        }
        var col = GetComponent<BoxCollider2D>();
        col.isTrigger = true;
    }

    void Update()
    {
        if (visual == null) return;

        // 上下浮动
        float y = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        visual.localPosition = basePos + new Vector3(0f, y, 0f);

        // 呼吸式缩放 + 明暗，让它在暗场景里显眼
        if (pulse)
        {
            float k = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseScale;
            visual.localScale = baseScale * k;
            if (sr != null)
            {
                var c = sr.color;
                c.a = 1f;
                c.r = Mathf.Lerp(0.85f, 1f, (k - (1f - pulseScale)) / (2f * pulseScale));
                sr.color = c;
            }
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken) return;
        if (!other.CompareTag("Player")) return;

        taken = true;
        GameState.AddItem(itemId);

        // 合成：如果已持有 requireItemId，自动合成 synthItemId
        bool synth = false;
        if (!string.IsNullOrEmpty(requireItemId) && !string.IsNullOrEmpty(synthItemId)
            && GameState.HasItem(requireItemId) && !GameState.HasItem(synthItemId))
        {
            GameState.AddItem(synthItemId);
            synth = true;
        }

        // 统一配方检查：先捡琴头、后捡残琴（或反过来）都能合成
        bool crafted = Recipes.Check();
        if (crafted && !synth)
        {
            synth = true;
            synthName = Recipes.SynthName;
            synthLore = Recipes.SynthLore;
        }

        Sfx.PlayPickup();
        string showTitle = itemName;
        string[] showLore = lore;
        if (synth && synthLore != null && synthLore.Length > 0)
        {
            showTitle = string.IsNullOrEmpty(synthName) ? itemName : synthName;
            showLore = synthLore;
        }
        if (popup != null) popup.Show(showTitle, showLore);
        else SimpleLore.Show(showTitle, showLore);

        Debug.Log(synth
            ? $"[Item] 拾取 {itemName} → 合成 {synthName}（{synthItemId}）"
            : $"[Item] 拾取 {itemName}（{itemId}）");

        gameObject.SetActive(false);
    }
}
