using UnityEngine;

/// <summary>
/// Boss 出招预警：头顶弹出一个闪烁的黄色「!」，提示马上要喷射纸屑。
/// 纯代码生成贴图，不需要美术资源。
/// </summary>
public class BossAttackWarning : MonoBehaviour
{
    float t;
    float life = 0.45f;
    SpriteRenderer sr;
    Vector3 basePos;

    public static void Spawn(Vector3 pos, float duration)
    {
        var go = new GameObject("BossAttackWarning");
        go.transform.position = pos;
        var w = go.AddComponent<BossAttackWarning>();
        w.life = Mathf.Max(0.05f, duration);
    }

    void Awake()
    {
        basePos = transform.position;
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = MakeSprite();
        sr.sortingOrder = 70;                 // 高于 Boss 本体(40)和玩家(24~29)
        sr.color = new Color(1f, 0.86f, 0.25f, 1f);
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / life);
        // 大小呼吸 + 轻微上下抖
        transform.localScale = Vector3.one * (0.85f + 0.25f * Mathf.Sin(k * Mathf.PI));
        transform.position = basePos + Vector3.up * (0.15f * Mathf.Sin(t * 30f));
        if (sr != null)
        {
            var c = new Color(1f, 0.86f, 0.25f, 1f);
            if (t > 0.8f * life) c.a = Mathf.Clamp01(1f - (t - 0.8f * life) / (0.2f * life));
            sr.color = c;
        }
        if (t >= life) Destroy(gameObject);
    }

    static Sprite MakeSprite()
    {
        const int W = 48, H = 96;
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        var px = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float halfW = 9f - (y > 84 ? (y - 84) * 0.45f : 0f);
                bool bar = y >= 34 && y <= 92 && Mathf.Abs(x - W * 0.5f) <= halfW;
                float dx = x - W * 0.5f, dy = y - 14f;
                bool dot = dx * dx + dy * dy <= 8f * 8f;
                px[y * W + x] = (bar || dot) ? Color.white : new Color(0f, 0f, 0f, 0f);
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), 32f);
    }
}
