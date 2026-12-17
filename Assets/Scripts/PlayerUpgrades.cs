using UnityEngine;

/// <summary>
/// 把 Upgrades 里存的强化应用到玩家属性上（挂 Player 根节点）。
/// 记下基础值，ApplyAll() 可以反复调用 —— 三选一选完立刻生效（同场景内）。
/// </summary>
[DefaultExecutionOrder(-20)]
public class PlayerUpgrades : MonoBehaviour
{
    bool inited;
    int baseMelee;
    float baseRanged;
    float baseMeleeCd, baseRangedCd, baseSpeed;
    int baseMaxHp;

    void Start()
    {
        Init();
        ApplyAll();
    }

    void Init()
    {
        if (inited) return;
        inited = true;

        var atk = GetComponent<PlayerAttack>();
        if (atk != null)
        {
            baseMelee = atk.meleeDamage;
            baseRanged = atk.rangedDamage;
            baseMeleeCd = atk.meleeCooldown;
            baseRangedCd = atk.rangedCooldown;
        }

        var pc = GetComponent<PlayerController>();
        if (pc != null) baseSpeed = pc.moveSpeed;

        var hurt = GetComponent<PlayerHurt>();
        if (hurt != null) baseMaxHp = hurt.maxHp;
    }

    /// <summary>按当前 Upgrades 重新计算所有属性（基础值 + 强化）。</summary>
    public void ApplyAll()
    {
        Init();

        var atk = GetComponent<PlayerAttack>();
        if (atk != null)
        {
            atk.meleeDamage = baseMelee + Upgrades.Count("blade") / 3;      // 3 层 +1（近战成长再降）
            atk.rangedDamage = baseRanged + 0.2f * Upgrades.Count("string");   // 强音：每层只 +0.2（原 +1/2层）
            float cd = Mathf.Clamp(1f - 0.05f * Upgrades.Count("haste"), 0.5f, 1f);
            atk.meleeCooldown = baseMeleeCd * cd;
            atk.rangedCooldown = baseRangedCd * cd;
        }

        var pc = GetComponent<PlayerController>();
        if (pc != null)
            pc.moveSpeed = baseSpeed * (1f + 0.06f * Upgrades.Count("boot"));

        var hurt = GetComponent<PlayerHurt>();
        if (hurt != null)
        {
            int newMax = baseMaxHp + Upgrades.Count("lamp") / 2;
            int diff = newMax - hurt.maxHp;
            hurt.maxHp = newMax;
            if (diff > 0) hurt.hp = Mathf.Min(hurt.maxHp, hurt.hp + diff);   // 加了上限顺带回一点血
            else hurt.hp = Mathf.Min(hurt.hp, hurt.maxHp);
        }
    }
}
