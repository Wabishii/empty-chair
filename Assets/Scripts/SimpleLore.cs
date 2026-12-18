using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 无场景依赖的叙事文字面板（和 LorePopup 一个样子）。
/// 给 BossArena / 结局场景这类没有 LorePopup 的场景用。
/// </summary>
public static class SimpleLore
{
    public static SimpleLoreRunner Current;
    public static bool IsShowing => Current != null;

    public static void Show(string title, string[] lines, float hold = 4.5f)
    {
        if (Current != null) { Object.Destroy(Current.gameObject); Current = null; }   // 旧面板立刻换掉，避免多页叠字
        var go = new GameObject("SimpleLoreCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 995;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        var cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;

        var panel = new GameObject("Panel");
        panel.transform.SetParent(go.transform, false);
        var prt = panel.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.08f, 0.10f);
        prt.anchorMax = new Vector2(0.92f, 0.38f);
        prt.offsetMin = Vector2.zero;
        prt.offsetMax = Vector2.zero;
        var pimg = panel.AddComponent<Image>();
        pimg.color = new Color(0.04f, 0.05f, 0.07f, 0.88f);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var tgo = new GameObject("Title");
        tgo.transform.SetParent(panel.transform, false);
        var trt = tgo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.03f, 0.70f);
        trt.anchorMax = new Vector2(0.97f, 0.94f);
        trt.offsetMin = Vector2.zero;
        trt.offsetMax = Vector2.zero;
        var tt = tgo.AddComponent<Text>();
        tt.font = font; tt.fontSize = 34; tt.fontStyle = FontStyle.Bold;
        tt.color = new Color(1.00f, 0.90f, 0.66f);
        tt.alignment = TextAnchor.MiddleLeft;
        tt.text = title ?? "";
        tt.raycastTarget = false;

        var bgo = new GameObject("Body");
        bgo.transform.SetParent(panel.transform, false);
        var brt = bgo.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.03f, 0.08f);
        brt.anchorMax = new Vector2(0.97f, 0.68f);
        brt.offsetMin = Vector2.zero;
        brt.offsetMax = Vector2.zero;
        var bt = bgo.AddComponent<Text>();
        bt.font = font; bt.fontSize = 28;
        bt.color = new Color(0.98f, 0.95f, 0.90f);
        bt.alignment = TextAnchor.UpperLeft;
        bt.horizontalOverflow = HorizontalWrapMode.Wrap;
        bt.text = lines == null ? "" : string.Join("\n", lines);
        bt.raycastTarget = false;

        var runner = go.AddComponent<SimpleLoreRunner>();
        runner.cg = cg;
        runner.hold = hold;
        Current = runner;
    }
}

public class SimpleLoreRunner : MonoBehaviour
{
    public CanvasGroup cg;
    public float hold = 4.5f;
    float t;

    void OnDestroy() { if (SimpleLore.Current == this) SimpleLore.Current = null; }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        const float fadeIn = 0.25f;
        const float fadeOut = 0.5f;
        float a;
        if (t < fadeIn) a = t / fadeIn;
        else if (t < fadeIn + hold) a = 1f;
        else a = Mathf.Clamp01(1f - (t - fadeIn - hold) / fadeOut);

        if (cg != null) cg.alpha = a;
        if (t >= fadeIn + hold + fadeOut) Destroy(gameObject);
    }
}
