using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家的音符弹：直线飞行，每帧用 OverlapCircle 找目标。
/// 不用 OnTriggerEnter2D —— 那个需要至少一方有刚体，
/// 而 BossPaper 预制体没有 Rigidbody2D，会完全收不到伤害。
/// </summary>
public class NoteShot : MonoBehaviour
{
    public float hitRadius = 0.28f;

    float vx;
    float damage;
    float life;
    Transform owner;
    bool done;

    // 小数伤害累计：远程伤害 0.5 时，每 2 次命中合计 1 点
    static readonly Dictionary<int, float> frac = new Dictionary<int, float>();

    public void Init(float velocityX, float dmg, float lifetime, Transform ownerT)
    {
        vx = velocityX;
        damage = dmg;
        life = lifetime;
        owner = ownerT;
    }

    /// <summary>按目标累计小数伤害：凑够 1 点才 Apply(whole)。返回这次有没有真的扣血。</summary>
    static bool Deal(int id, float amount, Action<int> apply)
    {
        if (amount >= 1f) { apply(Mathf.RoundToInt(amount)); return true; }
        float v = amount + (frac.TryGetValue(id, out float old) ? old : 0f);
        int whole = Mathf.FloorToInt(v);
        frac[id] = v - whole;
        if (whole > 0) { apply(whole); return true; }
        return false;
    }

    void Update()
    {
        if (done) return;

        transform.position += new Vector3(vx * Time.deltaTime, 0f, 0f);

        // 命中检测（不依赖刚体）
        var hits = Physics2D.OverlapCircleAll(transform.position, hitRadius);
        foreach (var h in hits)
        {
            if (h == null) continue;
            if (owner != null && (h.transform == owner || h.transform.IsChildOf(owner))) continue;

            var d = h.GetComponentInParent<IDamageable>();
            if (d != null && !(d is PlayerHurt))
            {
                done = true;
                var comp = d as Component;
                int id = comp != null ? comp.GetInstanceID() : d.GetHashCode();
                bool hurtNow;
                if (DevMode.On)
                {
                    DevMode.Hit(d, Mathf.CeilToInt(damage), transform.position);
                    hurtNow = true;
                }
                else
                {
                    hurtNow = Deal(id, damage, n => d.TakeDamage(n, transform.position));
                    if (!hurtNow) { var fb = d as IHitFeedback; if (fb != null) fb.OnHitFeedback(transform.position); }   // 小数没凑满 1 点：只播受击表现
                }
                if (hurtNow && CameraShake.Instance != null) CameraShake.Instance.Shake(0.05f, 0.10f);
                Destroy(gameObject);
                return;
            }

            // 兜底：没实现接口的纸人观众
            var pa = h.GetComponentInParent<PaperAudience>();
            if (pa != null)
            {
                done = true;
                bool hurtNow;
                if (DevMode.On)
                {
                    DevMode.Hit(pa, Mathf.CeilToInt(damage), transform.position);
                    hurtNow = true;
                }
                else
                {
                    hurtNow = Deal(pa.GetInstanceID(), damage, n => pa.TakeDamage(n, transform.position));
                    if (!hurtNow) pa.OnHitFeedback(transform.position);   // 纸人没实现 IDamageable，直接调
                }
                if (hurtNow && CameraShake.Instance != null) CameraShake.Instance.Shake(0.05f, 0.10f);
                Destroy(gameObject);
                return;
            }
        }

        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }
}
