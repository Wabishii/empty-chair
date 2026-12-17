using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>暂停菜单的「音量」一行：主音量 / 音乐 / 音效 三个滑条（运行时自建，不依赖场景）。</summary>
public static class VolumePanel
{
    public static void Build(Transform parent)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var root = new GameObject("VolumePanel");
        root.transform.SetParent(parent, false);
        var rt = root.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

        var title = NewText(root.transform, "音量", 0.205f, 26, font, TextAnchor.MiddleCenter,
                            new Color(0.75f, 0.70f, 0.62f));
        title.rectTransform.sizeDelta = new Vector2(400f, 40f);

        AddSlider(root.transform, "主音量", 0.165f, Volumes.Master, Volumes.SetMaster, font);
        AddSlider(root.transform, "音  乐", 0.125f, Volumes.Music,  Volumes.SetMusic,  font);
        AddSlider(root.transform, "音  效", 0.085f, Volumes.Sfx,    Volumes.SetSfx,    font);
    }

    static Text NewText(Transform parent, string s, float y, int size, Font font, TextAnchor align, Color col)
    {
        var go = new GameObject("T");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, y); rt.anchorMax = new Vector2(0.5f, y);
        rt.sizeDelta = new Vector2(200f, 40f);
        rt.anchoredPosition = Vector2.zero;
        var t = go.AddComponent<Text>();
        t.font = font; t.fontSize = size; t.alignment = align; t.color = col;
        t.text = s; t.raycastTarget = false;
        return t;
    }

    static void AddSlider(Transform parent, string label, float y, float value, Action<float> onChange, Font font)
    {
        var lgo = new GameObject("L_" + label);
        lgo.transform.SetParent(parent, false);
        var lrt = lgo.AddComponent<RectTransform>();
        lrt.anchorMin = new Vector2(0.5f, y); lrt.anchorMax = new Vector2(0.5f, y);
        lrt.pivot = new Vector2(1f, 0.5f);
        lrt.sizeDelta = new Vector2(180f, 40f);
        lrt.anchoredPosition = new Vector2(-170f, 0f);
        var lt = lgo.AddComponent<Text>();
        lt.font = font; lt.fontSize = 26; lt.alignment = TextAnchor.MiddleRight;
        lt.color = new Color(0.92f, 0.88f, 0.80f); lt.text = label; lt.raycastTarget = false;

        var sgo = new GameObject("S_" + label);
        sgo.transform.SetParent(parent, false);
        var srt = sgo.AddComponent<RectTransform>();
        srt.anchorMin = new Vector2(0.5f, y); srt.anchorMax = new Vector2(0.5f, y);
        srt.pivot = new Vector2(0f, 0.5f);
        srt.sizeDelta = new Vector2(360f, 26f);
        srt.anchoredPosition = new Vector2(-150f, 0f);

        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(sgo.transform, false);
        var bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = new Vector2(0f, 7f); bgRt.offsetMax = new Vector2(0f, -7f);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0.25f, 0.24f, 0.22f, 0.95f);
        bgImg.raycastTarget = true;   // 让点击/拖动滑条也能被 Slider 收到

        var haGo = new GameObject("Handle Slide Area");
        haGo.transform.SetParent(sgo.transform, false);
        var haRt = haGo.AddComponent<RectTransform>();
        haRt.anchorMin = Vector2.zero; haRt.anchorMax = Vector2.one;
        haRt.offsetMin = new Vector2(12f, 0f); haRt.offsetMax = new Vector2(-12f, 0f);

        var hGo = new GameObject("Handle");
        hGo.transform.SetParent(haGo.transform, false);
        var hRt = hGo.AddComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(22f, 34f);
        var hImg = hGo.AddComponent<Image>();
        hImg.color = new Color(0.96f, 0.92f, 0.84f, 1f);

        var slider = sgo.AddComponent<Slider>();
        slider.fillRect = null;
        slider.handleRect = hRt;
        slider.targetGraphic = hImg;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = Mathf.Clamp01(value);
        slider.onValueChanged.AddListener(v => onChange(v));
    }
}
