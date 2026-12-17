using UnityEngine;

/// <summary>音量设置（主音量 / 音乐 / 音效），存 PlayerPrefs。</summary>
public static class Volumes
{
    public static float Master => PlayerPrefs.GetFloat("vol_master", 1f);
    public static float Music  => PlayerPrefs.GetFloat("vol_music", 0.65f);
    public static float Sfx    => PlayerPrefs.GetFloat("vol_sfx", 0.85f);

    public static void SetMaster(float v) { PlayerPrefs.SetFloat("vol_master", Mathf.Clamp01(v)); PlayerPrefs.Save(); }
    public static void SetMusic(float v)  { PlayerPrefs.SetFloat("vol_music", Mathf.Clamp01(v)); PlayerPrefs.Save(); }
    public static void SetSfx(float v)    { PlayerPrefs.SetFloat("vol_sfx", Mathf.Clamp01(v)); PlayerPrefs.Save(); }
}
