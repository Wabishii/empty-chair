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
    [Tooltip("通关后对白还要求持有某道具（如第二幕要求已拿名册）")]
    public string afterRequiresItem = "";

    int page;
    bool completedPages;     // 正篇对白翻到最后一页（展示过）
    bool completedAfter;     // 通关后对白翻到最后一页
    Text hintText;

    /// <summary>是否已经听完对白（翻到最后一页并展示过；结局 A 的摄影机交互会检查）</summary>
    public bool HasBeenRead => completedPages || completedAfter;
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
        hintText = tgo.AddComponent<Text>();
        hintText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        hintText.fontSize = 28;
        hintText.alignment = TextAnchor.MiddleCenter;
        hintText.color = new Color(0.96f, 0.92f, 0.84f);
        hintText.text = "按 " + KeyBinds.Name(KeyBinds.Get(GameAction.Interact)) + " 对话";
        hintText.raycastTarget = false;

        hintCanvas.SetActive(false);
    }

    void Update()
    {
        if (TimeScaleHub.IsModal)
        {
            // 暂停/模态界面时收起提示，避免和暂停菜单叠在一起
            if (hintCanvas != null && hintCanvas.activeSelf) hintCanvas.SetActive(false);
            wasInside = false;
            return;
        }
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

        if (inside && hintText != null)
            hintText.text = "按 " + KeyBinds.Name(KeyBinds.Get(GameAction.Interact)) + " 对话";
        bool popupVisible = SimpleLore.IsShowing
                         || (LorePopup.Instance != null && LorePopup.Instance.group != null && LorePopup.Instance.group.alpha > 0.02f);
        bool showHint = inside && !popupVisible;          // 对白面板显示时收起「按 X 对话」，别叠字
        if (hintCanvas != null && showHint != wasInside) hintCanvas.SetActive(showHint);
        wasInside = showHint;

        if (inside && KeyBinds.Down(GameAction.Interact))
        {
            bool cleared = PlayerPrefs.GetInt(clearedKey, 0) == 1;
            if (!string.IsNullOrEmpty(afterRequiresItem) && !GameState.HasItem(afterRequiresItem)) cleared = false;
            bool useAfter = cleared && pagesAfter != null && pagesAfter.Length > 0;
            var usePages = useAfter ? pagesAfter : pages;
            int idx = Mathf.Min(page, usePages.Length - 1);
            string text = usePages[idx];
            if (idx >= usePages.Length - 1)
            {
                if (useAfter) completedAfter = true; else completedPages = true;   // 真正翻到末页才算听完
            }
            float hold = Mathf.Clamp(3.5f + text.Length * 0.09f, 4.5f, 9f);
            if (LorePopup.Instance != null)
                LorePopup.Instance.Show(title, new[] { text });
            else
                SimpleLore.Show(title, new[] { text }, hold);
            page = (page + 1) % usePages.Length;
        }
    }
}
