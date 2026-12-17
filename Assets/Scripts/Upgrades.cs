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
        new Def("blade",  "绷弦", "近战伤害 +1（叠 2 层生效）。"),
        new Def("string", "强音", "远程伤害 +1（叠 2 层生效）。"),
        new Def("lamp",   "返场", "生命上限 +1（叠 2 层生效）。"),
        new Def("boot",   "快步", "移动速度提高 6%。"),
        new Def("haste",  "急板", "攻击冷却缩短 5%。"),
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
