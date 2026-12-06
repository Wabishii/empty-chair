using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 全屏黑幕，用于场景切换。
/// 由生成器创建一个全屏 Canvas + Image，alpha 从 0 到 1。
/// </summary>
public class ScreenFader : MonoBehaviour
{
    public static ScreenFader Instance;

    public Image cover;

    void Awake()
    {
        Instance = this;
        if (cover != null)
        {
            var c = cover.color; c.a = 0f; cover.color = c;
            cover.raycastTarget = false;
        }
    }

    void OnDestroy() { if (Instance == this) Instance = null; }

    public bool IsBusy { get; private set; }

    public IEnumerator FadeOut(float duration)
    {
        IsBusy = true;
        yield return Fade(0f, 1f, duration);
    }

    public IEnumerator FadeIn(float duration)
    {
        yield return Fade(1f, 0f, duration);
        IsBusy = false;
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        if (cover == null) yield break;
        float t = 0f;
        var c = cover.color;
        while (t < duration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(from, to, Mathf.Clamp01(t / Mathf.Max(0.01f, duration)));
            cover.color = c;
            yield return null;
        }
        c.a = to; cover.color = c;
    }
}
