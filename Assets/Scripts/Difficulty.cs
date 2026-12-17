using UnityEngine;

/// <summary>难度：简单（死亡后回当前房间）/ 困难（死亡后从头开始）。存 PlayerPrefs。</summary>
public static class Difficulty
{
    public static bool Hard => PlayerPrefs.GetInt("ec_hard", 0) == 1;

    public static void Set(bool hard)
    {
        PlayerPrefs.SetInt("ec_hard", hard ? 1 : 0);
        PlayerPrefs.Save();
    }
}
