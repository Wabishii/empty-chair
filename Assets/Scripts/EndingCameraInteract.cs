using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
    public NpcDialogue npc;              // 结局 A 的看守：没听过他说话就不让直接操作摄影机

    bool busy;
    CanvasGroup hintCg;
    Text hintText;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;

        hintCg = EndingFx.CreateHint(null);
        hintText = EndingFx.HintText(hintCg, promptText.Replace("Y", KeyBinds.Name(KeyBinds.Get(GameAction.Interact))));
        hintCg.alpha = 0f;
    }

    void Update()
    {
        if (player == null || busy) return;

        float dx = Mathf.Abs(player.position.x - transform.position.x);
        float dy = Mathf.Abs(player.position.y - transform.position.y);
        bool near = dx < radius && dy < 3f;

        if (hintCg != null) hintCg.alpha = near ? 1f : 0f;

        if (near && KeyBinds.Down(GameAction.Interact))
        {
            if (npc != null && !npc.HasBeenRead)
            {
                SimpleLore.Show("", new[] { "……先听听旁边那位老人说些什么吧。" }, 2.2f);
                return;
            }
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
        var t = EndingFx.CreateCenterText("长廊里再次响起了脚步声，经过门口时，依旧少了一拍。", 40, 1101, out txtCg);
        yield return EndingFx.Fade(txtCg, 0f, 1f, 0.5f);
        yield return new WaitForSecondsRealtime(1.8f);
        yield return EndingFx.Fade(txtCg, 1f, 0f, 0.5f);

        GameState.ClearAll();          // 按下摄影机：轮回重启，清掉本轮进度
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
