using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>通用选项面板：标题 + 若干按钮（如结局的「按下 / 打碎」「坐下」）。</summary>
public class ChoiceUI : MonoBehaviour
{
    static ChoiceUI instance;
    public static bool IsOpen => instance != null;

    Action<int> onPick;
    bool picked;

    public static void Show(string title, string[] options, Action<int> onPick)
    {
        if (instance != null) return;
        var go = new GameObject("ChoiceCanvas");
        instance = go.AddComponent<ChoiceUI>();
        instance.Build(title, options, onPick);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Build(string title, string[] options, Action<int> cb)
    {
        onPick = cb;
        TimeScaleHub.PushModal();

        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("ChoiceEventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1010;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        gameObject.AddComponent<GraphicRaycaster>();

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var bgGo = new GameObject("BG");
        bgGo.transform.SetParent(transform, false);
        var bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.02f, 0.025f, 0.88f);

        var tGo = new GameObject("Title");
        tGo.transform.SetParent(transform, false);
        var tRt = tGo.AddComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0.5f, 0.70f); tRt.anchorMax = new Vector2(0.5f, 0.70f);
        tRt.sizeDelta = new Vector2(1200f, 100f);
        var tt = tGo.AddComponent<Text>();
        tt.font = font; tt.fontSize = 46; tt.alignment = TextAnchor.MiddleCenter;
        tt.color = new Color(0.96f, 0.92f, 0.84f);
        tt.text = title ?? "";
        tt.raycastTarget = false;

        int n = options != null ? options.Length : 0;
        for (int i = 0; i < n; i++)
        {
            var g = new GameObject("Opt" + i);
            g.transform.SetParent(transform, false);
            var rt = g.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.48f);
            rt.sizeDelta = new Vector2(520f, 84f);
            rt.anchoredPosition = new Vector2(0f, -i * 110f);
            var im = g.AddComponent<Image>();
            im.color = new Color(0.13f, 0.11f, 0.10f, 0.97f);
            var bt = g.AddComponent<Button>();
            int idx = i;
            bt.onClick.AddListener(() => Pick(idx));

            var lgo = new GameObject("Label");
            lgo.transform.SetParent(g.transform, false);
            var lrt = lgo.AddComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
            var lt = lgo.AddComponent<Text>();
            lt.font = font; lt.fontSize = 34; lt.alignment = TextAnchor.MiddleCenter;
            lt.color = new Color(0.96f, 0.92f, 0.84f);
            lt.text = options[i];
            lt.raycastTarget = false;
        }
    }

    void Update()
    {
        if (picked) return;
        if (Input.GetKeyDown(KeyCode.Alpha1)) Pick(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Pick(1);
    }

    void Pick(int i)
    {
        if (picked) return;
        picked = true;
        TimeScaleHub.PopModal();
        var cb = onPick;
        onPick = null;
        Destroy(gameObject);
        cb?.Invoke(i);
    }
}
