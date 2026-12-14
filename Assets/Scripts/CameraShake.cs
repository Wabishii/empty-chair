using UnityEngine;

/// <summary>
/// 屏幕抖动：在所有相机逻辑之后叠加一个随机位移。
/// 用 unscaledDeltaTime，这样顿帧（timeScale=0.05）期间抖动依然有力。
/// </summary>
[DefaultExecutionOrder(200)]   // 必须晚于 CameraFollow(默认 0)
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance;

    float amp, dur, t;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    /// <summary>触发抖动。amp 单位=世界单位，dur 秒</summary>
    public void Shake(float amplitude, float duration)
    {
        // 取较强的一次，不叠加（避免连续命中抖成地震）
        if (amplitude >= amp * (t > 0 ? t / dur : 0f))
        {
            amp = amplitude;
            dur = duration;
            t = duration;
        }
    }

    void LateUpdate()
    {
        if (t <= 0f)
        {
            if (transform.rotation != Quaternion.identity)
                transform.rotation = Quaternion.identity;
            return;
        }

        t -= Time.unscaledDeltaTime;
        if (t <= 0f)
        {
            transform.rotation = Quaternion.identity;
            return;
        }

        float k = Mathf.Clamp01(t / dur);
        float f = k * k;                       // 平方衰减，收尾干脆
        float a = amp * f;

        // 圆形随机 + 轻微旋转，比纯位移更有冲击感
        float ang = Random.value * Mathf.PI * 2f;
        Vector3 off = new Vector3(Mathf.Cos(ang) * a, Mathf.Sin(ang) * a, 0f);

        transform.position += off;
        transform.rotation = Quaternion.Euler(0f, 0f, (Random.value - 0.5f) * a * 6f);
    }
}
