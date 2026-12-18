using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 极简存档：记录拾取过的物品。用 PlayerPrefs，够用且不依赖文件系统。
/// </summary>
public static class GameState
{
    const string KeyItems = "ec_items";

    static HashSet<string> items;
    static bool loaded;

    public static event System.Action OnChanged;

    static void Load()
    {
        if (loaded) return;
        loaded = true;
        items = new HashSet<string>();
        string raw = PlayerPrefs.GetString(KeyItems, "");
        if (!string.IsNullOrEmpty(raw))
            foreach (var s in raw.Split(','))
                if (!string.IsNullOrEmpty(s)) items.Add(s);
        // 老存档：两件材料齐了但还没合成 → 静默补上成品
        if (items.Contains("neck") && items.Contains("violin_broken") && !items.Contains("violin"))
        {
            items.Add("violin");
            PlayerPrefs.SetString(KeyItems, string.Join(",", items));
            PlayerPrefs.Save();
        }
    }

    public static bool HasItem(string id)
    {
        Load();
        return items.Contains(id);
    }

    public static bool AddItem(string id)
    {
        Load();
        if (!items.Add(id)) return false;
        PlayerPrefs.SetString(KeyItems, string.Join(",", items));
        PlayerPrefs.Save();
        OnChanged?.Invoke();
        return true;
    }

    public static int ItemCount { get { Load(); return items.Count; } }

    public static void ClearAll()
    {
        SkipIntro = false;
        SkipChapter = false;
        Potions.Clear();
        WaveDirector.ClearRewardState();
        loaded = true;
        items = new HashSet<string>();
        PlayerPrefs.DeleteKey(KeyItems);
        Upgrades.ClearAll();
        PlayerPrefs.DeleteKey("ec_boss_cleared");
        ClearProgress();
        PlayerPrefs.Save();
        OnChanged?.Invoke();
    }

    public static System.Collections.Generic.List<string> GetItems()
    {
        Load();
        return new System.Collections.Generic.List<string>(items);
    }

    // ---------------- 进度存档（继续演出用） ----------------
    const string KeyProgScene = "ec_prog_scene";
    const string KeyProgRoom = "ec_prog_room";

    /// <summary>死亡重开/继续演出时，下一次场景加载要落到的房间；-1 = 场景默认出生点。</summary>
    public static int PendingRoom = -1;

    /// <summary>继续演出 / 死亡重开：跳过第一幕开场苏醒动画与独白。</summary>
    public static bool SkipIntro;

    /// <summary>继续演出 / 死亡重开：跳过开场章节卡（ChapterTitle 用过即清）。</summary>
    public static bool SkipChapter;

    public static bool HasProgress => !string.IsNullOrEmpty(PlayerPrefs.GetString(KeyProgScene, ""));

    public static void SaveProgress(string scene, int room)
    {
        PlayerPrefs.SetString(KeyProgScene, scene ?? "");
        PlayerPrefs.SetInt(KeyProgRoom, room);
        PlayerPrefs.Save();
    }

    public static bool GetProgress(out string scene, out int room)
    {
        scene = PlayerPrefs.GetString(KeyProgScene, "");
        room = PlayerPrefs.GetInt(KeyProgRoom, -1);
        return !string.IsNullOrEmpty(scene);
    }

    public static void ClearProgress()
    {
        PlayerPrefs.DeleteKey(KeyProgScene);
        PlayerPrefs.DeleteKey(KeyProgRoom);
        PlayerPrefs.Save();
        PendingRoom = -1;
    }

    /// <summary>调试用：列出已拾取</summary>
    public static string Dump()
    {
        Load();
        return items.Count == 0 ? "（无）" : string.Join("、", items);
    }
}
