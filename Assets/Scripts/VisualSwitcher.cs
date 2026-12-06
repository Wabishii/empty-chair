using UnityEngine;

/// <summary>
/// 视觉切换：
///   Idle  → 静态立绘
///   Walk  → 走路序列帧
///   Run   → 跑步序列帧
///   Dash  → 跑步序列帧（加速）
///   Jump  → 起跳序列帧（播完停在最后一帧，交给 Fall 接）
///   Fall  → 下落序列帧（循环）
///   Land  → 落地序列帧（一次性）
///   Climb → 走路序列帧（暂无素材）
/// </summary>
public class VisualSwitcher : MonoBehaviour
{
    public PlayerController pc;
    public GameObject idleVisual;
    [Tooltip("视觉根节点，按朝向翻转 scale.x")]
    public Transform flipRoot;

    [Header("序列帧")]
    public SpriteFrameAnimator walkAnim;
    public SpriteFrameAnimator runAnim;
    public SpriteFrameAnimator jumpAnim;
    public SpriteFrameAnimator fallAnim;
    public SpriteFrameAnimator landAnim;

    [Header("帧率")]
    public float walkFps = 12f;
    public float runFps  = 20f;
    public float dashFps = 30f;
    public float jumpFps = 20f;
    public float fallFps = 12f;
    public float landFps = 18f;

    PlayerController.State lastState = PlayerController.State.Idle;

    void LateUpdate()
    {
        if (pc == null) return;

        // 朝向翻转：所有序列帧都是朝右画的，往左走时整体镜像
        if (flipRoot != null)
        {
            var sc = flipRoot.localScale;
            float mag = Mathf.Abs(sc.x);
            float want = (pc.facing >= 0 ? 1f : -1f) * mag;
            if (!Mathf.Approximately(sc.x, want))
            {
                sc.x = want;
                flipRoot.localScale = sc;
            }
        }

        var st = pc.state;

        bool idle = st == PlayerController.State.Idle;
        bool walk = st == PlayerController.State.Walk;
        bool jump = st == PlayerController.State.Jump;
        bool fall = st == PlayerController.State.Fall;
        bool land = st == PlayerController.State.Land;
        bool run  = st == PlayerController.State.Run;
        bool dash = st == PlayerController.State.Dash;
        bool climb= st == PlayerController.State.Climb;

        // 没有对应素材时回退
        if (jump && jumpAnim == null) jump = false;
        if (fall && fallAnim == null) fall = false;
        if (land && landAnim == null) land = false;

        bool runLike = run || dash || climb || (!idle && !walk && !jump && !fall && !land);

        if (st != lastState)
        {
            Debug.Log($"[Visual] {lastState} -> {st}  idle={idle} walk={walk} runLike={runLike} jump={jump} fall={fall} land={land}"
                    + $"  (jumpAnim={(jumpAnim != null ? "有" : "空")})");
            lastState = st;
        }

        SetActive(idleVisual, idle);
        SetActive(walkAnim != null ? walkAnim.gameObject : null, walk);
        SetActive(runAnim  != null ? runAnim.gameObject  : null, runLike);
        SetActive(jumpAnim != null ? jumpAnim.gameObject : null, jump);
        SetActive(fallAnim != null ? fallAnim.gameObject : null, fall);
        SetActive(landAnim != null ? landAnim.gameObject : null, land);

        if (walkAnim != null) walkAnim.fps = walkFps;
        if (jumpAnim != null) jumpAnim.fps = jumpFps;
        if (fallAnim != null) fallAnim.fps = fallFps;
        if (landAnim != null) landAnim.fps = landFps;
        if (runAnim != null) runAnim.fps = dash ? dashFps : runFps;
    }

    // ---------- 临时调试面板 ----------
    void OnGUI()
    {
        if (pc == null) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        var box = new GUIStyle(GUI.skin.box);
        GUILayout.BeginArea(new Rect(12, 12, 520, 260), box);
        GUILayout.Label($"State : {pc.state}", style);
        GUILayout.Label($"速度  : ({pc.velocity.x:F2}, {pc.velocity.y:F2})", style);
        GUILayout.Label($"地面  : {pc.Grounded}", style);
        GUILayout.Label($"Idle  : {(idleVisual != null && idleVisual.activeSelf)}", style);
        GUILayout.Label($"Walk  : {(walkAnim != null && walkAnim.gameObject.activeSelf)}", style);
        GUILayout.Label($"Run   : {(runAnim != null && runAnim.gameObject.activeSelf)}", style);
        GUILayout.Label($"Jump  : {(jumpAnim != null && jumpAnim.gameObject.activeSelf)}"
                        + (jumpAnim != null && jumpAnim.sr != null && jumpAnim.sr.sprite != null
                            ? $"  sprite={jumpAnim.sr.sprite.name}" : "  sprite=空"), style);
        GUILayout.Label($"Fall  : {(fallAnim != null && fallAnim.gameObject.activeSelf)}", style);
        GUILayout.Label($"Land  : {(landAnim != null && landAnim.gameObject.activeSelf)}", style);
        GUILayout.EndArea();
    }

    static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }
}
