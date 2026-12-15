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
    int damage;
    float life;
    Transform owner;
    bool done;

    public void Init(float velocityX, int dmg, float lifetime, Transform ownerT)
    {
        vx = velocityX;
        damage = dmg;
        life = lifetime;
        owner = ownerT;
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
                d.TakeDamage(damage, transform.position);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.05f, 0.10f);
                Destroy(gameObject);
                return;
            }

            // 兜底：没实现接口的纸人观众
            var pa = h.GetComponentInParent<PaperAudience>();
            if (pa != null)
            {
                done = true;
                pa.TakeDamage(damage, transform.position);
                if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.05f, 0.10f);
                Destroy(gameObject);
                return;
            }
        }

        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }
}
