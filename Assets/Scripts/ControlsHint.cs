using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 操作说明：进关卡时屏幕底部显示键位提示（几秒后淡出）；
/// 主菜单按 H 可打开完整帮助面板。
/// </summary>
public class ControlsHint : MonoBehaviour
{
    static string K(GameAction a) { return KeyBinds.Name(KeyBinds.Get(a)); }

    /// <summary>进关卡时底部那行提示（跟随改键实时生成）</summary>
    public static string InGameText
    {
        get
        {
            return "移动 " + K(GameAction.Left) + " / " + K(GameAction.Right) +
                   "　　跳跃 · 二段跳 " + K(GameAction.Jump) + "　　闪避 " + K(GameAction.Dash) + "（闪避时无敌）\n" +
                   "近战 " + K(GameAction.Melee) + "　　远程 " + K(GameAction.Ranged) +
                   "　　下穿钢丝 " + K(GameAction.Down) + "+" + K(GameAction.Jump) + "　　喝药 " + K(GameAction.Heal) + "　　暂停 Esc　　对话 " + K(GameAction.Interact);
        }
    }

    /// <summary>主菜单 H 打开的完整帮助（跟随改键实时生成）</summary>
    public static string HelpText
    {
        get
        {
            return "移 动：" + K(GameAction.Left) + " / " + K(GameAction.Right) + "（← / → 也可）\n" +
                   "跳 跃：" + K(GameAction.Jump) + "（可二段跳）\n" +
                   "闪 避：" + K(GameAction.Dash) + "（期间无敌，可穿钢丝）\n" +
                   "近 战：" + K(GameAction.Melee) + "　　远 程：" + K(GameAction.Ranged) + "\n" +
                   "下穿钢丝：" + K(GameAction.Down) + " + " + K(GameAction.Jump) + "（同时按，↓ 也可）　　攀爬：" + K(GameAction.Up) + " / " + K(GameAction.Down) + "\n" +
                   "对 话：" + K(GameAction.Interact) + "（靠近 NPC 时）\n" +
                   "药 瓶：拾取后存起来（最多 3 个）；按 " + K(GameAction.Heal) + " 喝一瓶回复 3 点血\n" +
                   "暂 停：Esc\n" +
                   "三选一：1 / 2 / 3\n" +
                   "改键：主菜单 / 暂停菜单 →「设 置」";
        }
    }

    public float hold = 9f;
    public float fadeOut = 1.2f;

    void Start()
    {
        var go = new GameObject("ControlsHintCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 985;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        var cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 0f;
        cg.blocksRaycasts = false;

        var bg = new GameObject("BG");
        bg.transform.SetParent(go.transform, false);
        var brt = bg.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.06f);
        brt.anchorMax = new Vector2(0.5f, 0.06f);
        brt.sizeDelta = new Vector2(1020f, 96f);
        var bimg = bg.AddComponent<Image>();
        bimg.color = new Color(0.03f, 0.03f, 0.04f, 0.72f);
        bimg.raycastTarget = false;

        var tgo = new GameObject("Text");
        tgo.transform.SetParent(go.transform, false);
        var trt = tgo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0.06f);
        trt.anchorMax = new Vector2(0.5f, 0.06f);
        trt.sizeDelta = new Vector2(1020f, 96f);
        var t = tgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 24;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.93f, 0.89f, 0.80f);
        t.text = InGameText;
        t.raycastTarget = false;

        StartCoroutine(Run(cg, go));
    }

    IEnumerator Run(CanvasGroup cg, GameObject go)
    {
        float t = 0f;
        while (t < 0.4f) { t += Time.unscaledDeltaTime; cg.alpha = Mathf.Clamp01(t / 0.4f); yield return null; }
        yield return new WaitForSecondsRealtime(hold);
        t = 0f;
        while (t < fadeOut) { t += Time.unscaledDeltaTime; cg.alpha = 1f - Mathf.Clamp01(t / fadeOut); yield return null; }
        Destroy(go);
    }

    /// <summary>主菜单：构建「操作说明」面板（按 H 开关）</summary>
    public static GameObject BuildHelpPanel()
    {
        var go = new GameObject("HelpCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1005;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        go.AddComponent<GraphicRaycaster>();

        var bgGo = new GameObject("BG");
        bgGo.transform.SetParent(go.transform, false);
        var bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.025f, 0.03f, 0.94f);
        bgImg.raycastTarget = false;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(go.transform, false);
        var trt = titleGo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0.76f);
        trt.anchorMax = new Vector2(0.5f, 0.76f);
        trt.sizeDelta = new Vector2(900f, 80f);
        var tt = titleGo.AddComponent<Text>();
        tt.font = font; tt.fontSize = 46; tt.fontStyle = FontStyle.Bold;
        tt.alignment = TextAnchor.MiddleCenter;
        tt.color = new Color(0.96f, 0.92f, 0.84f);
        tt.text = "操 作 说 明";
        tt.raycastTarget = false;

        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(go.transform, false);
        var brt = bodyGo.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0.5f, 0.42f);
        brt.anchorMax = new Vector2(0.5f, 0.42f);
        brt.sizeDelta = new Vector2(900f, 420f);
        var bt = bodyGo.AddComponent<Text>();
        bt.font = font; bt.fontSize = 30;
        bt.alignment = TextAnchor.MiddleCenter;
        bt.color = new Color(0.93f, 0.89f, 0.80f);
        bt.text = HelpText;
        bt.raycastTarget = false;

        var closeGo = new GameObject("Close");
        closeGo.transform.SetParent(go.transform, false);
        var crt = closeGo.AddComponent<RectTransform>();
        crt.anchorMin = new Vector2(0.5f, 0.10f);
        crt.anchorMax = new Vector2(0.5f, 0.10f);
        crt.sizeDelta = new Vector2(600f, 50f);
        var ct = closeGo.AddComponent<Text>();
        ct.font = font; ct.fontSize = 24;
        ct.alignment = TextAnchor.MiddleCenter;
        ct.color = new Color(0.75f, 0.70f, 0.62f);
        ct.text = "按 H 关闭";
        ct.raycastTarget = false;

        return go;
    }
}
