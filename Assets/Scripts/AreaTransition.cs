using System.Collections;
using UnityEngine;

/// <summary>
/// 按「屏」切换：走到当前屏的右/左边缘 → 渐黑 → 角色瞬移到相邻屏的边缘 → 渐亮。
/// 相机固定在该屏中心，不跨屏滚动。
/// </summary>
public class AreaTransition : MonoBehaviour
{
    [Header("引用")]
    public Transform player;
    public CameraFollow camFollow;
    public PlayerController pc;

    [Header("分屏")]
    public float areaWidth = 19.2f;     // 一屏的世界宽度
    public int areaCount = 7;
    public float groundY = 2.70f;

    [Header("手感")]
    public float triggerMargin = 0.7f;  // 距离边缘多远触发
    public float enterOffset = 1.2f;    // 进入新屏后距离边缘多远
    public float fadeOutTime = 0.22f;
    public float fadeInTime = 0.22f;

    int current;
    bool busy;

    public int CurrentArea => current;
    public bool Busy => busy;

    /// <summary>外部（掉坑）切屏：直接跳到指定屏，不触发边缘检测</summary>
    public void ForceArea(int idx)
    {
        current = Mathf.Clamp(idx, 0, areaCount - 1);
        SnapCamera();
    }

    public void SetBusy(bool b) { busy = b; }

    [Header("隐藏区域")]
    public bool inHiddenArea;          // 在隐藏区时不检测屏幕边缘
    public float hiddenCenterX;

    /// <summary>相机直接锁到某个 x（隐藏区用）</summary>
    public void SnapCameraTo(float x)
    {
        if (camFollow != null) { camFollow.minX = x; camFollow.maxX = x; }
    }
    public float AreaWidth => areaWidth;
    public int AreaCount => areaCount;

    void Start()
    {
        if (player == null) return;
        // 用玩家起始位置反推当前屏
        current = Mathf.Clamp(Mathf.FloorToInt(player.position.x / areaWidth), 0, areaCount - 1);
        SnapCamera();
    }

    void Update()
    {
        if (busy || inHiddenArea || player == null || ScreenFader.Instance == null) return;

        float left  = current * areaWidth;
        float right = left + areaWidth;

        if (player.position.x > right - triggerMargin && current < areaCount - 1)
        {
            // 往右：进下一屏，从它的左边缘出来
            StartCoroutine(Go(current + 1, left + areaWidth + enterOffset));
        }
        else if (player.position.x < left + triggerMargin && current > 0)
        {
            // 往左：回上一屏，从它的右边缘出来
            StartCoroutine(Go(current - 1, left - enterOffset));
        }
    }

    IEnumerator Go(int next, float targetX)
    {
        busy = true;
        if (pc != null) pc.enabled = false;                 // 转场期间锁输入
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

        yield return ScreenFader.Instance.FadeOut(fadeOutTime);

        current = Mathf.Clamp(next, 0, areaCount - 1);
        SnapCamera();
        if (rb != null) rb.velocity = Vector2.zero;
        player.position = new Vector3(targetX, groundY, player.position.z);

        yield return null;                                   // 等一帧，避免相机和角色同帧跳
        yield return ScreenFader.Instance.FadeIn(fadeInTime);

        if (pc != null) pc.enabled = true;
        busy = false;
    }

    void SnapCamera()
    {
        float cx = current * areaWidth + areaWidth * 0.5f;
        if (camFollow != null)
        {
            camFollow.minX = cx;
            camFollow.maxX = cx;
        }
    }
}
