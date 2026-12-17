using System.Collections;
using UnityEngine;

/// <summary>
/// 按「房间」切换：走到房间的右/左边缘 → 渐黑 → 角色瞬移到相邻房间的边缘 → 渐亮。
/// 房间宽 25.2 单位，相机视野 19.2 单位，所以相机可以在房间内平移 6 单位。
/// </summary>
public class AreaTransition : MonoBehaviour
{
    [Header("引用")]
    public Transform player;
    public CameraFollow camFollow;
    public PlayerController pc;

    [Header("分屏")]
    public float areaWidth = 25.2f;     // 一个房间的世界宽度（= 一张 21:9 背景）
    public float cameraWidth = 19.2f;   // 相机视野宽度
    public int areaCount = 6;
    public float groundY = 2.70f;
    public float mainCamY = 6.48f;      // 主路径相机中心 y
    public float hiddenCamY = 5.929f;   // 隐藏区相机中心 y（背景 floorFrac 0.201）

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
    /// <summary>相机立刻贴到玩家（消除切屏/出入隐藏区时的滑屏），在瞬移之后调用</summary>
    public void SnapCameraToPlayer()
    {
        if (camFollow == null || player == null) return;
        float cx = Mathf.Clamp(player.position.x, camFollow.minX, camFollow.maxX);
        float cy = camFollow.offset.y + groundY;
        camFollow.SnapTo(new Vector3(cx, cy, 0f));
    }

    /// <summary>切换相机高度：隐藏区和主路径的背景 floorFrac 不同，必须换</summary>
    public void ApplyCamY(bool hidden)
    {
        if (camFollow == null) return;
        float y = hidden ? hiddenCamY : mainCamY;
        camFollow.offset = new Vector2(camFollow.offset.x, y - groundY);
        camFollow.minY = y;
        camFollow.maxY = y;
    }

    public float AreaWidth => areaWidth;
    public int AreaCount => areaCount;

    void Start()
    {
        if (player == null) return;

        // 死亡重开 / 继续演出：直接落到记录的房间起点
        if (GameState.PendingRoom >= 0)
        {
            int r = Mathf.Clamp(GameState.PendingRoom, 0, areaCount - 1);
            GameState.PendingRoom = -1;
            current = r;
            var rbStart = player.GetComponent<Rigidbody2D>();
            if (rbStart != null) rbStart.velocity = Vector2.zero;
            player.position = new Vector3(r * areaWidth + enterOffset, groundY, player.position.z);
            SnapCamera();
            SnapCameraToPlayer();
            Debug.Log($"[Area] 从记录房间 {r} 开始");
            return;
        }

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
        Debug.Log($"[Area] 切屏 {current} -> {next} (player.x={player.position.x:F1})");
        if (pc != null) pc.enabled = false;                 // 转场期间锁输入
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

        yield return ScreenFader.Instance.FadeOut(fadeOutTime);

        current = Mathf.Clamp(next, 0, areaCount - 1);
        SnapCamera();
        if (rb != null) rb.velocity = Vector2.zero;
        player.position = new Vector3(targetX, groundY, player.position.z);
        SnapCameraToPlayer();

        yield return null;                                   // 等一帧，避免相机和角色同帧跳
        yield return ScreenFader.Instance.FadeIn(fadeInTime);

        if (pc != null) pc.enabled = true;
        busy = false;
    }

    void SnapCamera()
    {
        float cx = current * areaWidth + areaWidth * 0.5f;
        // 背景比相机宽，相机可以在房间内平移，但不会露出背景外的空白
        float pan = Mathf.Max(0f, (areaWidth - cameraWidth) * 0.5f);
        if (camFollow != null)
        {
            camFollow.minX = cx - pan;
            camFollow.maxX = cx + pan;
        }
    }
}
