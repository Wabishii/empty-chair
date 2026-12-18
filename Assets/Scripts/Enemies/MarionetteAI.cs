// ============================================================
//  MarionetteAI.cs —— 提线木偶的敌人行为
//  挂在 Marionette 根节点上（需要 MarionetteAnimator）
//
//  行为：
//    · 看到玩家（前方/后方都行，它会转身）→ 走过去
//    · 进入攻击距离 → 抬手 → 劈 → 命中判定 → 收招
//    · 被打 → 闪红 + 击退 + 硬直
//    · 血量归零 → 断线瘫倒 → 3 秒后消失
// ============================================================
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(MarionetteAnimator))]
public class MarionetteAI : MonoBehaviour, IDamageable, IHitFeedback
{
    [Header("感知")]
    public float detectRange = 9f;      // 多近开始追
    public float attackRange = 1.8f;    // 多近开始打
    public float sameHeight = 2.5f;     // 高度差超过这个就不理

    [Header("移动")]
    public float moveSpeed = 2.2f;      // 走路速度（比玩家慢，能甩掉）
    public float gravity = 22f;

    [Header("攻击")]
    public float cooldown = 1.7f;       // 两次攻击的间隔
    public int damage = 1;
    public float hitRadius = 1.0f;      // 命中判定半径
    public float hitForward = 1.0f;     // 判定圆心在身前多远

    [Header("受击")]
    public int hp = 7;
    public float stunTime = 0.3f;
    public float knockback = 5f;
    public float flashTime = 0.12f;

    [Header("调试")]
    public bool drawGizmos = true;

    public MarionetteAnimator anim;
    Transform player;
    Rigidbody2D body;
    Collider2D col;
    SpriteRenderer[] rends;

    int facing = 1;
    float vy;
    float cd;
    float stun;
    float flash;
    float hitAt = -1f;          // 该出判定的时间点（-1 = 没有待判定的攻击）
    bool dead;

    void Awake()
    {
        anim = GetComponent<MarionetteAnimator>();
        body = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        rends = GetComponentsInChildren<SpriteRenderer>(true);
        if (hp <= 0) hp = 4;

        // 接触伤害箱：玩家撞到木偶就受伤、被弹开
        ContactDamage.Ensure(gameObject, 1, 0.8f);
    }

    void Update()
    {
        if (dead) return;

        cd -= Time.deltaTime;
        stun -= Time.deltaTime;
        ApplyGravity();
        if (flash > 0f)
        {
            flash -= Time.deltaTime;
            if (flash <= 0f) SetTint(Color.white);
        }

        if (player == null) { player = FindPlayer(); if (player == null) return; }

        float dx = player.position.x - transform.position.x;
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        float dist = Mathf.Abs(dx);

        // 朝向：硬直 / 出招 / 看不见的时候也要面向玩家
        // （以前这三处会提前 return，玩家绕到另一边继续打时它就一直保持旧朝向）
        if (dist > 0.05f && dist <= detectRange && dx * facing < 0f) Face(-facing);

        // 待判定的攻击到点了
        if (hitAt > 0f && Time.time >= hitAt)
        {
            hitAt = -1f;
            DoHit();
        }

        // 硬直：不动不打
        if (stun > 0f) { anim.walkSpeed01 = 0f; return; }

        // 出招中：站定，不追
        if (anim.IsAttacking) { anim.walkSpeed01 = 0f; return; }

        bool inSight = dist <= detectRange && dy <= sameHeight;

        if (!inSight) { anim.walkSpeed01 = 0f; return; }

        if (dist > attackRange)
        {
            // 追
            anim.walkSpeed01 = 1f;
            Move(Mathf.Sign(dx));
        }
        else
        {
            anim.walkSpeed01 = 0f;
            if (cd <= 0f) StartAttack();
        }
    }

    void StartAttack()
    {
        cd = cooldown;
        Sfx.PlayESwing();
        anim.PlayAttack();
        // 命中时刻 = 抬手 + 停顿（和 MarionetteAnimator 的节奏一致）
        hitAt = Time.time + anim.windup + anim.hold;
    }

    void DoHit()
    {
        Vector2 center = (Vector2)transform.position + new Vector2(facing * hitForward, 0.9f);
        var hits = Physics2D.OverlapCircleAll(center, hitRadius);
        bool hitAny = false;
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger) continue;
            if (h.transform == transform || h.transform.IsChildOf(transform)) continue;
            // 只伤玩家：木偶的刀只打玩家，不误伤别的怪
            var hurt = h.GetComponentInParent<PlayerHurt>();
            if (hurt != null && !hitAny)
            {
                hurt.TakeDamage(damage, transform.position);
                hitAny = true;
            }
        }
    }

    void Move(float dir)
    {
        // 前面有墙 / 前面是悬崖 → 停下
        if (WallAhead(dir)) { anim.walkSpeed01 = 0f; return; }
        transform.position += Vector3.right * dir * moveSpeed * Time.deltaTime;
        SnapToGround();
    }

    bool WallAhead(float dir)
    {
        var hits = Physics2D.RaycastAll(transform.position + Vector3.up * 1.0f, Vector3.right * dir, 0.55f);
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.CompareTag("Player")) continue;
            return true;
        }
        return false;
    }

    bool GroundBelow(out RaycastHit2D hit)
    {
        var hits = Physics2D.RaycastAll(transform.position + Vector3.up * 0.15f, Vector2.down, 0.6f);
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            hit = h; return true;
        }
        hit = default; return false;
    }

    void SnapToGround()
    {
        if (GroundBelow(out var hit))
        {
            var p = transform.position;
            p.y = hit.point.y;
            transform.position = p;
            vy = 0f;
        }
    }

    /// <summary>没有地面就往下掉，落地就贴住——不然走下平台会悬空。</summary>
    void ApplyGravity()
    {
        if (GroundBelow(out var hit))
        {
            var p = transform.position;
            p.y = hit.point.y;
            transform.position = p;
            vy = 0f;
        }
        else
        {
            vy -= gravity * Time.deltaTime;
            transform.position += Vector3.up * vy * Time.deltaTime;
        }
    }

    void Face(int dir)
    {
        facing = dir >= 0 ? 1 : -1;
        var s = transform.localScale;
        s.x = Mathf.Abs(s.x) * facing;
        transform.localScale = s;
    }

    // ---------------- 受伤 ----------------
    /// <summary>远程小数命中没扣血时：仍然闪红受击。</summary>
    public void OnHitFeedback(Vector2 fromPosition)
    {
        if (dead) return;
        flash = flashTime;
        SetTint(new Color(1f, 0.45f, 0.45f));
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (dead) return;
        hp -= amount;
        flash = flashTime;
        SetTint(new Color(1f, 0.45f, 0.45f));

        // 击退方向：远离攻击者
        float dir = Mathf.Sign(transform.position.x - fromPosition.x);
        if (dir == 0f) dir = -facing;
        transform.position += Vector3.right * dir * knockback * 0.08f;
        stun = stunTime;
        anim.walkSpeed01 = 0f;

        if (hp <= 0) Die();
    }

    void Die()
    {
        dead = true;
        hp = 0;
        Sfx.PlayEDie();
        if (col != null) col.enabled = false;
        anim.Collapse();
        StartCoroutine(DeathRoutine());
    }

    // 死亡演出：断线瘫倒 0.55s → 六个肢体散架飞落 → 停一会儿淡出
    IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(anim != null ? anim.collapseTime : 0.55f);

        float gy = transform.position.y;
        var srs = GetComponentsInChildren<SpriteRenderer>(true);
        foreach (var sr0 in srs)
        {
            if (sr0 == null || sr0.sprite == null || !sr0.enabled) continue;
            var go = new GameObject("marionette_piece");
            go.transform.position = sr0.transform.position;
            go.transform.rotation = sr0.transform.rotation;
            go.transform.localScale = sr0.transform.lossyScale;
            var psr = go.AddComponent<SpriteRenderer>();
            psr.sprite = sr0.sprite;
            psr.color = sr0.color;
            psr.sortingOrder = sr0.sortingOrder;
            var piece = go.AddComponent<MarionetteDeathPiece>();
            float dir = Random.value < 0.5f ? -1f : 1f;
            piece.Init(gy, new Vector2(dir * Random.Range(0.6f, 2.6f), Random.Range(1.5f, 4.5f)), Random.Range(-420f, 420f));
        }

        Destroy(gameObject, 0.05f);
    }

    void SetTint(Color c)
    {
        if (rends == null) return;
        for (int i = 0; i < rends.Length; i++)
            if (rends[i] != null) rends[i].color = c;
    }

    // ---------------- 找玩家 ----------------
    Transform FindPlayer()
    {
        var byTag = GameObject.FindWithTag("Player");
        if (byTag != null) return byTag.transform;

        var pc = FindObjectOfType<PlayerController>();
        if (pc != null) return pc.transform;

        for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
            if (!sc.isLoaded) continue;
            foreach (var go in sc.GetRootGameObjects())
            {
                var p = go.GetComponentInChildren<PlayerController>(true);
                if (p != null) return p.transform;
            }
        }
        return null;
    }

    void OnDrawGizmosSelected()
    {
        if (!drawGizmos) return;
        Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.5f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.right * detectRange);
        Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, attackRange);
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position + new Vector3(facing * hitForward, 0.9f, 0f), hitRadius);
    }
}

