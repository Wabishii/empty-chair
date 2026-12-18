using UnityEngine;

/// <summary>
/// Boss 攻击判定可视化（特效）：
///   Arc   — 挥砍弧光（以命中圆心与半径生成，朝向随 facing）
///   Ring  — 圆形判定范围环（重踏 / 下砸 / 旋风 / 冲击）
///   Streak — 突刺拖尾（长条，随突刺方向与长度）
///   Spin  — 旋风斩（圆环 + 两段旋转弧光）
/// 全部为运行时生成的程序贴图，不依赖美术素材。
/// </summary>
public static class BossAttackFx
{
    static Sprite _ring, _arc, _streak;

    const int N = 128;

    static Sprite RingSprite()
    {
        if (_ring != null) return _ring;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Mathf.Clamp01((r - 0.60f) / 0.14f) * Mathf.Clamp01((1.0f - r) / 0.06f);
                float fill = Mathf.Clamp01((r - 0.10f) / 0.25f) * (1f - Mathf.Clamp01((r - 0.55f) / 0.45f)) * 0.14f;
                float a = Mathf.Max(edge, fill);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.Apply();
        _ring = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        return _ring;
    }

    static Sprite ArcSprite()
    {
        if (_arc != null) return _arc;
        var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                // 朝向 +x 的 110° 扇形弧，两侧渐隐
                float aw = Mathf.Clamp01((56f - Mathf.Abs(ang)) / 18f);
                // 内缘按角度变化，做成月牙
                float inner = 0.50f + 0.20f * Mathf.Abs(ang) / 56f;
                float edge = Mathf.Clamp01((r - inner) / 0.16f) * Mathf.Clamp01((1.0f - r) / 0.08f);
                float a = edge * aw;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.Apply();
        _arc = Sprite.Create(t, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
        return _arc;
    }

    static Sprite StreakSprite()
    {
        if (_streak != null) return _streak;
        int w = 64, h = 8;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w;
                float v = (y + 0.5f) / h * 2f - 1f;
                float along = Mathf.Pow(Mathf.Sin(Mathf.PI * u), 0.7f);  // 两端渐隐
                float across = Mathf.Pow(1f - Mathf.Abs(v), 1.6f);
                float a = along * across;
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        t.Apply();
        _streak = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
        return _streak;
    }

    // ---------------- 对外接口 ----------------
    /// <summary>挥砍弧光：中心 = 判定圆心，半径 = 判定半径，facing=±1 朝左/右。</summary>
    public static void Arc(Vector2 center, float radius, int facing, Color color, float life = 0.22f,
                           float from = 0.80f, float to = 1.05f)
    {
        Spawn(ArcSprite(), center, radius * 2f, color, life, from, to,
              facing >= 0 ? 0f : 180f, 36, 0f, 1f);
    }

    /// <summary>圆形判定环。</summary>
    public static void Ring(Vector2 center, float radius, Color color, float life = 0.28f,
                            float from = 0.72f, float to = 1.02f)
    {
        Spawn(RingSprite(), center, radius * 2f, color, life, from, to, 0f, 35, 0f, 1f);
    }

    /// <summary>突刺拖尾：从起点沿 facing 方向，长 length、厚 thickness。</summary>
    public static void Streak(Vector2 center, int facing, float length, float thickness, Color color,
                              float life = 0.26f)
    {
        // 拖尾贴图是 64×8（PPU=1）→ 精灵宽 64 单位、高 8 单位；传入 width=length/64，aspect=8*thickness/length
        Spawn(StreakSprite(), center, length / 64f, color, life, 1f, 1f,
              facing >= 0 ? 0f : 180f, 34, 0f, 8f * thickness / Mathf.Max(0.01f, length));
    }

    /// <summary>旋风斩：圆环 + 两段旋转弧光。</summary>
    public static void Spin(Vector2 center, float radius, int facing, Color color, float life = 0.55f)
    {
        Ring(center, radius, color, life, 0.9f, 1.0f);
        Spawn(ArcSprite(), center, radius * 2f, color, life, 0.82f, 1.0f, 0f, 36, -900f * (facing >= 0 ? 1f : -1f), 1f);
        Spawn(ArcSprite(), center, radius * 2f, color, life, 0.82f, 1.0f, 180f, 36, -900f * (facing >= 0 ? 1f : -1f), 1f);
    }

    // ---------------- 内部 ----------------
    static void Spawn(Sprite sp, Vector2 pos, float width, Color color, float life,
                      float s0, float s1, float angle, int order, float rotSpeed, float aspect)
    {
        if (sp == null) return;
        var go = new GameObject("BossAttackFx");
        go.transform.position = new Vector3(pos.x, pos.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.color = color;
        sr.sortingOrder = order;

        var fx = go.AddComponent<BossAttackFxItem>();
        fx.sr = sr;
        fx.life = life;
        fx.s0 = s0;
        fx.s1 = s1;
        fx.width = width;
        fx.aspectY = aspect;
        fx.angle0 = angle;
        fx.rotSpeed = rotSpeed;
        fx.color = color;
    }
}

/// <summary>特效生命周期：缩放 + 旋转 + 淡出（不受暂停/时间缩放影响）。</summary>
public class BossAttackFxItem : MonoBehaviour
{
    public SpriteRenderer sr;
    public float life = 0.25f;
    public float s0 = 0.8f, s1 = 1.05f;
    public float width = 2f;
    public float aspectY = 1f;
    public float angle0;
    public float rotSpeed;
    public Color color = Color.white;

    float t;

    void Start()
    {
        Apply(0f);
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (t >= life) { Destroy(gameObject); return; }
        Apply(t / life);
    }

    void Apply(float k)
    {
        float s = Mathf.Lerp(s0, s1, k);
        transform.localScale = new Vector3(width * s, width * s * aspectY, 1f);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle0 + rotSpeed * (k * life));
        if (sr != null)
        {
            var c = color;
            c.a = color.a * Mathf.Pow(1f - k, 1.2f);
            sr.color = c;
        }
    }
}
