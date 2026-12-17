using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 设置面板（主菜单「设置」按钮 / 暂停菜单「设置」按钮 打开）：
///   · 按键绑定：点一下当前按键 → 按新键即刻改键（Esc 取消；和别的动作撞键则自动互换）
///   · 音量：主音量 / 音乐 / 音效 三个滑条（复用 VolumePanel）
/// 所有改动直接写 PlayerPrefs，跨场景生效。
/// </summary>
public class SettingsPanel : MonoBehaviour
{
    public static SettingsPanel Instance { get; private set; }
    public static bool IsOpen => Instance != null;

    int waiting = -1;
    readonly Text[] keyTexts = new Text[KeyBinds.Count];
    Text statusText;

    public static void Open()
    {
        if (Instance != null) return;
        EnsureEventSystem();

        var go = new GameObject("SettingsCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 2000;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        go.AddComponent<GraphicRaycaster>();

        Instance = go.AddComponent<SettingsPanel>();
        Instance.BuildUi(go.transform);
    }

    public static void Close()
    {
        if (Instance != null) Destroy(Instance.gameObject);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    static void EnsureEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
    }

    // ---------------- 输入：等新按键 / Esc 关闭 ----------------
    void Update()
    {
        if (waiting >= 0)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { waiting = -1; RefreshKeys(); return; }
            foreach (KeyCode k in Enum.GetValues(typeof(KeyCode)))
            {
                if (!KeyBinds.Bindable(k)) continue;
                if (Input.GetKeyDown(k)) { Assign(waiting, k); return; }
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    void BeginWait(int idx)
    {
        waiting = idx;
        RefreshKeys();
    }

    void Assign(int action, KeyCode k)
    {
        KeyCode old = KeyBinds.GetByIndex(action);
        for (int i = 0; i < KeyBinds.Count; i++)
        {
            if (i != action && KeyBinds.GetByIndex(i) == k)
            {
                KeyBinds.SetByIndex(i, old);   // 撞键：两个动作互换
                break;
            }
        }
        KeyBinds.SetByIndex(action, k);
        waiting = -1;
        RefreshKeys();
    }

    void RefreshKeys()
    {
        for (int i = 0; i < KeyBinds.Count; i++)
        {
            if (keyTexts[i] == null) continue;
            if (i == waiting)
            {
                keyTexts[i].text = "按新键…";
                keyTexts[i].color = new Color(1f, 0.82f, 0.40f);
            }
            else
            {
                keyTexts[i].text = KeyBinds.Name(KeyBinds.GetByIndex(i));
                keyTexts[i].color = new Color(0.97f, 0.93f, 0.86f);
            }
        }
        if (statusText != null)
            statusText.text = waiting >= 0
                ? "正在改键：按下新按键…（Esc 取消）"
                : "按 键（点一下改键）";
    }

    // ---------------- 界面 ----------------
    void BuildUi(Transform root)
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var bg = NewUi("BG", root);
        Stretch(bg);
        bg.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.025f, 0.93f);

        var title = MakeText(root, "设  置", 62, FontStyle.Bold, new Color(0.96f, 0.92f, 0.84f), TextAnchor.MiddleCenter, font);
        Anchor(title.rectTransform, 0.5f, 0.925f, 900f, 80f);

        statusText = MakeText(root, "按 键（点一下改键）", 24, FontStyle.Normal, new Color(0.75f, 0.70f, 0.62f), TextAnchor.MiddleCenter, font);
        Anchor(statusText.rectTransform, 0.5f, 0.878f, 900f, 30f);

        for (int i = 0; i < KeyBinds.Count; i++)
        {
            float y = 0.825f - i * 0.046f;
            int idx = i;

            var lab = MakeText(root, KeyBinds.Labels[i], 26, FontStyle.Normal,
                               new Color(0.92f, 0.88f, 0.80f), TextAnchor.MiddleRight, font);
            var lr = lab.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, y);
            lr.pivot = new Vector2(1f, 0.5f);
            lr.sizeDelta = new Vector2(360f, 40f);
            lr.anchoredPosition = new Vector2(-120f, 0f);

            var btn = MakeButton(root, "Key_" + i, 280f, 40f, 24, font, out Text kt);
            var br = btn.GetComponent<RectTransform>();
            br.anchorMin = br.anchorMax = new Vector2(0.5f, y);
            br.pivot = new Vector2(0.5f, 0.5f);
            br.sizeDelta = new Vector2(280f, 40f);
            br.anchoredPosition = new Vector2(130f, 0f);
            btn.onClick.AddListener(() => BeginWait(idx));
            keyTexts[i] = kt;
        }

        // 音量：主音量 / 音乐 / 音效（复用暂停菜单同款滑条）
        VolumePanel.Build(root);

        var reset = MakeButton(root, "BtnResetKeys", 280f, 52f, 24, font, out Text rt1);
        var rr = reset.GetComponent<RectTransform>();
        rr.anchorMin = rr.anchorMax = new Vector2(0.5f, 0.032f);
        rr.sizeDelta = new Vector2(280f, 52f);
        rr.anchoredPosition = new Vector2(-160f, 0f);
        rt1.text = "恢复默认按键";
        reset.onClick.AddListener(() => { KeyBinds.ResetAll(); waiting = -1; RefreshKeys(); });

        var close = MakeButton(root, "BtnCloseSettings", 280f, 52f, 24, font, out Text rt2);
        var cr = close.GetComponent<RectTransform>();
        cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.032f);
        cr.sizeDelta = new Vector2(280f, 52f);
        cr.anchoredPosition = new Vector2(160f, 0f);
        rt2.text = "关 闭（Esc）";
        close.onClick.AddListener(Close);

        RefreshKeys();
    }

    static GameObject NewUi(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    static void Stretch(GameObject go)
    {
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
    }

    static void Anchor(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(x, y);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = Vector2.zero;
    }

    static Text MakeText(Transform parent, string s, int size, FontStyle style, Color col, TextAnchor align, Font font)
    {
        var go = NewUi("T", parent);
        var t = go.AddComponent<Text>();
        t.font = font; t.fontSize = size; t.fontStyle = style;
        t.alignment = align; t.color = col; t.text = s;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        return t;
    }

    static Button MakeButton(Transform parent, string name, float w, float h, int fontSize, Font font, out Text label)
    {
        var go = NewUi(name, parent);
        go.AddComponent<Image>().color = new Color(0.16f, 0.15f, 0.14f, 0.98f);
        var b = go.AddComponent<Button>();
        label = MakeText(go.transform, "", fontSize, FontStyle.Normal, new Color(0.97f, 0.93f, 0.86f), TextAnchor.MiddleCenter, font);
        Stretch(label.gameObject);
        return b;
    }
}
