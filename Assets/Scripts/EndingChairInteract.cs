using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>结局 B：椅子 —— 靠近按 Y「坐下」→ 播放结局动画 → 黑屏「剧终」→ 回主菜单。</summary>
public class EndingChairInteract : MonoBehaviour
{
    public Transform player;
    public float radius = 2.2f;
    public string promptText = "按 Y 坐下";
    public string menuScene = "MainMenu";
    public string endText = "终幕　散场以后";
    public string endSub = "After the Final Curtain";
    public VideoClip endingClip;          // 结局动画（没有就退回黑屏占位）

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

        if (near && KeyBinds.Down(GameAction.Interact))
        {
            busy = true;
            if (hintCg != null) hintCg.alpha = 0f;
            StartCoroutine(PlayEnding());
        }
    }

    IEnumerator PlayEnding()
    {
        if (endingClip != null)
        {
            yield return PlayVideo();
        }
        else
        {
            // 占位：黑屏等待
            var black = EndingFx.CreateBlackOverlay();
            yield return EndingFx.Fade(black, 0f, 1f, 1.2f);
            yield return new WaitForSecondsRealtime(2.2f);
        }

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

    IEnumerator PlayVideo()
    {
        var canvasGo = new GameObject("EndingVideoCanvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1050;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        var rawGo = new GameObject("Video");
        rawGo.transform.SetParent(canvasGo.transform, false);
        var rt = rawGo.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var raw = rawGo.AddComponent<RawImage>();
        raw.raycastTarget = false;

        var tex = new RenderTexture(1920, 1080, 0);
        var vp = gameObject.AddComponent<VideoPlayer>();
        vp.playOnAwake = false;
        vp.source = VideoSource.VideoClip;
        vp.clip = endingClip;
        vp.renderMode = VideoRenderMode.RenderTexture;
        vp.targetTexture = tex;
        vp.isLooping = false;
        vp.audioOutputMode = VideoAudioOutputMode.None;
        vp.skipOnDrop = true;

        vp.Prepare();
        while (!vp.isPrepared) yield return null;
        raw.texture = tex;

        vp.Play();
        while (vp.isPlaying) yield return null;

        yield return new WaitForSecondsRealtime(0.2f);
        Destroy(canvasGo);
        Destroy(vp);
        Destroy(tex);
    }
}
