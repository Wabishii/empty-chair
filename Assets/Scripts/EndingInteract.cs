using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>结局场景用的小工具：黑幕淡入淡出、底部提示。</summary>
public static class EndingFx
{
    public static CanvasGroup CreateOverlay(string name, int order, Color col, out CanvasGroup rg)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        rg = go.AddComponent<CanvasGroup>();
        rg.alpha = 0f;
        rg.blocksRaycasts = false;

        var imgGo = new GameObject("Fill");
        imgGo.transform.SetParent(go.transform, false);
        var rt = imgGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = imgGo.AddComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
        return rg;
    }

    public static CanvasGroup CreateBlackOverlay()
    {
        CanvasGroup rg;
        CreateOverlay("EndingFadeCanvas", 1100, Color.black, out rg);
        return rg;
    }

    public static Text CreateCenterText(string text, int size, int order, out CanvasGroup rg, Color? col = null)
    {
        CanvasGroup unused;
        CreateOverlay("EndingTextCanvas", order, new Color(0, 0, 0, 0), out rg);

        var tgo = new GameObject("Text");
        tgo.transform.SetParent(rg.transform, false);
        var rt = tgo.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1200f, 100f);
        var t = tgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = col ?? new Color(0.85f, 0.82f, 0.75f);
        t.text = text;
        t.raycastTarget = false;
        return t;
    }

    public static CanvasGroup CreateHint(Text anchorPlaceholder)
    {
        CanvasGroup rg;
        CreateOverlay("HintCanvas", 1002, new Color(0, 0, 0, 0), out rg);
        return rg;
    }

    public static IEnumerator Fade(CanvasGroup cg, float from, float to, float dur)
    {
        if (cg == null) yield break;
        float t = 0f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            cg.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
            yield return null;
        }
        cg.alpha = to;
    }

    /// <summary>底部提示「按 Y ...」——直接在给定 CanvasGroup 上挂文字</summary>
    public static Text HintText(CanvasGroup hintCg, string text)
    {
        var tgo = new GameObject("HintText");
        tgo.transform.SetParent(hintCg.transform, false);
        var rt = tgo.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.12f); rt.anchorMax = new Vector2(0.5f, 0.12f);
        rt.sizeDelta = new Vector2(800f, 60f);
        var t = tgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 28;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.96f, 0.92f, 0.84f);
        t.text = text;
        t.raycastTarget = false;
        return t;
    }
}

/// <summary>结局 A：摄影机 —— 靠近按 Y 出选项：按下（轮回结局）/ 打碎（去结局 B）。</summary>
public class EndingCameraInteract : MonoBehaviour
{
    public Transform player;
    public float radius = 2.8f;
    public string promptText = "按 Y 操作摄影机";
    public string titleText = "摄  影  机";
    public string[] options = { "按  下", "打  碎" };
    public string endingBScene = "EndingB";
    public string menuScene = "MainMenu";

    bool busy;
    CanvasGroup hintCg;
    Text hintText;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        hintCg = EndingFx.CreateHint(null);
        hintText = EndingFx.HintText(hintCg, promptText);
        hintCg.alpha = 0f;
    }

    void Update()
    {
        if (player == null || busy) return;

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        bool near = dx < radius && dy < 3f;

        if (hintCg != null) hintCg.alpha = near ? 1f : 0f;

        if (near && Input.GetKeyDown(KeyCode.Y))
        {
            busy = true;
            if (hintCg != null) hintCg.alpha = 0f;
            ChoiceUI.Show(titleText, options, OnPick);
        }
    }

    void OnPick(int i)
    {
        if (i == 0) StartCoroutine(PressAndLoop());
        else StartCoroutine(BreakAndGo());
    }

    IEnumerator PressAndLoop()
    {
        var black = EndingFx.CreateBlackOverlay();
        yield return EndingFx.Fade(black, 0f, 1f, 0.6f);

        CanvasGroup txtCg;
        var t = EndingFx.CreateCenterText("轮回，仍将继续……", 40, 1101, out txtCg);
        yield return EndingFx.Fade(txtCg, 0f, 1f, 0.5f);
        yield return new WaitForSecondsRealtime(1.8f);
        yield return EndingFx.Fade(txtCg, 1f, 0f, 0.5f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }

    IEnumerator BreakAndGo()
    {
        var black = EndingFx.CreateBlackOverlay();
        yield return EndingFx.Fade(black, 0f, 1f, 0.7f);
        Time.timeScale = 1f;
        SceneManager.LoadScene(endingBScene);
    }
}

/// <summary>结局 B：椅子 —— 靠近按 Y「坐下」→ 播动画 → 黑屏 → 结束回主菜单。</summary>
public class EndingChairInteract : MonoBehaviour
{
    public Transform player;
    public float radius = 2.2f;
    public string promptText = "按 Y 坐下";
    public string menuScene = "MainMenu";
    public string endText = "剧      终";

    bool busy;
    CanvasGroup hintCg;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        hintCg = EndingFx.CreateHint(null);
        EndingFx.HintText(hintCg, promptText);
        hintCg.alpha = 0f;
    }

    void Update()
    {
        if (player == null || busy) return;

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        bool near = dx < radius && dy < 2.5f;

        if (hintCg != null) hintCg.alpha = near ? 1f : 0f;

        if (near && Input.GetKeyDown(KeyCode.Y))
        {
            busy = true;
            if (hintCg != null) hintCg.alpha = 0f;
            StartCoroutine(PlayEnding());
        }
    }

    IEnumerator PlayEnding()
    {
        // ⚠ 占位流程：坐下的动画（镜头转向观众席→转回→空椅）等美术出片后替换这里
        var black = EndingFx.CreateBlackOverlay();
        yield return EndingFx.Fade(black, 0f, 1f, 1.2f);
        yield return new WaitForSecondsRealtime(2.2f);

        CanvasGroup txtCg;
        var t = EndingFx.CreateCenterText(endText, 64, 1101, out txtCg);
        yield return EndingFx.Fade(txtCg, 0f, 1f, 0.8f);
        yield return new WaitForSecondsRealtime(2.2f);
        yield return EndingFx.Fade(txtCg, 1f, 0f, 0.6f);

        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
}
