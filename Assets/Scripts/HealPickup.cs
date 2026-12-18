using UnityEngine;

/// <summary>
/// 药瓶拾取物（原爱心）：碰到后收进药瓶栏（最多 3 个），按 H 喝一瓶回 3 血。
/// 满 3 个时留在地上不消耗。外观优先用 Resources/Items/item_potion。
/// </summary>
public class HealPickup : MonoBehaviour
{
    public Sprite sprite;       // 兼容旧引用（Boss 转阶段 / 构建器传入）；有 item_potion 时以它为准
    public int heal = Potions.HealAmount;   // 兼容字段（实际数值统一走 Potions.HealAmount）
    public float bob = 0.12f;
    public float bobSpeed = 2.4f;

    Vector3 basePos;

    /// <summary>生成一个药瓶（Boss 转阶段时用）。</summary>
    public static HealPickup Spawn(Vector3 pos, Sprite spr, int amount)
    {
        var go = new GameObject("PotionPickup");
        go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.2f, 1.6f);
        var hp = go.AddComponent<HealPickup>();
        hp.sprite = spr;
        hp.heal = amount;
        return hp;
    }

    void Start()
    {
        basePos = transform.position;

        var potion = Resources.Load<Sprite>("Items/item_potion");
        if (potion != null) sprite = potion;

        var vis = new GameObject("Visual");
        vis.transform.SetParent(transform, false);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 9;
        if (sprite != null)
        {
            float k = 0.85f / Mathf.Max(0.01f, sprite.bounds.size.y);
            vis.transform.localScale = Vector3.one * k;
        }
    }

    void Update()
    {
        transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * bobSpeed) * bob, 0f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        var hurt = other.GetComponentInParent<PlayerHurt>();
        if (hurt == null) return;
        if (hurt.IsDeadOrDying) return;
        if (!Potions.Add()) return;      // 药瓶满了：留在地上

        Sfx.PlayPickup();
        Debug.Log($"[Potion] 拾取药瓶 → {Potions.Count}/{Potions.Max}");
        Destroy(gameObject);
    }
}
