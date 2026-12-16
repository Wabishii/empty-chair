using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>第一幕终点：触发后黑屏 → 结算卡 → 回主菜单。</summary>
public class ActEnd : MonoBehaviour
{
    [Header("界面")]
    public CanvasGroup group;      // 整块（黑底 + 文字）
    public Text actText;
    public Text endText;
    public Text hintText;

    [Header("场景")]
    public string nextScene = "BossArena";

    [Header("节奏")]
    public float fadeOut = 1.0f;
    public float hold = 3.0f;

    bool fired;

    void Start()
    {
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (fired) return;
        if (other.GetComponentInParent<PlayerController>() == null) return;
        fired = true;
        StartCoroutine(Play());
    }

    IEnumerator Play()
    {
        Time.timeScale = 1f;

        // 黑屏
        float t = 0f;
        while (t < fadeOut)
        {
            t += Time.unscaledDeltaTime;
            if (group != null) group.alpha = Mathf.Clamp01(t / fadeOut);
            yield return null;
        }
        if (group != null) group.alpha = 1f;

        yield return new WaitForSecondsRealtime(0.4f);

        // 文字逐行出现
        yield return FadeText(actText, 0.7f);
        yield return FadeText(endText, 0.9f);
        yield return new WaitForSecondsRealtime(hold);
        yield return FadeText(hintText, 0.5f);

        // 等玩家按键或超时
        float wait = 0f;
        while (wait < 4f && !Input.anyKeyDown)
        {
            wait += Time.unscaledDeltaTime;
            yield return null;
        }

        // 三选一奖励 → 选完再进下一场景
        RewardUI.Show("幕  间 · 选择一项", () => SceneManager.LoadScene(nextScene));
    }

    IEnumerator FadeText(Text t, float dur)
    {
        if (t == null) { yield return new WaitForSecondsRealtime(dur); yield break; }
        float e = 0f;
        var c = t.color;
        while (e < dur)
        {
            e += Time.unscaledDeltaTime;
            c.a = Mathf.Clamp01(e / dur);
            t.color = c;
            yield return null;
        }
        c.a = 1f; t.color = c;
        yield return new WaitForSecondsRealtime(0.15f);
    }
}
