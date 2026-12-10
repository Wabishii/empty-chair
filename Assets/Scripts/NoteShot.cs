using UnityEngine;

/// <summary>玩家的音符弹：直线飞行，命中 IDamageable 造成伤害后消失。</summary>
public class NoteShot : MonoBehaviour
{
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
        transform.position += new Vector3(vx * Time.deltaTime, 0f, 0f);
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (done) return;
        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner))) return;

        var d = other.GetComponentInParent<IDamageable>();
        if (d != null && !(d is PlayerHurt))
        {
            done = true;
            d.TakeDamage(damage, transform.position);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.05f, 0.10f);
            Destroy(gameObject);
            return;
        }

        // 兜底：直接找 PaperAudience
        var pa = other.GetComponentInParent<PaperAudience>();
        if (pa != null)
        {
            done = true;
            pa.TakeDamage(damage, transform.position);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.05f, 0.10f);
            Destroy(gameObject);
        }
    }
}
