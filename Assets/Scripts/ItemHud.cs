using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 屏幕右侧常驻「持有物」HUD：拾取道具后自动列出（不做背包界面）。
/// 跨场景常驻；主菜单、结局场景隐藏。
/// </summary>
public class ItemHud : MonoBehaviour
{
    static ItemHud instance;

    static readonly string[] Order = { "neck", "roster", "violin_broken", "violin", "broken_string" };
    static readonly Dictionary<string, string> Names = new Dictionary<string, string>
    {
        { "neck", "琴头" },
        { "roster", "名册" },
        { "violin_broken", "缺琴头的小提琴" },
        { "violin", "小提琴" },
        { "broken_string", "断裂的琴弦" },
    };

    CanvasGroup cg;
    Text body;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("ItemHud");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ItemHud>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Build();
        GameState.OnChanged += Refresh;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Refresh();
    }

    void OnDestroy()
    {
        GameState.OnChanged -= Refresh;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    void OnSceneLoaded(Scene s, LoadSceneMode m) { Refresh(); }

    bool HiddenScene()
    {
        var n = SceneManager.GetActiveScene().name;
        return n == "MainMenu" || n == "EndingA" || n == "EndingB";
    }

    void Build()
    {
        var canvasGo = new GameObject("ItemHudCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 800;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        cg = canvasGo.AddComponent<CanvasGroup>();
        cg.blocksRaycasts = false;
        cg.interactable = false;
        cg.alpha = 0f;

        var bg = new GameObject("BG");
        bg.transform.SetParent(canvasGo.transform, false);
        var rt = bg.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.72f);
        rt.pivot = new Vector2(1f, 1f);
        rt.sizeDelta = new Vector2(310f, 250f);
        rt.anchoredPosition = new Vector2(-20f, 0f);
        var img = bg.AddComponent<Image>();
        img.color = new Color(0.03f, 0.03f, 0.04f, 0.42f);
        img.raycastTarget = false;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(bg.transform, false);
        var trt = titleGo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(0f, 40f);
        trt.anchoredPosition = new Vector2(0f, -4f);
        var tt = titleGo.AddComponent<Text>();
        tt.font = font; tt.fontSize = 20;
        tt.alignment = TextAnchor.MiddleCenter;
        tt.color = new Color(0.78f, 0.72f, 0.60f, 0.9f);
        tt.text = "持 有 物";
        tt.raycastTarget = false;

        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(bg.transform, false);
        var brt = bodyGo.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 0f); brt.anchorMax = new Vector2(1f, 1f);
        brt.offsetMin = new Vector2(12f, 10f); brt.offsetMax = new Vector2(-12f, -44f);
        body = bodyGo.AddComponent<Text>();
        body.font = font; body.fontSize = 22;
        body.alignment = TextAnchor.UpperRight;
        body.color = new Color(0.95f, 0.92f, 0.85f, 1f);
        body.raycastTarget = false;
        body.text = "";
    }

    void Refresh()
    {
        if (body == null) return;
        var items = GameState.GetItems();
        if (items.Count == 0 || HiddenScene())
        {
            cg.alpha = 0f;
            return;
        }

        var lines = new List<string>();
        foreach (var id in Order)
            if (items.Contains(id)) lines.Add(DisplayName(id));
        foreach (var id in items)
            if (!System.Array.Exists(Order, o => o == id)) lines.Add(DisplayName(id));

        body.text = string.Join("\n", lines);
        cg.alpha = 1f;
    }

    static string DisplayName(string id)
    {
        string n;
        if (Names.TryGetValue(id, out n)) return n;
        return id;
    }
}
