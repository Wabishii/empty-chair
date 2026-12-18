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

    /// <summary>开场苏醒/独白是否进行中（操作牌等世界提示等它结束再显示）</summary>
    public static bool Running;

    void Start()
    {
        if (GameState.SkipIntro)
        {
            GameState.SkipIntro = false;
            Running = false;
            if (sw != null) sw.introLying = false;
            enabled = false;
            return;
        }
        Running = true;

        // 锁住操作
        if (pc != null) pc.enabled = false;
        if (atk != null) atk.enabled = false;
        if (hurt != null) hurt.enabled = false;

        // 优先用苏醒序列帧（WakeFrames）；没有素材再退回程序化躺/起
        if (sw != null)
        {
            sw.wakeMode = sw.wakeAnim != null;
            if (sw.wakeAnim != null) sw.wakeAnim.paused = true;   // 先停在躺地第一帧
            if (!sw.wakeMode)
            {
                sw.introLying = true;
                sw.introAngle = 90f;
                sw.introLift = 0.30f;
            }
        }

        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        while (chapter != null && !chapter.Done) yield return null;

        yield return new WaitForSeconds(lieDelay);

        if (sw != null && sw.wakeMode && sw.wakeAnim != null)
        {
            // 播放苏醒序列帧（10fps，播完停在最后一帧）
            var wa = sw.wakeAnim;
            wa.paused = false;
            int n = (wa.frames != null ? wa.frames.Length : 1);
            float dur = Mathf.Max(0.2f, (n - 1) / Mathf.Max(1f, wa.fps));
            yield return new WaitForSeconds(dur + 0.12f);
            sw.wakeMode = false;      // 交回 Idle
        }
        else
        {
            // 程序化兜底：躺 → 撑起一半 → 站直（两段缓动）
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
        }

        yield return new WaitForSeconds(0.35f);

        if (lines != null && lines.Length > 0) SimpleLore.Show("", lines, hold);

        yield return new WaitForSeconds(0.9f);

        if (pc != null) pc.enabled = true;
        if (atk != null) atk.enabled = true;
        if (hurt != null) hurt.enabled = true;
        Running = false;
        enabled = false;
    }

    void OnDisable() { Running = false; }
}
