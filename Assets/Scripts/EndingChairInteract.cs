using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
