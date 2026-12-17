using UnityEngine;

/// <summary>局内强化（三选一奖励）：存在 PlayerPrefs，跨场景生效。</summary>
public static class Upgrades
{
    public struct Def
    {
        public string id, name, desc;
        public Def(string i, string n, string d) { id = i; name = n; desc = d; }
    }

    public static readonly Def[] Pool =
    {
        new Def("blade",  "重弓", "琴弦的近战伤害提高1点。"),
        new Def("string", "强奏", "音符的远程伤害提高1点。"),
        new Def("lamp",   "延音", "生命上限提高1点。"),
        new Def("boot",   "快板", "移动速度提高12%。"),
        new Def("haste",  "安可", "攻击冷却时间缩短10%。"),
    };

    public static int Count(string id) => PlayerPrefs.GetInt("ec_upg_" + id, 0);

    public static void Apply(string id)
    {
        PlayerPrefs.SetInt("ec_upg_" + id, Count(id) + 1);
        PlayerPrefs.Save();
    }

    public static void ClearAll()
    {
        foreach (var d in Pool) PlayerPrefs.DeleteKey("ec_upg_" + d.id);
        PlayerPrefs.Save();
    }

    public static int Total()
    {
        int n = 0;
        foreach (var d in Pool) n += Count(d.id);
        return n;
    }
}
