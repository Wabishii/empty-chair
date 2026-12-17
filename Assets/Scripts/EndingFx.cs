using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>结局场景用的小工具：黑幕淡入淡出、底部提示。</summary>
public static class EndingFx
{
    public static CanvasGroup CreateOverlay(string name, int order, Color col, out CanvasGroup rg)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        rg = go.AddComponent<CanvasGroup>();
        rg.alpha = 0f;
        rg.blocksRaycasts = false;

        var imgGo = new GameObject("Fill");
        imgGo.transform.SetParent(go.transform, false);
        var rt = imgGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = imgGo.AddComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
        return rg;
    }

    public static CanvasGroup CreateBlackOverlay()
    {
        CanvasGroup rg;
        CreateOverlay("EndingFadeCanvas", 1100, Color.black, out rg);
        return rg;
    }

    public static Text CreateCenterText(string text, int size, int order, out CanvasGroup rg, Color? col = null)
    {
        CanvasGroup unused;
        CreateOverlay("EndingTextCanvas", order, new Color(0, 0, 0, 0), out rg);

        var tgo = new GameObject("Text");
        tgo.transform.SetParent(rg.transform, false);
        var rt = tgo.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1200f, 100f);
        var t = tgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = col ?? new Color(0.85f, 0.82f, 0.75f);
        t.text = text;
        t.raycastTarget = false;
        return t;
    }

    public static CanvasGroup CreateHint(Text anchorPlaceholder)
    {
        CanvasGroup rg;
        CreateOverlay("HintCanvas", 1002, new Color(0, 0, 0, 0), out rg);
        return rg;
    }

    public static IEnumerator Fade(CanvasGroup cg, float from, float to, float dur)
    {
        if (cg == null) yield break;
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
            yield return null;
        }
        cg.alpha = to;
    }

    /// <summary>底部提示「按 Y ...」——直接在给定 CanvasGroup 上挂文字</summary>
    public static Text HintText(CanvasGroup hintCg, string text)
    {
        var tgo = new GameObject("HintText");
        tgo.transform.SetParent(hintCg.transform, false);
        var rt = tgo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.12f); rt.anchorMax = new Vector2(0.5f, 0.12f);
        rt.sizeDelta = new Vector2(800f, 60f);
        var t = tgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 28;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.96f, 0.92f, 0.84f);
        t.text = text;
        t.raycastTarget = false;
        return t;
    }
}
