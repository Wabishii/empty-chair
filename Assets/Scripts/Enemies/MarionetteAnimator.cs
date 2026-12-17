// ============================================================
//  MarionetteAnimator.cs —— 提线木偶的程序化动画
//  挂在 Marionette 根节点上（MarionetteRigBuilder 生成的层级）
//  按骨头算角度，不用 Animation Clip：
//    Idle     被线吊着的钟摆晃动
//    Attack   三连挥臂（右 → 左 → 右），每下都有抬手 → 挥出 → 收
//    Collapse 断线：所有关节失去张力，整只往下瘫
//  对外接口：PlayAttack() / Collapse() / ResetPose()
// ============================================================
using System.Collections;
using UnityEngine;

public class MarionetteAnimator : MonoBehaviour
{
    public enum State { Idle, Attack, Collapse, Dead }

    [Header("骨头（留空则按名字自动找）")]
    public Transform hip;
    public Transform chest;
    public Transform head;
    public Transform shoulderL;
    public Transform shoulderR;
    public Transform elbowL;
    public Transform elbowR;
    public Transform hipL;
    public Transform hipR;
    public Transform kneeL;
    public Transform kneeR;

    [Header("待机")]
    public float swayAmp = 3.5f;      // 整体摆动角度
    public float swaySpeed = 0.9f;
    public float armSwayAmp = 4f;     // 手臂拖拽幅度

    [Header("挥臂（重劈，不是风车）")]
    public int hitCount = 2;          // 一次攻击挥几下
    public float windup = 0.24f;      // 抬手
    public float hold = 0.07f;        // 举到顶后停一下（让人看见要打了）
    public float strike = 0.08f;      // 砸下去
    public float impactHold = 0.09f;  // 命中定格 + 震颤
    public float recover = 0.26f;     // 收回
    public float windupAngle = -100f; // 抬手角度（负 = 往后上，要够大才举过头顶）
    public float strikeAngle = 45f;   // 挥出角度（正 = 往前下）
    public float bodyLean = 7f;       // 身体跟着压上去的幅度

    [Header("断线")]
    public float collapseTime = 0.55f;
    public float sagAngle = 30f;      // 瘫下来的角度

    [Header("调试")]
    public bool debugKeys = false;    // 只在编辑器里手动打开（J/K/L）

    [Header("移动")]
    public float walkSpeed01;       // 0 = 站住，1 = 全速（AI 每帧写）
    public float walkFreq = 7f;     // 每秒步数
    public float stepAngle = 22f;   // 腿摆角度

    public State state = State.Idle;

    // ---- 运行时 ----
    struct BoneState { public Transform t; public Quaternion baseRot; }
    BoneState[] _bones;

    float t;
    float walkPhase;
    int swingIndex;
    bool attacking;

    void Awake()
    {
        if (hip == null) hip = FindBone("Hip");
        if (chest == null) chest = FindBone("Chest");
        if (head == null) head = FindBone("head");
        if (shoulderL == null) shoulderL = FindBone("ShoulderL");
        if (shoulderR == null) shoulderR = FindBone("ShoulderR");
        if (elbowL == null) elbowL = FindBone("ElbowL", false);
        if (elbowR == null) elbowR = FindBone("ElbowR", false);
        if (hipL == null) hipL = FindBone("HipL");
        if (hipR == null) hipR = FindBone("HipR");
        if (kneeL == null) kneeL = FindBone("KneeL", false);
        if (kneeR == null) kneeR = FindBone("KneeR", false);

        // 老场景里已有的实例，新加的参数会是 0，补默认值，避免攻击节奏变成 0 秒
        if (hitCount <= 0) hitCount = 2;
        if (windup <= 0.01f) windup = 0.24f;
        if (hold < 0f) hold = 0.07f;
        if (strike <= 0.01f) strike = 0.08f;
        if (impactHold < 0f) impactHold = 0.09f;
        if (recover <= 0.01f) recover = 0.26f;
        if (bodyLean <= 0.01f) bodyLean = 7f;
        var all = new Transform[] { hip, chest, head, shoulderL, shoulderR, elbowL, elbowR, hipL, hipR, kneeL, kneeR };
        _bones = new BoneState[all.Length];
        for (int i = 0; i < all.Length; i++)
            _bones[i] = new BoneState { t = all[i], baseRot = all[i] != null ? all[i].localRotation : Quaternion.identity };
    }

    Transform FindBone(string n, bool required = true)
    {
        foreach (var tr in GetComponentsInChildren<Transform>(true))
            if (tr.name == n) return tr;
        if (required) Debug.LogWarning("[MarionetteAnimator] 找不到骨头：" + n);
        return null;
    }

    void Update()
    {
#if UNITY_EDITOR
        if (debugKeys)
        {
            if (Input.GetKeyDown(KeyCode.J)) PlayAttack();
            if (Input.GetKeyDown(KeyCode.K)) Collapse();
            if (Input.GetKeyDown(KeyCode.L)) ResetPose();
        }
#endif

        t += Time.deltaTime;

        switch (state)
        {
            case State.Idle: TickIdle(); break;
            case State.Attack: TickAttack(); break;
            case State.Collapse: TickCollapse(); break;
        }
    }

    // ---------------- 对外接口 ----------------
    public void PlayAttack()
    {
        if (state == State.Collapse || state == State.Dead) return;
        state = State.Attack;
        t = 0f;
        attacking = true;
        swingIndex = 0;
    }

    public void Collapse()
    {
        if (state == State.Dead) return;
        state = State.Collapse;
        t = 0f;
        attacking = false;
    }

    public void ResetPose()
    {
        state = State.Idle;
        t = 0f;
        attacking = false;
        if (_bones != null)
            foreach (var b in _bones)
                if (b.t != null) b.t.localRotation = b.baseRot;
    }

    public bool IsAttacking => attacking;

    // ---------------- 待机：钟摆 ----------------
    void TickIdle()
    {
        float speed = Mathf.Clamp01(walkSpeed01);
        if (speed > 0.01f)
        {
            // 走路：两条腿交替前后摆，身体跟着上下颠
            walkPhase += Time.deltaTime * walkFreq * Mathf.Max(0.5f, speed);
            float sw = Mathf.Sin(walkPhase);
            SetZ(hipL, -sw * stepAngle * speed);
            SetZ(hipR, sw * stepAngle * speed);
            SetZ(shoulderL, -sw * 20f * speed);
            SetZ(shoulderR, sw * 45f * speed);   // 远侧手臂摆幅更大：它被躯干挡着一半，小幅度看不出来
            SetZ(hip, 3f * speed);
            SetZ(chest, -2f * speed);
            SetZ(head, sw * 1.5f * speed);
            return;
        }

        float s = Mathf.Sin(Time.time * swaySpeed);
        float s2 = Mathf.Sin(Time.time * swaySpeed * 0.63f + 1.2f);

        SetZ(hip, s * swayAmp * 0.4f);
        SetZ(chest, -s * swayAmp * 0.3f);
        SetZ(head, s2 * 1.6f);

        // 手臂被线拽着，比身体慢半拍
        float lag = Mathf.Sin(Time.time * swaySpeed - 0.9f);
        SetZ(shoulderL, lag * armSwayAmp);
        SetZ(shoulderR, -lag * armSwayAmp);
        SetZ(elbowL, Mathf.Sin(Time.time * swaySpeed - 1.5f) * 2f);
        SetZ(elbowR, -Mathf.Sin(Time.time * swaySpeed - 1.5f) * 2f);

        SetZ(hipL, 0f); SetZ(hipR, 0f);
        SetZ(kneeL, Mathf.Sin(Time.time * 0.7f) * 1.2f);
        SetZ(kneeR, -Mathf.Sin(Time.time * 0.7f) * 1.2f);
    }

    // ---------------- 三连挥臂 ----------------
    void TickAttack()
    {
        float cycle = windup + hold + strike + impactHold + recover;
        int idx = Mathf.FloorToInt(t / cycle);
        float local = t - idx * cycle;

        if (idx >= Mathf.Max(1, hitCount)) { attacking = false; state = State.Idle; t = 0f; return; }

        float ang, lean, shake = 0f;

        if (local < windup)
        {
            // 抬手：先慢慢举到身后
            float k = Mathf.SmoothStep(0f, 1f, local / windup);
            ang = Mathf.Lerp(0f, windupAngle, k);
            lean = Mathf.Lerp(0f, -bodyLean * 0.5f, k);
        }
        else if (local < windup + hold)
        {
            // 停顿：举到顶，停一下，让玩家看见"要打了"
            ang = windupAngle;
            lean = -bodyLean * 0.5f;
        }
        else if (local < windup + hold + strike)
        {
            // 砸下去：加速（k²），越到后面越快
            float k = (local - windup - hold) / strike;
            k = k * k;
            ang = Mathf.Lerp(windupAngle, strikeAngle, k);
            lean = Mathf.Lerp(-bodyLean * 0.5f, bodyLean, k);
        }
        else if (local < windup + hold + strike + impactHold)
        {
            // 打中的那一瞬：定格 + 轻微震颤
            ang = strikeAngle;
            lean = bodyLean;
            shake = Mathf.Sin((local - windup - hold - strike) * 90f) * 1.2f;
        }
        else
        {
            // 收回：慢，带一点拖着的感觉
            float k = Mathf.SmoothStep(0f, 1f, (local - windup - hold - strike - impactHold) / recover);
            ang = Mathf.Lerp(strikeAngle, 0f, k);
            lean = Mathf.Lerp(bodyLean, 0f, k);
        }

        SetZ(shoulderL, ang);                // 近侧手臂主挥
        SetZ(shoulderR, -ang * 0.3f);        // 远侧反向小幅，抵消重量
        SetZ(elbowL, 0f);
        SetZ(elbowR, 0f);

        SetZ(hip, lean * 0.35f + shake);
        SetZ(chest, lean * 0.6f - shake);
        SetZ(head, -lean * 0.25f + shake * 0.5f);
    }

    // ---------------- 断线瘫倒 ----------------
    void TickCollapse()
    {
        float k = Mathf.Clamp01(t / collapseTime);
        float e = k * k;                             // 加速下坠

        SetZ(hip, sagAngle * 0.6f * e);
        SetZ(chest, sagAngle * e);
        SetZ(head, sagAngle * 1.3f * e);
        SetZ(shoulderL, -sagAngle * e);
        SetZ(shoulderR, sagAngle * e);
        SetZ(elbowL, -sagAngle * 0.8f * e);
        SetZ(elbowR, sagAngle * 0.8f * e);
        SetZ(hipL, sagAngle * 0.4f * e);
        SetZ(hipR, -sagAngle * 0.4f * e);
        SetZ(kneeL, -sagAngle * 0.5f * e);
        SetZ(kneeR, sagAngle * 0.5f * e);

        if (k >= 1f) { state = State.Dead; t = 0f; }
    }

    // ---------------- 工具 ----------------
    void SetZ(Transform tr, float z)
    {
        if (tr == null) return;
        var baseRot = Quaternion.identity;
        foreach (var b in _bones)
            if (b.t == tr) { baseRot = b.baseRot; break; }
        tr.localRotation = baseRot * Quaternion.Euler(0f, 0f, z);
    }
}











