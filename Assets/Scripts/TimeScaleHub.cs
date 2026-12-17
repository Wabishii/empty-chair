using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 统一时间倍率：模态界面（暂停/三选一/选项）与顿帧（命中/转阶段）分别登记请求，
/// 最后结果 = 有模态 → 0；否则有顿帧 → 取最小慢速；否则 1。谁结束只释放自己的请求。
/// </summary>
public static class TimeScaleHub
{
    static int modal;
    static readonly List<float> slows = new List<float>();

    public static bool IsModal => modal > 0;
    public static bool IsPaused => modal > 0;

    public static void PushModal()
    {
        modal++;
        Refresh();
    }

    public static void PopModal()
    {
        modal = Mathf.Max(0, modal - 1);
        Refresh();
    }

    public static void PushSlow(float scale)
    {
        slows.Add(scale);
        Refresh();
    }

    public static void PopSlow(float scale)
    {
        slows.Remove(scale);
        Refresh();
    }

    public static void ResetAll()
    {
        modal = 0;
        slows.Clear();
        Time.timeScale = 1f;
    }

    static void Refresh()
    {
        if (modal > 0) { Time.timeScale = 0f; return; }
        if (slows.Count == 0) { Time.timeScale = 1f; return; }
        float s = slows[0];
        for (int i = 1; i < slows.Count; i++) if (slows[i] < s) s = slows[i];
        Time.timeScale = s;
    }
}

/// <summary>切场景时把时间倍率复位（防止上一场景的模态/顿帧残留）。</summary>
public class TimeScaleBoot : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        TimeScaleHub.ResetAll();
        var go = new GameObject("TimeScaleBoot");
        DontDestroyOnLoad(go);
        go.AddComponent<TimeScaleBoot>();
    }

    void OnEnable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnLoaded; }
    void OnDisable() { UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnLoaded; }
    void OnLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) { TimeScaleHub.ResetAll(); }
}
