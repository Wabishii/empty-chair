using UnityEngine;

/// <summary>回血道具：碰到后恢复 heal（默认 2）点生命（满血时不消耗），飘起来方便看到。</summary>
public class HealPickup : MonoBehaviour
{
    public Sprite sprite;
    public int heal = 2;      // 房间清完掉的血包：1 → 2 点
    public float bob = 0.12f;
    public float bobSpeed = 2.4f;

    Vector3 basePos;

    void Start()
    {
        basePos = transform.position;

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
        if (hurt.hp >= hurt.maxHp) return;      // 满血：先不消耗

        hurt.hp = Mathf.Min(hurt.maxHp, hurt.hp + heal);
        Sfx.PlayPickup();
        Debug.Log($"[Heal] 回血 → {hurt.hp}/{hurt.maxHp}");
        Destroy(gameObject);
    }
}
