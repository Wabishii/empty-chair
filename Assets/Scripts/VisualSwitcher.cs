using UnityEngine;

/// <summary>
/// 视觉切换：
///   Idle  → 静态立绘
///   Walk  → 走路序列帧
///   Run/Dash/Jump/Fall/Climb → 跑步序列帧（其余状态暂无素材，先用跑步顶上）
/// </summary>
public class VisualSwitcher : MonoBehaviour
{
    public PlayerController pc;
    public GameObject idleVisual;
    public SpriteFrameAnimator walkAnim;
    public SpriteFrameAnimator runAnim;

    [Header("帧率")]
    public float walkFps = 12f;
    public float runFps  = 20f;
    public float dashFps = 30f;
    public float airFps  = 20f;

    void LateUpdate()
    {
        if (pc == null) return;
        var st = pc.state;

        bool idle = st == PlayerController.State.Idle;
        bool walk = st == PlayerController.State.Walk;
        bool run  = !idle && !walk;

        SetActive(idleVisual, idle);
        SetActive(walkAnim != null ? walkAnim.gameObject : null, walk);
        SetActive(runAnim  != null ? runAnim.gameObject  : null, run);

        if (walkAnim != null) walkAnim.fps = walkFps;
        if (runAnim != null)
        {
            if (st == PlayerController.State.Dash) runAnim.fps = dashFps;
            else if (st == PlayerController.State.Run) runAnim.fps = runFps;
            else runAnim.fps = airFps;
        }
    }

    static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }
}
