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

    [Header("死亡倒下")]
    public float deathTilt = 84f;      // 倒下后旋转角度（没有死亡序列帧时的程序化兜底）
    public SpriteFrameAnimator deathAnim;   // 死亡序列帧（DeathFrames）
    public float deathAnimFps = 12f;
    bool deadVisual;
    float deathDir = 1f;

    [Header("开场苏醒序列帧")]
    public SpriteFrameAnimator wakeAnim;
    public bool wakeMode;          // true 时只显示 wakeAnim

    [Header("开场苏醒（IntroWake 驱动）")]
    public bool introLying;
    [Range(0f, 90f)] public float introAngle;
    public float introLift;
    Vector3 introBasePos;
    bool introBaseInit;

    [Header("序列帧")]
    public SpriteFrameAnimator walkAnim;
    public SpriteFrameAnimator runAnim;
    public SpriteFrameAnimator jumpAnim;
    public SpriteFrameAnimator fallAnim;
    public SpriteFrameAnimator landAnim;
    public SpriteFrameAnimator attackAnim;
    public SpriteFrameAnimator dashAnim;

    [Header("帧率")]
    public float walkFps = 12f;
    public float runFps  = 20f;
    public float dashFps = 30f;
    public float jumpFps = 20f;
    public float fallFps = 12f;
    public float landFps = 18f;

    PlayerController.State lastState = PlayerController.State.Idle;
    public static bool verbose = false;   // 发行版安静：逐次状态日志默认关闭

    // ---------- 攻击动作（一次性播放）----------
    float attackT;
    public float attackFps = 24f;

    /// <summary>触发一次攻击动作（播完自动回到状态动作）</summary>
    public void PlayAttack()
    {
        if (attackAnim == null) return;
        attackAnim.loop = false;
        attackAnim.fps = attackFps;
        attackT = (attackAnim.frames != null && attackAnim.frames.Length > 0
                   ? attackAnim.frames.Length : 1) / Mathf.Max(1f, attackFps);
        attackAnim.gameObject.SetActive(true);
    }

    // ---------- 受击变形（程序化，不用素材）----------
    [Header("受击")]
    public float hurtDur = 0.22f;
    public float hurtTilt = 16f;      // 后仰角度
    public float hurtSquash = 0.14f;  // 纵向压扁比例
    public float hurtStretch = 0.10f; // 横向撑开比例
    float hurtT;
    float hurtDir = 1f;
    bool hurtBaseInit;
    Vector3 hurtBase;

    /// <summary>受击：dir = 击退方向（+1 向右，-1 向左）</summary>
    public void PlayHurt(float dir)
    {
        hurtT = hurtDur;
        hurtDir = dir >= 0f ? 1f : -1f;
    }

    /// <summary>死亡姿态：true = 倒下（由 PlayerHurt 调用），dir = 倒向哪边</summary>
    public void SetDeath(bool on, float dir = 1f)
    {
        deadVisual = on;
        deathDir = dir >= 0f ? 1f : -1f;
        if (!on)
        {
            if (flipRoot != null) flipRoot.localRotation = Quaternion.identity;
            if (deathAnim != null) deathAnim.gameObject.SetActive(false);
        }
        else if (deathAnim != null)
        {
            deathAnim.loop = false;
            deathAnim.fps = deathAnimFps;
        }
    }

    void LateUpdate()
    {
        if (pc == null) return;

        // 朝向翻转：所有序列帧都是朝右画的，往左走时整体镜像
        if (flipRoot != null)
        {
            if (!hurtBaseInit) { hurtBase = flipRoot.localScale; hurtBaseInit = true; }

            float hk = 0f;
            if (hurtT > 0f)
            {
                hurtT -= Time.deltaTime;
                hk = Mathf.Clamp01(hurtT / hurtDur);
            }

            float sign = pc.facing >= 0 ? 1f : -1f;
            if (deadVisual)
            {
                flipRoot.localScale = new Vector3(sign * Mathf.Abs(hurtBase.x), Mathf.Abs(hurtBase.y), hurtBase.z);
                // 有死亡序列帧时由帧来表现倒下，不再额外旋转；没有帧才用程序化倾斜兜底
                flipRoot.localRotation = deathAnim != null
                    ? Quaternion.identity
                    : Quaternion.Euler(0f, 0f, -deathDir * deathTilt);
            }
            else
            {
                float sx = Mathf.Abs(hurtBase.x) * (1f + hurtStretch * hk);
                float sy = Mathf.Abs(hurtBase.y) * (1f - hurtSquash * hk);
                flipRoot.localScale = new Vector3(sign * sx, sy, hurtBase.z);
                flipRoot.localRotation = Quaternion.Euler(0f, 0f, -hurtDir * hurtTilt * hk);
            }

            // 开场苏醒：躺下 / 站起（IntroWake 驱动）
            if (!introBaseInit) { introBasePos = flipRoot.localPosition; introBaseInit = true; }
            if (introLying)
            {
                flipRoot.localRotation = Quaternion.Euler(0f, 0f, introAngle);
                flipRoot.localPosition = introBasePos + new Vector3(0f, introLift, 0f);
            }
            else if (introBaseInit)
            {
                flipRoot.localPosition = introBasePos;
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

        bool dashShow = dash && dashAnim != null;
        bool runLike = run || (dash && !dashShow) || climb || (!idle && !walk && !jump && !fall && !land && !dashShow);

        if (st != lastState)
        {
            if (verbose) Debug.Log($"[Visual] {lastState} -> {st}  idle={idle} walk={walk} runLike={runLike} jump={jump} fall={fall} land={land}"
                    + $"  (jumpAnim={(jumpAnim != null ? "有" : "空")})");
            lastState = st;
        }

        // 攻击动作优先
        if (attackT > 0f)
        {
            attackT -= Time.deltaTime;
            if (attackT <= 0f && attackAnim != null) attackAnim.gameObject.SetActive(false);
        }
        bool attacking = attackT > 0f && attackAnim != null;

        bool wakeShow = wakeMode && wakeAnim != null;
        bool deadShow = deadVisual && deathAnim != null;
        SetActive(idleVisual, !wakeShow && !deadShow && !attacking && idle);
        SetActive(walkAnim != null ? walkAnim.gameObject : null, !wakeShow && !deadShow && !attacking && walk);
        SetActive(runAnim  != null ? runAnim.gameObject  : null, !wakeShow && !deadShow && !attacking && runLike);
        SetActive(jumpAnim != null ? jumpAnim.gameObject : null, !wakeShow && !deadShow && !attacking && jump);
        SetActive(fallAnim != null ? fallAnim.gameObject : null, !wakeShow && !deadShow && !attacking && fall);
        SetActive(landAnim != null ? landAnim.gameObject : null, !wakeShow && !deadShow && !attacking && land);
        SetActive(dashAnim != null ? dashAnim.gameObject : null, !wakeShow && !deadShow && !attacking && dashShow);
        SetActive(attackAnim != null ? attackAnim.gameObject : null, !wakeShow && !deadShow && attacking);
        SetActive(deathAnim != null ? deathAnim.gameObject : null, !wakeShow && deadShow);
        SetActive(wakeAnim != null ? wakeAnim.gameObject : null, wakeShow);

        if (walkAnim != null) walkAnim.fps = walkFps;
        if (jumpAnim != null) jumpAnim.fps = jumpFps;
        if (fallAnim != null) fallAnim.fps = fallFps;
        if (landAnim != null) landAnim.fps = landFps;
        if (runAnim != null) runAnim.fps = dash ? dashFps : runFps;
    }

    // ---------- 调试面板（默认隐藏，F1 开关）----------
    bool showDebug;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F1)) showDebug = !showDebug;
    }

    void OnGUI()
    {
        if (!showDebug || pc == null) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold };
        var box = new GUIStyle(GUI.skin.box);
        GUILayout.BeginArea(new Rect(12, 12, 620, 460), box);
        GUILayout.Label($">>> 玩家脚底 {(GetFoot(true)):F3}   最近敌脚底 {(GetFoot(false)):F3}   差 {GetFoot(false)-GetFoot(true):+0.000;-0.000;0}", style);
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

        // 脚底对齐排查：玩家和最近敌人的世界 y
        GUILayout.Label($"玩家 y: {pc.transform.position.y:F3}", style);
        var rends = pc.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            GUILayout.Label($"玩家脚底: {b.min.y:F3}", style);
        }
        float best = 999f; string who = "-"; float bestFoot = 0f;
        foreach (var mb in FindObjectsOfType<MonoBehaviour>(true))
        {
            if (!(mb is IDamageable) || mb is PlayerHurt) continue;
            float d = Mathf.Abs(mb.transform.position.x - pc.transform.position.x);
            if (d < best)
            {
                best = d; who = mb.GetType().Name;
                var rr = mb.GetComponentsInChildren<Renderer>(true);
                if (rr.Length > 0)
                {
                    Bounds bb = rr[0].bounds;
                    foreach (var r in rr) bb.Encapsulate(r.bounds);
                    bestFoot = bb.min.y;
                }
            }
        }
        if (who != "-")
        {
            GUILayout.Label($"最近敌人: {who}  x差{best:F1}  y={bestFoot:F3}", style);
            GUILayout.Label($"差值(敌-玩): {bestFoot - (pc.transform.position.y - 0.055f):F3}", style);
        }
        GUILayout.EndArea();
    }

    float GetFoot(bool self)
    {
        Renderer[] rr;
        if (self) rr = pc.GetComponentsInChildren<Renderer>(true);
        else
        {
            MonoBehaviour best = null; float bd = 999f;
            foreach (var mb in FindObjectsOfType<MonoBehaviour>(true))
            {
                if (!(mb is IDamageable) || mb is PlayerHurt) continue;
                float d = Mathf.Abs(mb.transform.position.x - pc.transform.position.x);
                if (d < bd) { bd = d; best = mb; }
            }
            if (best == null) return 0f;
            rr = best.GetComponentsInChildren<Renderer>(true);
        }
        if (rr.Length == 0) return 0f;
        Bounds b = rr[0].bounds;
        foreach (var r in rr) b.Encapsulate(r.bounds);
        return b.min.y;
    }

    static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }
}
