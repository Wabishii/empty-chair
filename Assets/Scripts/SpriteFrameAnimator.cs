using UnityEngine;

/// <summary>
/// 逐帧精灵动画：按固定帧率切换 Sprite。
/// 速度直接在 Inspector 里改 fps，不用重做素材。
/// </summary>
public class SpriteFrameAnimator : MonoBehaviour
{
    public SpriteRenderer sr;
    public Sprite[] frames;
    public float fps = 14f;
    public bool loop = true;
    public bool paused;          // 暂停在当前帧（开场醒来的躺地姿势用）

    float t;
    int idx;

    void Awake()
    {
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0 && sr != null) sr.sprite = frames[0];
    }

    // 每次被 VisualSwitcher 重新启用时，从第一帧开始播
    void OnEnable()
    {
        idx = 0; t = 0f;
        if (sr == null) sr = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0 && sr != null) sr.sprite = frames[0];
    }

    void Update()
    {
        if (paused) return;
        if (frames == null || frames.Length < 2) return;
        float step = 1f / Mathf.Max(0.01f, fps);
        t += Time.deltaTime;
        while (t >= step)
        {
            t -= step;
            idx++;
            if (idx >= frames.Length) idx = loop ? 0 : frames.Length - 1;
            if (sr != null) sr.sprite = frames[idx];
        }
    }

    /// <summary>换整套动作（走路↔跑步）</summary>
    public void SetFrames(Sprite[] newFrames, float newFps)
    {
        frames = newFrames;
        fps = newFps;
        idx = 0;
        t = 0f;
        if (sr != null && frames != null && frames.Length > 0) sr.sprite = frames[0];
    }
}
