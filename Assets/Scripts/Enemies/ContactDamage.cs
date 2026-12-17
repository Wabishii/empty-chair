using UnityEngine;

/// <summary>
/// 怪物接触伤害箱：玩家的碰撞体一碰到这只怪（Trigger 或实体碰撞都行）就受伤并被弹开。
/// 各个敌人脚本在 Awake 里用 Ensure() 自动挂上；也可以在编辑器里手动加、改数值。
/// 受击与击退走 PlayerHurt.TakeDamage（自带闪红 / 击退 / 受击硬直 / 冲刺无敌）。
/// </summary>
[DisallowMultipleComponent]
public class ContactDamage : MonoBehaviour
{
    public int damage = 1;

    [Tooltip("同一只怪连续命中的间隔（秒）。0 = 每帧都能命中，慎用。")]
    public float hitCooldown = 0.8f;

    [Tooltip("关掉后不再造成接触伤害（死亡 / 转场时用）")]
    public bool active = true;

    float cd;

    /// <summary>
    /// 没有就补一个；已经有就保留编辑器里调好的数值。
    /// </summary>
    public static ContactDamage Ensure(GameObject go, int dmg = 1, float cooldown = 0.8f)
    {
        var c = go.GetComponent<ContactDamage>();
        if (c == null)
        {
            c = go.AddComponent<ContactDamage>();
            c.damage = dmg;
            c.hitCooldown = cooldown;
        }
        return c;
    }

    /// <summary>死亡时调一下：停掉接触伤害。</summary>
    public void Deactivate()
    {
        active = false;
        cd = 0f;
    }

    void Update()
    {
        if (cd > 0f) cd -= Time.deltaTime;
    }

    void OnTriggerEnter2D(Collider2D other) { TryHit(other); }
    void OnTriggerStay2D(Collider2D other) { TryHit(other); }
    void OnCollisionEnter2D(Collision2D c) { TryHit(c.collider); }
    void OnCollisionStay2D(Collision2D c) { TryHit(c.collider); }

    void TryHit(Collider2D other)
    {
        if (!active || cd > 0f || other == null) return;

        var hurt = other.GetComponentInParent<PlayerHurt>();
        if (hurt == null) return;

        int before = hurt.hp;
        hurt.TakeDamage(damage, transform.position);

        // 没掉血 = 玩家在冲刺无敌 / 已经死了 → 给个很短的冷却，别占用完整冷却
        cd = hurt.hp < before ? Mathf.Max(0.05f, hitCooldown) : 0.05f;
    }
}
