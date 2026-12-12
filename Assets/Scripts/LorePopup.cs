using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 叙事文字弹出：屏幕下方淡入一块文字面板，停留几秒后淡出。
/// 拾取物品、进入特殊区域时调用。
/// </summary>
public class LorePopup : MonoBehaviour
{
    public static LorePopup Instance;

    public CanvasGroup group;
    public Text titleText;
    public Text bodyText;

    [Header("时间")]
    public float fadeIn = 0.25f;
    public float holdTime = 4.0f;
    public float fadeOut = 0.5f;

    Coroutine running;

    void Awake()
    {
        Instance = this;
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Show(string title, string[] lines)
    {
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run(title, lines));
    }

    IEnumerator Run(string title, string[] lines)
    {
        if (titleText != null) titleText.text = title ?? "";
        if (bodyText != null) bodyText.text = lines == null ? "" : string.Join("\n", lines);

        yield return Fade(0f, 1f, fadeIn);
        yield return new WaitForSeconds(holdTime);
        yield return Fade(1f, 0f, fadeOut);
        running = null;
    }

    IEnumerator Fade(float from, float to, float dur)
    {
        if (group == null) yield break;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            group.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / Mathf.Max(0.01f, dur)));
            yield return null;
        }
        group.alpha = to;
    }
}
