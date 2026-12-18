using UnityEngine;

/// <summary>
/// 药瓶库存：拾取药瓶存起来（最多 3 个），按 H 喝一瓶回复 3 点血。
/// 存 PlayerPrefs（ec_potions），跨场景保留；新游戏清档。
/// </summary>
public static class Potions
{
    public const int Max = 3;
    public const int HealAmount = 3;
    const string Key = "ec_potions";

    public static int Count
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(Key, 0), 0, Max); }
    }

    /// <summary>拾取药瓶：满 3 个时返回 false（地上留着）。</summary>
    public static bool Add()
    {
        int c = Count;
        if (c >= Max) return false;
        PlayerPrefs.SetInt(Key, c + 1);
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>喝一瓶：没药 / 满血 / 已死 返回 false。</summary>
    public static bool Use(PlayerHurt hurt)
    {
        if (hurt == null || hurt.IsDeadOrDying) return false;
        if (Count <= 0) return false;
        if (hurt.hp >= hurt.maxHp) return false;

        hurt.hp = Mathf.Min(hurt.maxHp, hurt.hp + HealAmount);
        PlayerPrefs.SetInt(Key, Count - 1);
        PlayerPrefs.Save();
        Debug.Log($"[Potion] 喝药 → {hurt.hp}/{hurt.maxHp}，剩余 {Count}");
        return true;
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
