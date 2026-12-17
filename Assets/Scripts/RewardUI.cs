using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 三选一奖励界面：运行时自建 UI（不依赖场景）。
/// 用法：RewardUI.Show("标题", () => { 选择后要做的 });
/// 选择后写入 Upgrades，恢复 timeScale，销毁自己，再回调。
/// </summary>
public class RewardUI : MonoBehaviour
{
    static RewardUI instance;
    static readonly Queue<(string title, Action done)> pending = new Queue<(string, Action)>();

    Action onDone;
    bool chosen;
    Upgrades.Def[] picks;

    public static bool IsOpen => instance != null;

    public static void Show(string title, Action done)
    {
        if (instance != null)                 // 已有一个在显示：排队，回调不会丢
        {
            pending.Enqueue((title, done));
            return;
        }
        var go = new GameObject("RewardCanvas");
        instance = go.AddComponent<RewardUI>();
        instance.Build(string.IsNullOrEmpty(title) ? "选择一项奖励" : title, done);
    }

    static void ShowNextIfAny()
    {
        if (instance != null || pending.Count == 0) return;
        var n = pending.Dequeue();
        Show(n.title, n.done);
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Build(string title, Action done)
    {
        onDone = done;
        TimeScaleHub.PushModal();

        if (FindObjectOfType<EventSystem>() == null)
        {
            var es = new GameObject("RewardEventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1005;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        gameObject.AddComponent<GraphicRaycaster>();

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // 背景遮罩
        var bgGo = new GameObject("BG");
        bgGo.transform.SetParent(transform, false);
        var bgRt = bgGo.AddComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero; bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero; bgRt.offsetMax = Vector2.zero;
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.color = new Color(0.03f, 0.02f, 0.025f, 0.92f);

        // 标题
        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(transform, false);
        var trt = titleGo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0.5f, 0.80f); trt.anchorMax = new Vector2(0.5f, 0.80f);
        trt.sizeDelta = new Vector2(1400f, 110f);
        var tt = titleGo.AddComponent<Text>();
        tt.font = font; tt.fontSize = 56; tt.alignment = TextAnchor.MiddleCenter;
        tt.color = new Color(0.96f, 0.92f, 0.84f); tt.text = title; tt.raycastTarget = false;

        // 三张卡：随机 3 个不重复
        picks = Pick3();
        for (int i = 0; i < 3; i++)
        {
            var card = new GameObject("Card" + i);
            card.transform.SetParent(transform, false);
            var crt = card.AddComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 0.44f);
            crt.sizeDelta = new Vector2(380f, 420f);
            crt.anchoredPosition = new Vector2((i - 1) * 440f, 0f);
            var cimg = card.AddComponent<Image>();
            cimg.color = new Color(0.13f, 0.11f, 0.10f, 0.97f);
            var btn = card.AddComponent<Button>();
            int idx = i;
            btn.onClick.AddListener(() => Choose(idx));

            AddText(card.transform, picks[i].name, 0.66f, 46, font, new Color(0.98f, 0.93f, 0.80f));
            AddText(card.transform, picks[i].desc, 0.44f, 28, font, new Color(0.85f, 0.80f, 0.70f));
            AddText(card.transform, "按 " + (i + 1), 0.10f, 22, font, new Color(0.55f, 0.50f, 0.44f));
        }

        // 底部提示
        var hint = new GameObject("Hint");
        hint.transform.SetParent(transform, false);
        var hrt = hint.AddComponent<RectTransform>();
        hrt.anchorMin = new Vector2(0.5f, 0.10f); hrt.anchorMax = new Vector2(0.5f, 0.10f);
        hrt.sizeDelta = new Vector2(1200f, 60f);
        var ht = hint.AddComponent<Text>();
        ht.font = font; ht.fontSize = 24; ht.alignment = TextAnchor.MiddleCenter;
        ht.color = new Color(0.65f, 0.60f, 0.54f);
        ht.text = "点击卡片或按 1 / 2 / 3 选择";
        ht.raycastTarget = false;
    }

    Text AddText(Transform parent, string s, float yFrac, int size, Font font, Color col)
    {
        var go = new GameObject("T");
        go.transform.SetParent(parent, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, yFrac); rt.anchorMax = new Vector2(1f, yFrac);
        rt.sizeDelta = new Vector2(0f, 80f);
        rt.anchoredPosition = Vector2.zero;
        var t = go.AddComponent<Text>();
        t.font = font; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter;
        t.color = col; t.text = s; t.raycastTarget = false;
        return t;
    }

    Upgrades.Def[] Pick3()
    {
        var idx = new List<int>();
        for (int i = 0; i < Upgrades.Pool.Length; i++) idx.Add(i);
        for (int i = idx.Count - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (idx[i], idx[j]) = (idx[j], idx[i]);
        }
        int n = Mathf.Min(3, idx.Count);
        var r = new Upgrades.Def[n];
        for (int i = 0; i < n; i++) r[i] = Upgrades.Pool[idx[i]];
        return r;
    }

    void Update()
    {
        if (chosen) return;
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) Choose(0);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) Choose(1);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) Choose(2);
    }

    void Choose(int i)
    {
        if (chosen || picks == null || i < 0 || i >= picks.Length) return;
        chosen = true;
        Upgrades.Apply(picks[i].id);
        var pu = FindObjectOfType<PlayerUpgrades>();
        if (pu != null) pu.ApplyAll();          // 立刻生效（不等下次过场）
        Debug.Log("[Reward] 选择：" + picks[i].name + "（" + picks[i].desc + "）");
        var cb = onDone;
        onDone = null;
        instance = null;
        Destroy(gameObject);
        TimeScaleHub.PopModal();
        cb?.Invoke();
        ShowNextIfAny();
    }
}
