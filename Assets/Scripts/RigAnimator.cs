using UnityEngine;

/// <summary>
/// 纯侧视骨骼动画：走路 / 跑步 / 跳跃 / 下落 / 攀爬
///
/// 约定（角色默认朝右，+X 为前进方向）：
///   关节绕 Z 轴正旋转 = 肢体下端向 +X 摆（向前）
///   膝盖负旋转 = 小腿向后折（正常屈膝方向）
///   手臂与同侧腿反向摆
/// 纯侧面只有一条可见手臂，所以只驱动 shoulderR / elbowR。
/// </summary>
public class RigAnimator : MonoBehaviour
{
    [Header("引用")]
    public PlayerController pc;
    public Transform flipRoot;
    public Transform bobRoot;
    public Transform hip, chest, head, skirt;
    public Transform shoulderR, elbowR;                        // 近侧手臂
    public Transform shoulderL, elbowL;                        // 远侧手臂（正面版才有，纯侧面为空）
    public Transform hipL, kneeL, ankleL, hipR, kneeR, ankleR;  // 双腿

    [Header("走路")]
    public float walkFreq = 6.0f;
    public float walkThigh = 9f;
    public float walkKnee = 20f;
    public float walkArm = 7f;
    public float walkBob = 0.012f;
    public float walkLean = 2f;

    [Header("跑步")]
    public float runFreq = 12.5f;
    public float runThigh = 18f;
    public float runKnee = 34f;
    public float runArm = 12f;
    public float runBob = 0.032f;
    public float runLean = 7f;

    [Header("跳跃 / 下落")]
    public float jumpThigh = 38f;
    public float jumpKnee = 66f;
    public float jumpArm = 38f;
    public float fallThigh = 14f;
    public float fallKnee = 26f;

    [Header("攀爬")]
    public float climbFreq = 3.2f;
    public float climbArmUp = 118f;
    public float climbKnee = 52f;
    public float climbThigh = 22f;

    [Header("其它")]
    public float smooth = 16f;
    [Tooltip("若肢体摆向相反，改成 -1")]
    public float sign = 1f;

    float t;
    float baseBobY;
    float flipScaleX;

    void Start()
    {
        if (bobRoot != null) baseBobY = bobRoot.localPosition.y;
        if (flipRoot != null) flipScaleX = Mathf.Abs(flipRoot.localScale.x);
    }

    void LateUpdate()
    {
        if (pc == null) return;

        // ---- 每帧目标角度（度） ----
        float degHipL = 0, degHipR = 0;
        float degKneeL = 0, degKneeR = 0;
        float degAnkleL = 0, degAnkleR = 0;
        float degArm = 0, degElbow = 0;
        float degChest = 0, degHead = 0, degSkirt = 0;
        float bob = 0;
        float freq = walkFreq;

        switch (pc.state)
        {
            case PlayerController.State.Idle:
            {
                freq = 2.0f;
                float b = Mathf.Sin(t * 0.7f);
                degChest = b * 1.2f;
                degHead = -b * 0.8f;
                degArm = -3f + b * 1.0f;
                degElbow = -4f;
                bob = b * 0.005f;
                break;
            }
            case PlayerController.State.Walk:
            {
                freq = walkFreq;
                float s = Mathf.Sin(t), c = Mathf.Cos(t);
                degHipR = s * walkThigh * sign;
                degHipL = -s * walkThigh * sign;
                degKneeR = -(0.5f + 0.5f * c) * walkKnee * sign;
                degKneeL = -(0.5f - 0.5f * c) * walkKnee * sign;
                degAnkleR = -(1f - 0.5f * c) * 8f;
                degAnkleL = -(1f + 0.5f * c) * 8f;
                degArm = -s * walkArm * sign;
                degElbow = -10f - Mathf.Max(0f, s) * 8f;
                degChest = walkLean;
                degHead = -walkLean * 0.4f;
                degSkirt = s * 2f;
                bob = Mathf.Abs(Mathf.Sin(t)) * walkBob;
                break;
            }
            case PlayerController.State.Run:
            {
                freq = runFreq;
                float s = Mathf.Sin(t), c = Mathf.Cos(t);
                degHipR = s * runThigh * sign;
                degHipL = -s * runThigh * sign;
                degKneeR = -(0.55f + 0.45f * c) * runKnee * sign;
                degKneeL = -(0.55f - 0.45f * c) * runKnee * sign;
                degAnkleR = -(1f - 0.4f * c) * 14f;
                degAnkleL = -(1f + 0.4f * c) * 14f;
                degArm = -s * runArm * sign;
                degElbow = -24f - Mathf.Max(0f, s) * 16f;
                degChest = runLean;
                degHead = -runLean * 0.5f;
                degSkirt = s * 4f;
                bob = Mathf.Abs(Mathf.Sin(t)) * runBob;
                break;
            }
            case PlayerController.State.Jump:
            {
                degHipR = jumpThigh * sign;
                degHipL = jumpThigh * 0.6f * sign;
                degKneeR = -jumpKnee * sign;
                degKneeL = -jumpKnee * 0.7f * sign;
                degAnkleR = -18f; degAnkleL = -12f;
                degArm = jumpArm * sign;
                degElbow = -20f;
                degChest = 4f;
                degHead = -2f;
                degSkirt = -5f;
                bob = 0.01f;
                break;
            }
            case PlayerController.State.Fall:
            {
                degHipR = fallThigh * sign;
                degHipL = -fallThigh * 0.5f * sign;
                degKneeR = -fallKnee * sign;
                degKneeL = -fallKnee * 0.6f * sign;
                degArm = 12f * sign;
                degElbow = -10f;
                degChest = 2f;
                degSkirt = 4f;
                break;
            }
            case PlayerController.State.Climb:
            {
                freq = climbFreq;
                float s = Mathf.Sin(t), c = Mathf.Cos(t);
                degArm = (climbArmUp * 0.7f + s * 28f) * sign;
                degElbow = -30f - Mathf.Max(0f, c) * 20f;
                degHipR = (climbThigh + Mathf.Max(0f, c) * 16f) * sign;
                degHipL = (climbThigh + Mathf.Max(0f, -c) * 16f) * sign;
                degKneeR = -climbKnee * sign;
                degKneeL = -(climbKnee * 0.7f) * sign;
                degChest = 6f;
                degHead = -4f;
                bob = Mathf.Sin(t * 2f) * 0.008f;
                break;
            }
        }

        t += Time.deltaTime * freq;

        // ---- 平滑应用 ----
        float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
        Apply(hipR, degHipR, k);      Apply(hipL, degHipL, k);
        Apply(kneeR, degKneeR, k);    Apply(kneeL, degKneeL, k);
        Apply(ankleR, degAnkleR, k);  Apply(ankleL, degAnkleL, k);
        Apply(shoulderR, degArm, k);
        Apply(elbowR, degElbow, k);
        Apply(shoulderL, -degArm, k);   // 远侧手臂反向摆
        Apply(elbowL, degElbow, k);
        Apply(chest, degChest, k);
        Apply(head, degHead, k);
        Apply(skirt, degSkirt, k);

        if (bobRoot != null)
        {
            var p = bobRoot.localPosition;
            p.y = Mathf.Lerp(p.y, baseBobY + bob, k);
            bobRoot.localPosition = p;
        }

        // ---- 朝向 ----
        if (flipRoot != null && flipScaleX > 0f)
        {
            var sc = flipRoot.localScale;
            sc.x = (pc.facing >= 0 ? 1f : -1f) * flipScaleX;
            flipRoot.localScale = sc;
        }
    }

    static void Apply(Transform tr, float z, float k)
    {
        if (tr == null) return;
        var e = tr.localEulerAngles;
        tr.localEulerAngles = new Vector3(e.x, e.y, Mathf.LerpAngle(e.z, z, k));
    }
}
