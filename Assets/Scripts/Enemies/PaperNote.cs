using UnityEngine;

/// <summary>
/// 节目单：纸人扔出来的抛物线投掷物。
/// 落地后停留几秒再消失；碰到玩家造成伤害并消失。
/// 不需要预制体——Spawn() 会自己造一个白纸片。
/// </summary>
public class PaperNote : MonoBehaviour
{
    public int damage = 1;
    public float gravity = 18f;
    public float lifeAfterLand = 3f;
    public float hitRadius = 0.4f;

    Vector2 vel;
    Transform owner;
    bool landed;
    float timer;
    SpriteRenderer sr;
    static Sprite _paperSprite;

    /// <summary>生成一张节目单</summary>
    public static PaperNote Spawn(Vector3 pos, Vector2 velocity, float gravity, int damage, Sprite sprite = null, Transform ignore = null, float sizeMul = 1f)
    {
        var go = new GameObject("PaperNote");
        go.transform.position = pos;

        var srr = go.AddComponent<SpriteRenderer>();
        if (sprite != null)
        {
            // 用美术给的节目单贴图，按宽度缩到 0.6 世界单位
            srr.sprite = sprite;
            float sw = sprite.bounds.size.x;
            go.transform.localScale = Vector3.one * (sw > 0.001f ? 0.6f / sw : 0.5f) * sizeMul;
        }
        else
        {
            // 没配图就用程序生成的白纸片
            srr.sprite = PaperSprite();
            go.transform.localScale = new Vector3(0.55f, 0.4f, 1f) * sizeMul;
        }
        srr.color = Color.white;
        srr.sortingOrder = 36;    // 高于前景幕布(35)，弹幕不再被遮挡（16）

        var note = go.AddComponent<PaperNote>();
        note.vel = velocity;
        note.gravity = gravity;
        note.damage = damage;
        note.hitRadius = 0.4f * Mathf.Clamp(sizeMul, 1f, 1.6f);
        note.owner = ignore;
        return note;
    }

    static Sprite PaperSprite()
    {
        if (_paperSprite != null) return _paperSprite;
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        _paperSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        _paperSprite.hideFlags = HideFlags.HideAndDontSave;
        return _paperSprite;
    }

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    void Update()
    {
        timer += Time.deltaTime;

        // 无重力直线弹：飞太久就消失（防止飞穿整个关卡）
        if (gravity <= 0.01f && timer > 4f) { Destroy(gameObject); return; }

        if (!landed)
        {
            vel.y -= gravity * Time.deltaTime;
            transform.position += (Vector3)(vel * Time.deltaTime);
            transform.Rotate(0f, 0f, -420f * Time.deltaTime);

            // 命中：用 OverlapCircleAll 逐个看，不能用 OverlapCircle
            // —— OverlapCircle 只返回"碰到的第一个"，经常是我方 Trigger 或地面，永远轮不到玩家。
            // 这里直接找实现了 IDamageable 的物体，不依赖标签，也不在乎碰撞体挂在哪一层。
            var hits = Physics2D.OverlapCircleAll(transform.position, hitRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h == null) continue;

                if (owner != null && h.transform.IsChildOf(owner)) continue;   // 不砸自己
                // 只伤玩家：怪物之间不互相伤害
                var hurt = h.GetComponentInParent<PlayerHurt>();
                if (hurt == null) continue;

                hurt.TakeDamage(damage, transform.position);
                Destroy(gameObject);
                return;
            }

            // 碰到任何实体（地面 / 墙 / 障碍 / 玩家）都立刻消失；不在落地后停留
            if (HitSolid()) { Destroy(gameObject); return; }
        }
        else
        {
            // 落地后淡出
            float a = 1f - Mathf.Clamp01(timer / lifeAfterLand);
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, a);
            if (timer >= lifeAfterLand) Destroy(gameObject);
        }

        // 飞出画面外就销毁
        if (Mathf.Abs(transform.position.x) > 500f || transform.position.y < -50f) Destroy(gameObject);
    }

    /// <summary>碰到实体（非 Trigger、非玩家、非发射者）就返回 true —— 弹幕立刻消失。</summary>
    bool HitSolid()
    {
        var hits = Physics2D.OverlapCircleAll(transform.position, hitRadius);
        for (int i = 0; i < hits.Length; i++)
        {
            var c = hits[i];
            if (c == null || c.isTrigger) continue;
            if (c.CompareTag("Player")) continue;
            if (c.GetComponentInParent<PlayerHurt>() != null) continue;   // 玩家走上面的伤害分支
            if (owner != null && c.transform.IsChildOf(owner)) continue;
            return true;
        }
        return false;
    }

    bool Grounded()
    {
        var hits = Physics2D.RaycastAll(transform.position, Vector2.down, 0.3f);
        for (int i = 0; i < hits.Length; i++)
        {
            var c = hits[i].collider;
            if (c == null) continue;
            if (c.isTrigger) continue;              // 跳过所有触发器（纸人自己、机关区）
            if (c.CompareTag("Player")) continue;   // 跳过玩家
            if (owner != null && c.transform.IsChildOf(owner)) continue;   // 跳过发射者自己
            return true;
        }
        return false;
    }
}

/// <summary>死亡时散落的纸片，纯程序化，不占美术。</summary>
public class PaperScrap : MonoBehaviour
{
    public Vector2 velocity;
    public float spin;
    float life = 2.2f;
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        life -= Time.deltaTime;
        velocity.y -= 22f * Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, spin * Time.deltaTime);

        if (life < 0.6f && sr != null)
            sr.color = new Color(sr.color.r, sr.color.g, sr.color.b, Mathf.Clamp01(life / 0.6f));

        if (life <= 0f) Destroy(gameObject);
    }
}

