// ============================================================
//  BossPhaseFX.cs —— 转阶段演出
//  BossPaper 换阶段时调用 Play(phase)：
//    1. 顿帧（timeScale 短暂降到 0.25）
//    2. 镜头震动 0.9 秒
//    3. 全局灯由暖黄压成血红，再缓慢恢复
//    4. 全屏红闪一下
//  全部用不受 timeScale 影响的时间计时，顿帧不会把演出卡住。
// ============================================================
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class BossPhaseFX : MonoBehaviour
{
    public float hitStopTime = 0.22f;     // 顿帧时长
    public float hitStopScale = 0.25f;    // 顿帧时的时间缩放
    public float shakeTime = 0.9f;
    public float shakeAmp = 0.28f;
    public float redHold = 1.1f;          // 灯保持血红的时长
    public Color phaseColor = new Color(1f, 0.22f, 0.18f);

    Camera cam;
    Light2D globalLight;
    Color lightBase;
    SpriteRenderer flash;
    Coroutine running;

    void Awake()
    {
        cam = Camera.main;
        if (cam == null) cam = FindObjectOfType<Camera>();
        foreach (var l in FindObjectsOfType<Light2D>())
            if (l.lightType == Light2D.LightType.Global) { globalLight = l; break; }
        if (globalLight != null) lightBase = globalLight.color;
    }

    /// <summary>三阶段的招式：胸口灯爆闪一下（全屏一闪 + 灯瞬间拉亮）</summary>
    public void Blink()
    {
        StartCoroutine(BlinkRoutine());
    }

    IEnumerator BlinkRoutine()
    {
        EnsureFlash();
        float baseI = globalLight != null ? globalLight.intensity : 1f;
        float t = 0f;
        const float dur = 0.28f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / dur;
            if (flash != null) flash.color = new Color(1f, 0.97f, 0.85f, 0.75f * k * k);
            if (globalLight != null) globalLight.intensity = baseI + 2.2f * k;
            yield return null;
        }
        if (flash != null) flash.color = new Color(1f, 1f, 1f, 0f);
        if (globalLight != null) globalLight.intensity = baseI;
    }

    /// <summary>三阶段：全场熄灯，只留舞台灯，再猛然亮回来（配一次震屏）</summary>
    public void Blackout(float hold = 1.0f)
    {
        StartCoroutine(BlackoutRoutine(hold));
    }

    IEnumerator BlackoutRoutine(float hold)
    {
        EnsureFlash();
        if (globalLight == null) yield break;
        float baseI = globalLight.intensity;

        // 暗下来
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            globalLight.intensity = Mathf.Lerp(baseI, 0.05f, t / 0.35f);
            yield return null;
        }
        globalLight.intensity = 0.05f;

        // 黑着等
        t = 0f;
        while (t < hold) { t += Time.unscaledDeltaTime; yield return null; }

        // 爆亮回来
        t = 0f;
        while (t < 0.12f)
        {
            t += Time.unscaledDeltaTime;
            float k = t / 0.12f;
            globalLight.intensity = Mathf.Lerp(0.05f, baseI * 1.8f, k);
            if (flash != null) flash.color = new Color(1f, 0.98f, 0.9f, 0.5f * (1f - k));
            yield return null;
        }
        globalLight.intensity = baseI;
        if (flash != null) flash.color = new Color(1f, 1f, 1f, 0f);
    }

    public void Play(int phase)
    {
        Sfx.PlayBossPhase();
        if (running != null) StopCoroutine(running);
        running = StartCoroutine(Run(phase));
    }

    IEnumerator Run(int phase)
    {
        // 1) 顿帧
        float t0 = Time.realtimeSinceStartup;
        if (hitStopTime > 0f)
        {
            TimeScaleHub.PushSlow(hitStopScale);
            while (Time.realtimeSinceStartup - t0 < hitStopTime) yield return null;
            TimeScaleHub.PopSlow(hitStopScale);
        }

        // 2) 红闪 + 镜头震动 + 灯变色，同时进行
        StartCoroutine(Flash());
        yield return Shake();

        // 3) 灯慢慢恢复
        if (globalLight != null)
        {
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 0.6f)
            {
                globalLight.color = Color.Lerp(phaseColor, lightBase, (Time.realtimeSinceStartup - start) / 0.6f);
                yield return null;
            }
            globalLight.color = lightBase;
        }
        running = null;
    }

    IEnumerator Shake()
    {
        if (cam == null) yield break;
        Transform ct = cam.transform;
        Vector3 basePos = ct.localPosition;

        // 顺便把灯压成血红
        if (globalLight != null)
        {
            float start = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - start < 0.25f)
            {
                globalLight.color = Color.Lerp(lightBase, phaseColor, (Time.realtimeSinceStartup - start) / 0.25f);
                yield return null;
            }
            globalLight.color = phaseColor;
        }

        float t = 0f;
        while (t < shakeTime)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / shakeTime;
            float a = shakeAmp * k * k;
            ct.localPosition = basePos + new Vector3(
                (Mathf.PerlinNoise(Time.realtimeSinceStartup * 26f, 0f) - 0.5f) * 2f * a,
                (Mathf.PerlinNoise(0f, Time.realtimeSinceStartup * 26f) - 0.5f) * 2f * a, 0f);
            if (globalLight != null) globalLight.color = phaseColor;
            yield return null;
        }
        ct.localPosition = basePos;
        yield return new WaitForSecondsRealtime(redHold);
    }

    IEnumerator Flash()
    {
        EnsureFlash();
        if (flash == null) yield break;
        float t = 0f;
        const float dur = 0.35f;
        while (t < dur)
        {
            t += Time.unscaledDeltaTime;
            float k = 1f - t / dur;
            flash.color = new Color(phaseColor.r, phaseColor.g, phaseColor.b, 0.55f * k * k);
            yield return null;
        }
        flash.color = new Color(1f, 1f, 1f, 0f);
    }

    void EnsureFlash()
    {
        if (flash != null || cam == null) return;
        var go = new GameObject("PhaseFlash");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 1.2f);   // 相机前方
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        var sp = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        flash = go.AddComponent<SpriteRenderer>();
        flash.sprite = sp;
        flash.sortingOrder = 900;
        flash.color = new Color(1f, 1f, 1f, 0f);
        // 铺满画面
        float h = cam.orthographicSize * 2f;
        float w = h * cam.aspect;
        go.transform.localScale = new Vector3(w, h, 1f);
    }
}


