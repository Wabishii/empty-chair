using UnityEngine;

/// <summary>把 Upgrades 里存的强化应用到玩家属性上（挂 Player 根节点）。</summary>
[DefaultExecutionOrder(-20)]
public class PlayerUpgrades : MonoBehaviour
{
    void Start()
    {
        var atk = GetComponent<PlayerAttack>();
        if (atk != null)
        {
            atk.meleeDamage += Upgrades.Count("blade");
            atk.rangedDamage += Upgrades.Count("string");

            float cd = Mathf.Clamp(1f - 0.10f * Upgrades.Count("haste"), 0.4f, 1f);
            atk.meleeCooldown *= cd;
            atk.rangedCooldown *= cd;
        }

        var pc = GetComponent<PlayerController>();
        if (pc != null)
            pc.moveSpeed *= 1f + 0.12f * Upgrades.Count("boot");

        var hurt = GetComponent<PlayerHurt>();
        if (hurt != null)
        {
            int bonus = Upgrades.Count("lamp");
            if (bonus > 0)
            {
                hurt.maxHp += bonus;
                hurt.hp = hurt.maxHp;
            }
        }
    }
}
