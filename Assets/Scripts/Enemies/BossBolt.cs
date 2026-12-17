// ============================================================
//  BossBolt.cs —— 三阶段：胸口舞台灯打出来的光弹
//  朝玩家方向水平飞行，命中造成伤害，撞到东西或超时消失。
//  运行时自建精灵（橙白发光方块），不需要美术资源。
// ============================================================
using UnityEngine;

public class BossBolt : MonoBehaviour
{
    public float speed = 7.5f;
    public float life = 3.5f;
    public int damage = 1;
    public Color tint = new Color(1f, 0.72f, 0.28f, 1f);
    public float size = 0.45f;

    Vector2 dir;
    float t;
    Transform owner;
    SpriteRenderer sr;
    bool hit;

    public static void Spawn(Vector3 pos, Vector2 direction, int damage, Transform ignore = null)
    {
        var go = new GameObject("BossBolt");
        go.transform.position = pos;
        var b = go.AddComponent<BossBolt>();
        b.dir = direction.normalized;
        b.damage = damage;
        b.owner = ignore;
        b.tint = new Color(1f, 0.72f, 0.28f, 1f);
    }

    void Awake()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = MakeSprite();
        sr.sortingOrder = 62;
        sr.color = tint;
        transform.localScale = Vector3.one * size;
    }

    void Update()
    {
        t += Time.deltaTime;
        if (t > life) { Destroy(gameObject); return; }

        transform.position += (Vector3)(dir * speed) * Time.deltaTime;

        // 命中玩家（或任何 IDamageable）
        var hits = Physics2D.OverlapCircleAll(transform.position, size * 0.6f);
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger) continue;
            if (owner != null && h.transform.IsChildOf(owner)) continue;
            if (h.transform.IsChildOf(transform)) continue;
            // 只伤玩家：怪物之间不互相伤害
            var hurt = h.GetComponentInParent<PlayerHurt>();
            if (hurt != null) hurt.TakeDamage(damage, transform.position);
            hit = true;                     // 打中玩家或任何实体都立刻消失
            break;
        }
        if (hit) { Destroy(gameObject); return; }

        // 呼吸式发光
        float glow = 0.75f + 0.25f * Mathf.Sin(Time.time * 30f);
        sr.color = new Color(tint.r, tint.g, tint.b, glow);
    }

    static Sprite MakeSprite()
    {
        const int S = 16;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color[S * S];
        float c = (S - 1) * 0.5f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                float a = Mathf.Clamp01(1f - d);
                px[y * S + x] = new Color(1f, 1f, 1f, a * a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 16f);
    }
}
