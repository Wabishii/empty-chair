using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 开场房的「操作说明」牌子：牌面上直接写着按键说明；靠近时显示「按 Y 查看」，
/// 按交互键用叙事面板弹出完整说明（内容跟随改键实时生成）。
/// </summary>
public class SignPrompt : MonoBehaviour
{
    public string title = "操作说明";
    public float triggerRadius = 2.8f;

    Transform player;
    GameObject hintCanvas;
    GameObject boardRoot;

    static string K(GameAction a) { return KeyBinds.Name(KeyBinds.Get(a)); }

    static string BoardText
    {
        get
        {
            return "移 动　" + K(GameAction.Left) + " / " + K(GameAction.Right) + "\n" +
                   "跳 跃　" + K(GameAction.Jump) + "（可二段跳）\n" +
                   "闪 避　" + K(GameAction.Dash) + "（期间无敌）\n" +
                   "近 战　" + K(GameAction.Melee) + "　　远 程　" + K(GameAction.Ranged) + "\n" +
                   "下穿钢丝　" + K(GameAction.Down) + " + " + K(GameAction.Jump) + "　　交 互　" + K(GameAction.Interact) + "\n" +
                   "药 瓶　" + K(GameAction.Heal) + "（回 3 血，最多 3 个）\n" +
                   "暂 停　Esc";
        }
    }

    static string[] DetailLines
    {
        get
        {
            return new[]
            {
                "移动：" + K(GameAction.Left) + " / " + K(GameAction.Right) + "（← / → 也可）",
                "跳跃：" + K(GameAction.Jump) + "（可二段跳）",
                "闪避：" + K(GameAction.Dash) + "（期间无敌，可穿钢丝）",
                "近战：" + K(GameAction.Melee) + "　　远程：" + K(GameAction.Ranged),
                "下穿钢丝：" + K(GameAction.Down) + " / ↓ + " + K(GameAction.Jump) + "（同时按）",
                "交互 / 对话：" + K(GameAction.Interact),
                "药瓶：拾取后存起来（最多 3 个），按 " + K(GameAction.Heal) + " 喝一瓶回复 3 点血；满血时不会喝",
                "暂停：Esc　　三选一：1 / 2 / 3",
                "改键：暂停菜单 →「设 置」",
            };
        }
    }

    void Start()
    {
        BuildBoard();
        BuildHint();
    }

    void BuildBoard()
    {
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasGo = new GameObject("SignCanvas");
        canvasGo.transform.SetParent(transform, false);
        canvasGo.transform.localPosition = new Vector3(0f, 2.9f, 0f);
        boardRoot = canvasGo;
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        var crt = canvasGo.GetComponent<RectTransform>();
        if (crt == null) crt = canvasGo.AddComponent<RectTransform>();
        crt.sizeDelta = new Vector2(560f, 360f);
        crt.localScale = new Vector3(0.01f, 0.01f, 1f);

        // 立柱
        var post = new GameObject("Post");
        post.transform.SetParent(canvasGo.transform, false);
        var prt = post.AddComponent<RectTransform>();
        prt.anchorMin = new Vector2(0.5f, 0f); prt.anchorMax = new Vector2(0.5f, 0f);
        prt.pivot = new Vector2(0.5f, 1f);
        prt.sizeDelta = new Vector2(26f, 150f);
        prt.anchoredPosition = new Vector2(0f, 18f);
        var pimg = post.AddComponent<Image>();
        pimg.color = new Color(0.13f, 0.09f, 0.06f, 1f);
        pimg.raycastTarget = false;

        // 边框
        var frame = new GameObject("Frame");
        frame.transform.SetParent(canvasGo.transform, false);
        var frt = frame.AddComponent<RectTransform>();
        frt.anchorMin = new Vector2(0f, 0.16f); frt.anchorMax = new Vector2(1f, 1f);
        frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
        var fimg = frame.AddComponent<Image>();
        fimg.color = new Color(0.55f, 0.40f, 0.21f, 1f);
        fimg.raycastTarget = false;

        // 牌面
        var board = new GameObject("Board");
        board.transform.SetParent(canvasGo.transform, false);
        var brt = board.AddComponent<RectTransform>();
        brt.anchorMin = new Vector2(0f, 0.16f); brt.anchorMax = new Vector2(1f, 1f);
        brt.offsetMin = new Vector2(7f, 7f); brt.offsetMax = new Vector2(-7f, -7f);
        var bimg = board.AddComponent<Image>();
        bimg.color = new Color(0.16f, 0.115f, 0.075f, 1f);
        bimg.raycastTarget = false;

        // 文字
        var textGo = new GameObject("Text");
        textGo.transform.SetParent(board.transform, false);
        var trt = textGo.AddComponent<RectTransform>();
        trt.anchorMin = new Vector2(0f, 0f); trt.anchorMax = new Vector2(1f, 1f);
        trt.offsetMin = new Vector2(26f, 18f); trt.offsetMax = new Vector2(-22f, -18f);
        var txt = textGo.AddComponent<Text>();
        txt.font = font;
        txt.fontSize = 24;
        txt.lineSpacing = 1.12f;
        txt.alignment = TextAnchor.MiddleLeft;
        txt.color = new Color(0.95f, 0.90f, 0.78f, 1f);
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        txt.verticalOverflow = VerticalWrapMode.Overflow;
        txt.text = BoardText;
        txt.raycastTarget = false;
    }

    void BuildHint()
    {
        hintCanvas = new GameObject("SignHintCanvas");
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
        t.text = "按 " + K(GameAction.Interact) + " 查看";
        t.raycastTarget = false;

        hintCanvas.SetActive(false);
    }

    void Update()
    {
        // 开场苏醒/独白期间先不显示牌子；暂停/模态界面时收起（避免文字透过菜单）
        bool hide = TimeScaleHub.IsModal || IntroWake.Running;
        if (boardRoot != null && boardRoot.activeSelf == hide) boardRoot.SetActive(!hide);
        if (hide)
        {
            if (hintCanvas != null && hintCanvas.activeSelf) hintCanvas.SetActive(false);
            return;
        }
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }

        float d = Mathf.Abs(player.position.x - transform.position.x)
                + Mathf.Abs(player.position.y - transform.position.y) * 0.5f;
        bool inside = d < triggerRadius;
        bool showHint = inside && !SimpleLore.IsShowing;
        if (hintCanvas != null && showHint != hintCanvas.activeSelf) hintCanvas.SetActive(showHint);

        if (inside && KeyBinds.Down(GameAction.Interact))
            SimpleLore.Show(title, DetailLines, 7f);
    }
}
