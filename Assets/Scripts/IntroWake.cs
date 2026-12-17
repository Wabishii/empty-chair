using System.Collections;
using UnityEngine;

/// <summary>
/// 第一幕开场：章节卡播完后，主角躺在地上，慢慢苏醒、站起来；随后说开场独白，再交还操作。
/// 继续演出 / 死亡重开时（GameState.SkipIntro）直接跳过。
/// </summary>
public class IntroWake : MonoBehaviour
{
    public ChapterTitle chapter;
    public VisualSwitcher sw;
    public PlayerController pc;
    public PlayerAttack atk;
    public PlayerHurt hurt;
    public string[] lines;
    public float hold = 5.5f;

    [Header("节奏")]
    public float lieDelay = 0.45f;
    public float wakeDur = 1.6f;

    void Start()
    {
        if (GameState.SkipIntro)
        {
            GameState.SkipIntro = false;
            if (sw != null) sw.introLying = false;
            enabled = false;
            return;
        }

        // 锁住操作
        if (pc != null) pc.enabled = false;
        if (atk != null) atk.enabled = false;
        if (hurt != null) hurt.enabled = false;

        // 躺下（头朝左、脸朝上）
        if (sw != null)
        {
            sw.introLying = true;
            sw.introAngle = 90f;
            sw.introLift = 0.30f;
        }

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        while (chapter != null && !chapter.Done) yield return null;

        yield return new WaitForSeconds(lieDelay);

        // 躺 → 撑起一半 → 站直（两段缓动）
        float t = 0f;
        while (t < wakeDur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / wakeDur);
            float a;
            if (k < 0.5f)
                a = 90f - 90f * 0.55f * Mathf.SmoothStep(0f, 1f, k / 0.5f);
            else
                a = 90f - 90f * (0.55f + 0.45f * Mathf.SmoothStep(0f, 1f, (k - 0.5f) / 0.5f));

            if (sw != null)
            {
                sw.introAngle = Mathf.Max(0f, a);
                sw.introLift = 0.30f * Mathf.Sin(sw.introAngle * Mathf.Deg2Rad);
            }
            yield return null;
        }

        if (sw != null)
        {
            sw.introAngle = 0f;
            sw.introLift = 0f;
            sw.introLying = false;
        }

        yield return new WaitForSeconds(0.35f);

        if (lines != null && lines.Length > 0) SimpleLore.Show("", lines, hold);

        yield return new WaitForSeconds(0.9f);

        if (pc != null) pc.enabled = true;
        if (atk != null) atk.enabled = true;
        if (hurt != null) hurt.enabled = true;
        enabled = false;
    }
}
