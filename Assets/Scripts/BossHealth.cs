using System;
using UnityEngine;

/// <summary>
/// Boss 血量。比 IDamageable 多一个最大血量和一个"已击败"事件，
/// 方便 Boss 血条和场地逻辑挂钩。玩家的攻击会通过 IDamageable 打进来。
/// </summary>
public class BossHealth : MonoBehaviour, IDamageable, IHitFeedback
{
    public string displayName = "巨 偶";
    public int maxHp = 60;
    public int hp = 60;

    [Header("受击反馈")]
    public float stunTime = 0.12f;
    public Color flashColor = Color.white;
    public float flashTime = 0.10f;

    public event Action OnDefeated;

    SpriteRenderer[] rends;
    float flash;
    bool dead;

    void Awake()
    {
        rends = GetComponentsInChildren<SpriteRenderer>(true);
        if (hp <= 0) hp = maxHp;
    }

    public void OnHitFeedback(Vector2 fromPosition)
    {
        if (dead) return;
        flash = flashTime;
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (dead) return;
        hp = Mathf.Max(0, hp - amount);
        flash = flashTime;

        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.06f, 0.10f);

        if (hp == 0)
        {
            dead = true;
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;
            OnDefeated?.Invoke();
        }
    }

    void Update()
    {
        if (flash > 0f)
        {
            flash -= Time.deltaTime;
            SetTint(flash > 0f ? flashColor : Color.white);
        }
    }

    void SetTint(Color c)
    {
        if (rends == null) return;
        foreach (var r in rends) if (r != null) r.color = c;
    }
}
