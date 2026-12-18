using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>结局 B：椅子 —— 靠近按 Y「坐下」→ 黑屏显示剧情文本 → 「终幕 散场以后」→ 回主菜单。</summary>
public class EndingChairInteract : MonoBehaviour
{
    public Transform player;
    public float radius = 2.2f;
    public string promptText = "按 Y 坐下";
    public string menuScene = "MainMenu";
    public string endText = "终幕　散场以后";
    public string endSub = "After the Final Curtain";

    [Header("坐下后黑屏显示的剧情文本")]
    [TextArea]
    public string[] storyLines = new[]
    {
        "她打碎了摄影机，这日复一日的剧演得到了终结。",
        "可逝去的人不会复活，他们的灵魂是否能真正得到安息呢？",
    };

    bool busy;
    CanvasGroup hintCg;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        hintCg = EndingFx.CreateHint(null);
        EndingFx.HintText(hintCg, promptText.Replace("Y", KeyBinds.Name(KeyBinds.Get(GameAction.Interact))));
        hintCg.alpha = 0f;
    }

    void Update()
    {
        if (player == null || busy) return;

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        bool near = dx < radius && dy < 2.5f;

        if (hintCg != null) hintCg.alpha = near ? 1f : 0f;

        if (near && KeyBinds.Down(GameAction.Interact))
        {
            busy = true;
            if (hintCg != null) hintCg.alpha = 0f;
            StartCoroutine(PlayEnding());
        }
    }

    IEnumerator PlayEnding()
    {
        // 黑屏
        var black = EndingFx.CreateBlackOverlay();
        yield return EndingFx.Fade(black, 0f, 1f, 1.2f);
        yield return new WaitForSecondsRealtime(0.6f);

        // 剧情文本
        if (storyLines != null && storyLines.Length > 0)
        {
            CanvasGroup storyCg;
            var st = EndingFx.CreateCenterText(string.Join("\n", storyLines), 40, 1101, out storyCg);
            st.rectTransform.sizeDelta = new Vector2(1560f, 420f);
            yield return EndingFx.Fade(storyCg, 0f, 1f, 1.0f);
            yield return new WaitForSecondsRealtime(4.2f);
            yield return EndingFx.Fade(storyCg, 1f, 0f, 0.9f);
            yield return new WaitForSecondsRealtime(0.4f);
        }

        // 终幕标题
        CanvasGroup txtCg;
        var t = EndingFx.CreateCenterText(endText, 64, 1101, out txtCg);
        t.rectTransform.anchoredPosition = new Vector2(0f, 24f);
        CanvasGroup subCg = null;
        if (!string.IsNullOrEmpty(endSub))
        {
            var sub = EndingFx.CreateCenterText(endSub, 30, 1101, out subCg, new Color(0.80f, 0.70f, 0.56f));
            sub.rectTransform.anchoredPosition = new Vector2(0f, -52f);
        }
        yield return EndingFx.Fade(txtCg, 0f, 1f, 0.8f);
        if (subCg != null) subCg.alpha = 1f;
        yield return new WaitForSecondsRealtime(2.2f);
        yield return EndingFx.Fade(txtCg, 1f, 0f, 0.6f);

        GameState.ClearAll();          // 剧终：本轮结束
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }
}
