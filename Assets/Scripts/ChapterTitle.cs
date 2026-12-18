using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 开场章节卡：黑底 + 幕布图 + 幕次文字，淡入停留再淡出。
/// 期间玩家操作被锁住。
/// </summary>
public class ChapterTitle : MonoBehaviour
{
    [Header("内容")]
    public Image art;
    public Text actText;
    public Text nameText;
    public Image black;          // 全屏黑，保证过渡干净

    [Header("节奏")]
    public float fadeIn = 0.9f;
    public float hold = 1.9f;
    public float fadeOut = 1.1f;

    public bool Done { get; private set; }
    public static bool IsPlaying;          // 幕卡播放中：暂停菜单不可打开
    bool modalPushed;

    void Start()
    {
        // 继续演出 / 死亡重开：跳过章节卡
        if (GameState.SkipChapter)
        {
            GameState.SkipChapter = false;
            Done = true;
            gameObject.SetActive(false);
            return;
        }
        IsPlaying = true;
        StartCoroutine(Play());
    }

    void OnDisable()
    {
        IsPlaying = false;
        if (modalPushed) { TimeScaleHub.PopModal(); modalPushed = false; }
    }

    IEnumerator Play()
    {
        // 等其它 Start（如 PauseMenu 的 ResetAll）先跑完，再占用模态（冻结时间/输入）
        yield return null;
        TimeScaleHub.PushModal();
        modalPushed = true;

        // 全黑 + 元素透明
        SetAlpha(black, 1f);
        SetAlpha(art, 0f);
        SetAlpha(actText, 0f);
        SetAlpha(nameText, 0f);

        yield return new WaitForSecondsRealtime(0.35f);

        // 幕布图淡入（黑幕同时略降）
        float t = 0f;
        while (t < fadeIn)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fadeIn);
            SetAlpha(art, k * 0.85f);
            SetAlpha(black, 1f - k * 0.35f);
            SetAlpha(actText, Mathf.Clamp01((k - 0.35f) / 0.65f));
            yield return null;
        }

        // 名字稍晚出现
        t = 0f;
        while (t < 0.5f)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(nameText, Mathf.Clamp01(t / 0.5f));
            yield return null;
        }

        yield return new WaitForSecondsRealtime(hold);

        // 整体淡出到黑
        t = 0f;
        while (t < fadeOut)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - Mathf.Clamp01(t / fadeOut);
            SetAlpha(art, k * 0.85f);
            SetAlpha(actText, k);
            SetAlpha(nameText, k);
            SetAlpha(black, 0.65f + (1f - k) * 0.35f);
            yield return null;
        }

        SetAlpha(black, 1f);
        yield return new WaitForSecondsRealtime(0.25f);

        // 揭幕：黑幕淡出，露出游戏
        t = 0f;
        while (t < 0.8f)
        {
            t += Time.unscaledDeltaTime;
            SetAlpha(black, 1f - Mathf.Clamp01(t / 0.8f));
            yield return null;
        }

        SetAlpha(black, 0f);
        if (modalPushed) { TimeScaleHub.PopModal(); modalPushed = false; }
        Done = true;
        IsPlaying = false;
        gameObject.SetActive(false);
    }

    static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        var c = g.color;
        c.a = a;
        g.color = c;
    }
}
