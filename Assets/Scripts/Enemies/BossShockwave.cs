// ============================================================
//  BossShockwave.cs —— 落地冲击波：一个扩散淡出的圆环
//  运行时自建精灵，不需要美术资源。
// ============================================================
using UnityEngine;

public class BossShockwave : MonoBehaviour
{
    public float duration = 0.45f;
    public float startScale = 0.6f;
    public float endScale = 6f;
    public Color tint = new Color(0.85f, 0.75f, 0.6f, 0.85f);

    SpriteRenderer sr;
    float t;

    public static void Spawn(Vector3 pos, Color color, float endScale)
    {
        var go = new GameObject("BossShockwave");
        go.transform.position = pos;
        var w = go.AddComponent<BossShockwave>();
        w.tint = color;
        w.endScale = endScale;
    }

    void Awake()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = MakeRingSprite();
        sr.sortingOrder = 60;
        sr.color = tint;
        transform.localScale = Vector3.one * startScale;
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / duration);
        transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, k);
        var c = tint;
        c.a = tint.a * (1f - k) * (1f - k);
        sr.color = c;
        if (k >= 1f) Destroy(gameObject);
    }

    /// <summary>画一个空心圆环（64×64）。</summary>
    static Sprite MakeRingSprite()
    {
        const int S = 64;
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        var px = new Color[S * S];
        float c = (S - 1) * 0.5f;
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;   // 0..1
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.82f) / 0.16f);
                px[y * S + x] = new Color(1f, 1f, 1f, a);
            }
        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, S, S), new Vector2(0.5f, 0.5f), 32f);
    }
}
