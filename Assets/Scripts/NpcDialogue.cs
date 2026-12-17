using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 剧情 NPC：靠近显示「按 Y 对话」提示，按 Y 翻一页（复用 LorePopup 面板）。
/// </summary>
public class NpcDialogue : MonoBehaviour
{
    public string title = "剧场看守";
    [TextArea(2, 4)]
    public string[] pages;
    public float triggerRadius = 2.4f;

    [Header("通关后（Boss 已击败）")]
    public string[] pagesAfter;
    public string clearedKey = "ec_boss_cleared";

    int page;

    /// <summary>是否已经听过至少一页（结局 A 的摄影机交互会检查）</summary>
    public bool HasBeenRead => page > 0;
    Transform player;
    GameObject hintCanvas;
    bool wasInside;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        BuildHint();
    }

    void BuildHint()
    {
        hintCanvas = new GameObject("NpcHintCanvas");
        var canvas = hintCanvas.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1001;
        var scaler = hintCanvas.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var tgo = new GameObject("Hint");
        tgo.transform.SetParent(hintCanvas.transform, false);
        var rt = tgo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.12f); rt.anchorMax = new Vector2(0.5f, 0.12f);
        rt.sizeDelta = new Vector2(600f, 60f);
        var t = tgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 28;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.96f, 0.92f, 0.84f);
        t.text = "按 Y 对话";
        t.raycastTarget = false;

        hintCanvas.SetActive(false);
    }

    void Update()
    {
        if (TimeScaleHub.IsModal) return;
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }
        if (pages == null || pages.Length == 0) return;

        float d = Mathf.Abs(player.position.x - transform.position.x)
                + Mathf.Abs(player.position.y - transform.position.y) * 0.5f;
        bool inside = d < triggerRadius;

        if (hintCanvas != null && inside != wasInside) hintCanvas.SetActive(inside);
        wasInside = inside;

        if (inside && KeyBinds.Down(GameAction.Interact))
        {
            bool cleared = PlayerPrefs.GetInt(clearedKey, 0) == 1;
            var usePages = (cleared && pagesAfter != null && pagesAfter.Length > 0) ? pagesAfter : pages;
            string text = usePages[Mathf.Min(page, usePages.Length - 1)];
            if (LorePopup.Instance != null)
                LorePopup.Instance.Show(title, new[] { text });
            else
                SimpleLore.Show(title, new[] { text });
            page = (page + 1) % usePages.Length;
        }
    }
}
