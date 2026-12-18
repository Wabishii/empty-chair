using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 开发者模式（测试/录屏用）：按 F2 开关「一刀秒」。
/// 开启后：近战 / 远程音符弹命中任何敌人直接击败；Boss 无视阶段锁直接击败。
/// 默认关闭；开关状态记在 PlayerPrefs（ec_dev_onehit）。
/// </summary>
public class DevMode : MonoBehaviour
{
    public static bool On { get; private set; }
    static DevMode inst;

    const string Key = "ec_dev_onehit";

    CanvasGroup cg;
    Text label;
    float flash;
    const float flashTotal = 1.8f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (inst != null) return;
        var go = new GameObject("DevMode");
        DontDestroyOnLoad(go);
        inst = go.AddComponent<DevMode>();
    }

    void Awake()
    {
        if (inst != null && inst != this) { Destroy(gameObject); return; }
        inst = this;
        On = PlayerPrefs.GetInt(Key, 0) == 1;
        BuildUi();
        Refresh();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F2)) Toggle();
        if (flash > 0f)
        {
            flash -= Time.unscaledDeltaTime;
            Refresh();
        }
    }

    public static void Toggle()
    {
        if (inst != null) inst.SetOn(!On);
    }

    void SetOn(bool on)
    {
        On = on;
        PlayerPrefs.SetInt(Key, on ? 1 : 0);
        PlayerPrefs.Save();
        flash = flashTotal;
        Refresh();
    }

    void Refresh()
    {
        if (cg == null) return;
        cg.alpha = (On || flash > 0f) ? 1f : 0f;
        if (label != null)
            label.text = On ? "开发者模式 · 一刀秒（F2 关闭）" : "开发者模式 · 已关闭（F2 开启）";
    }

    void BuildUi()
    {
        var go = new GameObject("DevModeCanvas");
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1200;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        cg = go.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;
        cg.alpha = 0f;

        var tgo = new GameObject("Label");
        tgo.transform.SetParent(go.transform, false);
        var rt = tgo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(680f, 40f);
        rt.anchoredPosition = new Vector2(0f, -84f);
        label = tgo.AddComponent<Text>();
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize = 22;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = new Color(1f, 0.84f, 0.42f, 1f);
        label.raycastTarget = false;
        label.text = "";
        var sh = tgo.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
        sh.effectDistance = new Vector2(1.5f, -1.5f);
    }

    // ---------------- 伤害入口（玩家近战 / 远程都走这里） ----------------
    /// <summary>普通可伤害目标：开发者模式下直接 999999 伤害；Boss 直接 DevKill（无视阶段）。</summary>
    public static void Hit(IDamageable d, int baseDamage, Vector2 from)
    {
        if (d == null) return;
        if (!On) { d.TakeDamage(baseDamage, from); return; }

        var bp = d as BossPaper;
        if (bp != null) { bp.DevKill(); return; }
        var bd = d as BossDuelist;
        if (bd != null) { bd.DevKill(); return; }
        d.TakeDamage(999999, from);
    }

    /// <summary>纸人观众（没实现 IDamageable 的兜底路径）。</summary>
    public static void Hit(PaperAudience pa, int baseDamage, Vector2 from)
    {
        if (pa == null) return;
        pa.TakeDamage(On ? 999999 : baseDamage, from);
    }
}
