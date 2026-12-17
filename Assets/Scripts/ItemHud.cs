using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 屏幕右侧常驻「持有物」HUD：图标 + 下方名字，窄面板。
/// 跨场景常驻；主菜单、结局场景隐藏。
/// </summary>
public class ItemHud : MonoBehaviour
{
    static ItemHud instance;

    static readonly string[] Order = { "neck", "roster", "violin_broken", "violin", "broken_string" };

    static readonly Dictionary<string, string> Names = new Dictionary<string, string>
    {
        { "neck", "琴头" },
        { "roster", "已故人员身份信息" },
        { "violin_broken", "缺琴头的小提琴" },
        { "violin", "小提琴" },
        { "broken_string", "断裂的琴弦" },
    };

    static readonly Dictionary<string, string> Icons = new Dictionary<string, string>
    {
        { "neck", "item_neck" },
        { "roster", "item_roster" },
        { "violin_broken", "item_violin_broken" },
        { "violin", "item_violin" },
    };

    CanvasGroup cg;
    RectTransform panelRt;
    Font font;
    readonly List<GameObject> entries = new List<GameObject>();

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
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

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

        var panel = new GameObject("Panel");
        panel.transform.SetParent(canvasGo.transform, false);
        panelRt = panel.AddComponent<RectTransform>();
        panelRt.anchorMin = panelRt.anchorMax = new Vector2(1f, 1f);
        panelRt.pivot = new Vector2(1f, 1f);
        panelRt.anchoredPosition = new Vector2(-14f, -14f);
        panelRt.sizeDelta = new Vector2(120f, 200f);
        var img = panel.AddComponent<Image>();
        img.color = new Color(0.03f, 0.03f, 0.04f, 0.38f);
        img.raycastTarget = false;

        var titleGo = new GameObject("Title");
        titleGo.transform.SetParent(panel.transform, false);
        var trt = titleGo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 1f); trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(0f, 26f);
        trt.anchoredPosition = new Vector2(0f, -2f);
        var tt = titleGo.AddComponent<Text>();
        tt.font = font; tt.fontSize = 15;
        tt.alignment = TextAnchor.MiddleCenter;
        tt.color = new Color(0.80f, 0.73f, 0.58f, 0.9f);
        tt.text = "持 有 物";
        tt.raycastTarget = false;
    }

    void Refresh()
    {
        if (cg == null) return;

        foreach (var e in entries) if (e != null) Destroy(e);
        entries.Clear();

        var items = GameState.GetItems();
        if (items.Count == 0 || HiddenScene())
        {
            cg.alpha = 0f;
            return;
        }

        var ordered = new List<string>();
        foreach (var id in Order) if (items.Contains(id)) ordered.Add(id);
        foreach (var id in items)
            if (!System.Array.Exists(Order, o => o == id)) ordered.Add(id);

        float y = 28f;
        const float cellW = 112f, cellH = 94f, iconSize = 54f;

        foreach (var id in ordered)
        {
            var cell = new GameObject("Item_" + id);
            cell.transform.SetParent(panelRt, false);
            var crt = cell.AddComponent<RectTransform>();
            crt.anchorMin = crt.anchorMax = new Vector2(0.5f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.sizeDelta = new Vector2(cellW, cellH);
            crt.anchoredPosition = new Vector2(0f, -y);

            var icoGo = new GameObject("Icon");
            icoGo.transform.SetParent(cell.transform, false);
            var irt = icoGo.AddComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 1f);
            irt.pivot = new Vector2(0.5f, 1f);
            irt.sizeDelta = new Vector2(iconSize, iconSize);
            irt.anchoredPosition = Vector2.zero;
            var ic = icoGo.AddComponent<Image>();
            ic.raycastTarget = false;
            string icoName;
            Sprite sp = null;
            if (Icons.TryGetValue(id, out icoName))
                sp = Resources.Load<Sprite>("Items/" + icoName);
            ic.sprite = sp;
            ic.color = Color.white;
            ic.enabled = sp != null;      // 没图标就只留文字

            var nameGo = new GameObject("Name");
            nameGo.transform.SetParent(cell.transform, false);
            var nrt = nameGo.AddComponent<RectTransform>();
            nrt.anchorMin = nrt.anchorMax = new Vector2(0.5f, 1f);
            nrt.pivot = new Vector2(0.5f, 1f);
            nrt.sizeDelta = new Vector2(cellW, 34f);
            nrt.anchoredPosition = new Vector2(0f, -iconSize - 2f);
            var nt = nameGo.AddComponent<Text>();
            nt.font = font;
            nt.fontSize = 14;
            nt.alignment = TextAnchor.UpperCenter;
            nt.horizontalOverflow = HorizontalWrapMode.Wrap;
            nt.verticalOverflow = VerticalWrapMode.Overflow;
            nt.color = new Color(0.95f, 0.92f, 0.85f, 1f);
            nt.text = DisplayName(id);
            nt.raycastTarget = false;

            entries.Add(cell);
            y += cellH;
        }

        panelRt.sizeDelta = new Vector2(120f, y + 2f);
        cg.alpha = 1f;
    }

    static string DisplayName(string id)
    {
        string n;
        if (Names.TryGetValue(id, out n)) return n;
        return id;
    }
}
