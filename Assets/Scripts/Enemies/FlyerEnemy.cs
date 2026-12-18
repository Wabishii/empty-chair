using UnityEngine;

/// <summary>
/// 飞行弹幕小怪「纸蛾」：飘在空中，朝玩家方向放扇形直线弹幕（无重力）。
/// 实现 IDamageable，近战/音符弹都能打它。
/// </summary>
public class FlyerEnemy : MonoBehaviour, IDamageable, IHitFeedback
{
    [Header("移动")]
    public float moveSpeed = 1.3f;
    public float keepRange = 4.2f;        // 离玩家保持这个距离左右
    public float hoverAmp = 0.28f;
    public float hoverSpeed = 2.2f;

    [Header("弹幕")]
    public float fireInterval = 2.3f;
    public float firstDelay = 1.0f;
    public int bulletCount = 1;
    public float bulletSpread = 48f;      // 扇形总角度
    public float bulletSpeed = 6.2f;
    public int bulletDamage = 1;
    public Sprite bulletSprite;

    [Header("受击")]
    public int hp = 4;
    public float flashTime = 0.1f;
    public float knockback = 2f;

    SpriteRenderer sr;
    Transform player;
    Vector3 basePos;
    float t, fireT, flash;
    bool dead;

    void Awake()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        basePos = transform.position;
        fireT = firstDelay;

        // 接触伤害箱：玩家撞到纸蛾就受伤、被弹开
        ContactDamage.Ensure(gameObject, 1, 0.8f);
    }

    void Update()
    {
        if (dead) return;

        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
        }

        t += Time.deltaTime;
        float dx = player != null ? player.position.x - transform.position.x : 0f;

        // 缓慢朝玩家靠近 / 后撤，保持在 keepRange 附近
        if (player != null)
        {
            float adx = Mathf.Abs(dx);
            if (adx > keepRange + 1.0f)
                transform.position += Vector3.right * Mathf.Sign(dx) * moveSpeed * Time.deltaTime;
            else if (adx < keepRange - 1.0f)
                transform.position -= Vector3.right * Mathf.Sign(dx) * moveSpeed * 0.6f * Time.deltaTime;

            if (sr != null) sr.flipX = dx < 0f;
        }

        // 上下飘
        var pos = transform.position;
        pos.y = basePos.y + Mathf.Sin(t * hoverSpeed) * hoverAmp;
        transform.position = pos;

        if (flash > 0f)
        {
            flash -= Time.deltaTime;
            if (flash <= 0f && sr != null) sr.color = Color.white;
        }

        // 弹幕
        fireT -= Time.deltaTime;
        if (fireT <= 0f && player != null) Fire();
    }

    void Fire()
    {
        fireT = Mathf.Max(0.3f, fireInterval);
        Vector3 origin = transform.position + Vector3.up * 0.1f;
        Vector2 aim = ((Vector2)player.position + Vector2.up * 1.0f - (Vector2)origin).normalized;

        Sfx.PlayEShot();
        int n = Mathf.Max(1, bulletCount);
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0f : Mathf.Lerp(-bulletSpread * 0.5f, bulletSpread * 0.5f, i / (float)(n - 1));
            Vector3 d3 = Quaternion.Euler(0f, 0f, a) * new Vector3(aim.x, aim.y, 0f);
            PaperNote.Spawn(origin, new Vector2(d3.x, d3.y).normalized * bulletSpeed, 0f, bulletDamage,
                            bulletSprite, transform, 1.15f);
        }
    }

    /// <summary>远程小数命中没扣血时：仍然闪红受击。</summary>
    public void OnHitFeedback(Vector2 fromPosition)
    {
        if (dead) return;
        flash = flashTime;
        if (sr != null) sr.color = new Color(1f, 0.55f, 0.55f);
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (dead) return;
        hp -= amount;
        flash = flashTime;
        if (sr != null) sr.color = new Color(1f, 0.55f, 0.55f);

        float dir = Mathf.Sign(transform.position.x - fromPosition.x);
        transform.position += Vector3.right * dir * knockback * 0.25f;

        if (hp <= 0)
        {
            dead = true;
            Sfx.PlayEDie();
            float gy = transform.position.y;
            var hit = Physics2D.Raycast(transform.position, Vector2.down, 30f);
            if (hit.collider != null && !hit.collider.isTrigger) gy = hit.point.y;
            EnemyDeathBody.Spawn(sr, gy, Random.value < 0.5f ? 1f : -1f, -1);
            Destroy(gameObject);
        }
    }
}
