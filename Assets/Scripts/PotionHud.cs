using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 左上角（血条下方）的药瓶栏：最多 3 个药瓶图标 + 剩余数；按 H 喝一瓶回 3 血。
/// 常驻；主菜单 / 结局隐藏。图标读 Resources/Items/item_potion。
/// </summary>
public class PotionHud : MonoBehaviour
{
    static PotionHud instance;

    Image[] icons;
    Text hintText;
    int shown = -1;

    public static PotionHud Instance => instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("PotionHud");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PotionHud>();
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Build();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Build()
    {
        var canvasGo = new GameObject("PotionCanvas");
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 996;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;   // 和血条 Canvas 一致，避免缩放不一致导致重叠

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var sprite = Resources.Load<Sprite>("Items/item_potion");

        icons = new Image[Potions.Max];
        for (int i = 0; i < Potions.Max; i++)
        {
            var go = new GameObject("Potion" + i);
            go.transform.SetParent(canvasGo.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(40f, 40f);
            rt.anchoredPosition = new Vector2(24f + i * 44f, -66f);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = sprite != null ? new Color(1f, 1f, 1f, 0.16f) : new Color(0.3f, 0.28f, 0.25f, 0.4f);
            img.raycastTarget = false;
            icons[i] = img;
        }

        var tgo = new GameObject("Hint");
        tgo.transform.SetParent(canvasGo.transform, false);
        var trt = tgo.AddComponent<RectTransform>();
        trt.anchorMin = trt.anchorMax = new Vector2(0f, 1f);
        trt.pivot = new Vector2(0f, 1f);
        trt.sizeDelta = new Vector2(320f, 30f);
        trt.anchoredPosition = new Vector2(164f, -73f);
        hintText = tgo.AddComponent<Text>();
        hintText.font = font;
        hintText.fontSize = 16;
        hintText.alignment = TextAnchor.MiddleLeft;
        hintText.color = new Color(0.86f, 0.80f, 0.66f, 0.9f);
        hintText.raycastTarget = false;
        hintText.text = "";
    }

    bool HiddenScene()
    {
        var n = SceneManager.GetActiveScene().name;
        return n == "MainMenu" || n == "EndingA" || n == "EndingB";
    }

    void Update()
    {
        if (HiddenScene())
        {
            SetVisible(false);
            return;
        }
        SetVisible(true);

        if (!TimeScaleHub.IsModal && DevModeSafe() && KeyBinds.Down(GameAction.Heal))
        {
            var hurt = FindObjectOfType<PlayerHurt>();
            if (hurt != null && Potions.Use(hurt))
                Sfx.PlayPickup();
        }

        int c = Potions.Count;
        if (c != shown) Refresh(c);
    }

    static bool DevModeSafe()
    {
        // 暂停菜单开着 / 选择界面开着时不响应
        return !RewardUI.IsOpen && !ChoiceUI.IsOpen && !SettingsPanel.IsOpen;
    }

    void SetVisible(bool on)
    {
        var cg = GetComponent<CanvasGroup>();
        if (cg == null) cg = gameObject.AddComponent<CanvasGroup>();
        if (on && cg.alpha < 1f) { cg.alpha = 1f; }
        else if (!on && cg.alpha > 0f) { cg.alpha = 0f; }
    }

    void Refresh(int c)
    {
        shown = c;
        for (int i = 0; i < icons.Length; i++)
        {
            if (icons[i] == null) continue;
            bool has = i < c;
            var s = Resources.Load<Sprite>("Items/item_potion");
            icons[i].color = s != null
                ? (has ? Color.white : new Color(1f, 1f, 1f, 0.16f))
                : (has ? new Color(0.95f, 0.55f, 0.45f, 0.95f) : new Color(0.3f, 0.28f, 0.25f, 0.35f));
        }
        if (hintText != null)
            hintText.text = c > 0 ? "药瓶 " + c + " / " + Potions.Max + "　" + KeyBinds.Name(KeyBinds.Get(GameAction.Heal)) + " 喝药" : "药瓶 0 / " + Potions.Max;
    }
}
