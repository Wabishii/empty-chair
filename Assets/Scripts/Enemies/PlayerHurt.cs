using UnityEngine;

/// <summary>
/// 演示用：让主角能被纸人打到。
/// 挂在带 Player 标签的物体上（PlayerController 的根节点），
/// 受击时把所有子 SpriteRenderer 闪红、并给一个击退。
/// 正式版请换成真正的玩家血量系统，这个只用于验证敌人。
/// </summary>
public class PlayerHurt : MonoBehaviour, IDamageable
{
    public int hp = 5;
    public float knockback = 6f;
    public float flashTime = 0.12f;

    SpriteRenderer[] rends;
    float flash;
    bool wasFlashing;

    void Awake()
    {
        rends = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        hp -= amount;
        flash = flashTime;

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            float dir = Mathf.Sign(transform.position.x - fromPosition.x);
            rb.velocity = new Vector2(dir * knockback, Mathf.Max(rb.velocity.y, 3f));

            // 让 PlayerController 进入受击硬直，否则击退会被它每帧的速度控制抹掉
            var pc = GetComponent<PlayerController>();
            if (pc != null) pc.HurtLock(0.20f);
        }

        Debug.Log("[PlayerHurt] 受到 " + amount + " 点伤害，剩余 " + Mathf.Max(hp, 0));

        // 演示用：不真的死，重置血量
        if (hp <= 0)
        {
            hp = 5;
            Debug.Log("[PlayerHurt] 演示模式：血量已重置");
        }
    }

    void Update()
    {
        if (rends == null || rends.Length == 0) return;

        flash -= Time.deltaTime;
        bool on = flash > 0f;

        // 只在状态切换时改颜色，避免每帧刷材质
        if (on && !wasFlashing) SetTint(new Color(1f, 0.55f, 0.55f, 1f));
        else if (!on && wasFlashing) SetTint(Color.white);

        wasFlashing = on;
    }

    void SetTint(Color c)
    {
        for (int i = 0; i < rends.Length; i++)
            if (rends[i] != null) rends[i].color = c;
    }
}
