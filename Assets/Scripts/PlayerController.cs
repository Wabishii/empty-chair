using UnityEngine;

/// <summary>
/// 主角移动控制：走路 / 跑步 / 跳跃 / 冲刺 / 攀爬
/// 挂在 Player 根节点上（需要 Rigidbody2D + BoxCollider2D）
/// 攀爬要求墙体在 Layer 8（User Layer 0）
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public enum State { Idle, Walk, Run, Jump, Fall, Dash, Climb, Land }

    [Header("移动")]
    public float moveSpeed = 4.6f;
    public float accel = 65f;
    public float airControl = 0.6f;
    public float walkThreshold = 3.5f;    // 低于此速度算走路

    [Header("跳跃")]
    public float jumpVelocity = 11f;
    public float gravityScale = 3f;
    public float fallMultiplier = 1.35f;
    public float coyoteTime = 0.10f;
    public float jumpBuffer = 0.10f;

    [Header("落地")]
    public float landTime = 0.14f;

    [Header("二段跳")]
    public int maxJumps = 2;
    public float doubleJumpVelocity = 9.5f;
    [HideInInspector] public bool jumpedAir;   // 本次滞空是否用过二段跳

    [Header("冲刺")]
    public float dashSpeed = 14f;
    public float dashTime = 0.20f;
    public float dashCooldown = 0.55f;
    public float dashExitGrace = 0.15f;   // 冲刺结束后的短暂无敌（从敌人身体里穿出来）

    [Header("攀爬")]
    public float climbSpeed = 2.4f;
    public LayerMask wallMask = 1 << 8;   // Layer 8 = 墙
    public float wallCheckDist = 0.34f;

    [Header("地面检测")]
    public Transform groundCheck;
    public float groundRadius = 0.12f;
    public LayerMask groundMask = ~((1 << 8) | (1 << 9));   // 排除墙层8 和 玩家层9

    [HideInInspector] public State state = State.Idle;
    [HideInInspector] public Vector2 velocity;
    [HideInInspector] public int facing = 1;

    Rigidbody2D rb;
    float coyote, buffer, dashTimer, dashCd;
    float dashGraceT;
    float hurtLock;   // 受击硬直：这段时间不接管水平速度
    float landTimer;  // 落地缓冲剩余时间
    float airTime;    // 本次滞空累计
    bool prevGrounded;
    int jumpsLeft;
    float inputH, inputV;

    /// <summary>受击硬直：期间不接管水平速度，让击退生效</summary>
    public void HurtLock(float t) { hurtLock = Mathf.Max(hurtLock, t); }

    public bool IsDashing => dashTimer > 0f;

    /// <summary>冲刺无敌：冲刺中 + 结束后的一小段穿身宽限</summary>
    public bool IsDashInvulnerable => dashTimer > 0f || dashGraceT > 0f;

    public bool Grounded =>
        groundCheck != null && rb != null && rb.velocity.y <= 0.1f &&
        Physics2D.OverlapCircle(groundCheck.position, groundRadius, groundMask);

    public bool OnWall
    {
        get
        {
            var hit = Physics2D.Raycast(transform.position + Vector3.up * 0.7f,
                                        Vector2.right * facing, wallCheckDist, wallMask);
            return hit.collider != null;
        }
    }

    /// <summary>开始一次冲刺（Shift 触发）。立刻给满冲刺速度，冲刺距离稳定 = dashSpeed * dashTime。</summary>
    public bool TryDash()
    {
        if (dashCd > 0f || state == State.Climb) return false;
        dashTimer = dashTime;
        dashCd = dashCooldown;
        dashGraceT = 0f;
        if (rb != null) rb.velocity = new Vector2(facing * dashSpeed, rb.velocity.y);
        return true;
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.gravityScale = gravityScale;
    }

    void Update()
    {
        if (SettingsPanel.IsOpen) return;      // 设置面板打开时不响应游戏操作
        if (TimeScaleHub.IsModal) return;      // 暂停/模态界面时玩家不动
        inputH = 0f;
        if (KeyBinds.Held(GameAction.Left) || Input.GetKey(KeyCode.LeftArrow)) inputH -= 1f;
        if (KeyBinds.Held(GameAction.Right) || Input.GetKey(KeyCode.RightArrow)) inputH += 1f;

        inputV = 0f;
        if (KeyBinds.Held(GameAction.Up) || Input.GetKey(KeyCode.UpArrow)) inputV += 1f;
        if (KeyBinds.Held(GameAction.Down) || Input.GetKey(KeyCode.DownArrow)) inputV -= 1f;

        if (inputH != 0 && state != State.Climb) facing = inputH > 0 ? 1 : -1;

        // 站在钢丝上：↓ + 跳跃 同时按 → 掉下平台（单独按 ↓ 不再掉）
        bool droppedThrough = false;
        bool downHeld = KeyBinds.Held(GameAction.Down) || Input.GetKey(KeyCode.DownArrow);   // 按住 ↓（S），不是同一帧才按
        bool jumpPressed = KeyBinds.Down(GameAction.Jump);
        if (downHeld && jumpPressed && groundCheck != null)
        {
            var under = Physics2D.OverlapCircle(groundCheck.position, groundRadius, groundMask);
            if (under != null)
            {
                var ow = under.GetComponent<OneWayPlatform>();
                if (ow != null) droppedThrough = ow.DropThrough();
            }
        }

        if (jumpPressed && !droppedThrough) buffer = jumpBuffer;
        if (droppedThrough) buffer = 0f;        // 掉平台这一下不触发跳跃
        buffer -= Time.deltaTime;

        dashCd -= Time.deltaTime;
        if (KeyBinds.Down(GameAction.Dash) || Input.GetKeyDown(KeyCode.RightShift))
            TryDash();

        // ---------- 攀爬 ----------
        if (state == State.Climb)
        {
            if (KeyBinds.Down(GameAction.Jump))            // 跳离墙
            {
                state = State.Jump;
                rb.gravityScale = gravityScale;
                rb.velocity = new Vector2(-facing * 3.5f, jumpVelocity * 0.9f);
                return;
            }
            if (!OnWall)                                     // 没墙了就掉下去
            {
                state = State.Fall;
                rb.gravityScale = gravityScale;
                return;
            }
            if (Mathf.Abs(inputV) < 0.1f && Mathf.Abs(inputH) < 0.1f)
            {
                rb.velocity = Vector2.zero;                  // 挂在墙上
                state = State.Climb;
                return;
            }
            rb.gravityScale = 0f;
            rb.velocity = new Vector2(0f, inputV * climbSpeed);
            velocity = rb.velocity;
            state = State.Climb;
            return;
        }

        // 进入攀爬：贴墙 + 按上/下
        if (OnWall && Mathf.Abs(inputV) > 0.1f && dashTimer <= 0f)
        {
            state = State.Climb;
            rb.gravityScale = 0f;
            rb.velocity = new Vector2(0f, inputV * climbSpeed);
            return;
        }

        rb.gravityScale = gravityScale;

        // ---------- 水平速度 ----------
        float target = inputH * moveSpeed;
        if (dashTimer > 0f) target = facing * dashSpeed;

        if (hurtLock > 0f)
        {
            hurtLock -= Time.deltaTime;          // 硬直中：保留击退速度，只做减速
            rb.velocity = new Vector2(Mathf.MoveTowards(rb.velocity.x, 0f, 18f * Time.deltaTime), rb.velocity.y);
        }
        else
        {
            float a = accel * (Grounded ? 1f : airControl);
            float vx = Mathf.MoveTowards(rb.velocity.x, target, a * Time.deltaTime);
            rb.velocity = new Vector2(vx, rb.velocity.y);
        }

        // ---------- 跳跃（含二段跳） ----------
        bool g = Grounded;
        if (g)
        {
            coyote = coyoteTime;
            jumpsLeft = maxJumps;          // 落地恢复跳跃次数
        }
        else coyote -= Time.deltaTime;

        if (buffer > 0f)
        {
            if (g || coyote > 0f)
            {
                // 第一段：地面起跳
                rb.velocity = new Vector2(rb.velocity.x, jumpVelocity);
                jumpsLeft = maxJumps - 1;
                buffer = 0f; coyote = 0f;
                jumpedAir = false;
                Sfx.PlayJump();
            }
            else if (jumpsLeft > 0)
            {
                // 第二段：空中再跳
                rb.velocity = new Vector2(rb.velocity.x, doubleJumpVelocity);
                jumpsLeft--;
                buffer = 0f;
                jumpedAir = true;          // 给动画/特效留的标记
            }
        }
        // ---------- 落地检测 ----------
        if (g && !prevGrounded && airTime > 0.08f)
        {
            landTimer = landTime;               // 从空中落地，进入缓冲
            Sfx.PlayLand();
        }
        prevGrounded = g;
        airTime = g ? 0f : airTime + Time.deltaTime;
        landTimer -= Time.deltaTime;

        if (rb.velocity.y < 0f)
            rb.velocity += Vector2.up * Physics2D.gravity.y * (fallMultiplier - 1f) * Time.deltaTime;

        // ---------- 状态机 ----------
        bool wasDashing = dashTimer > 0f;
        dashTimer -= Time.deltaTime;
        if (wasDashing && dashTimer <= 0f) dashGraceT = dashExitGrace;   // 冲刺结束：给一小段无敌宽限
        if (dashGraceT > 0f) dashGraceT -= Time.deltaTime;
        if (dashTimer > 0f) state = State.Dash;
        else if (landTimer > 0f && g) state = State.Land;
        else if (!g) state = rb.velocity.y > 0.1f ? State.Jump : State.Fall;
        else
        {
            float ax = Mathf.Abs(rb.velocity.x);
            if (ax < 0.25f) state = State.Idle;
            else if (ax < walkThreshold) state = State.Walk;
            else state = State.Run;
        }

        // ---------- 脚步声 ----------
        if (g && state != State.Dash && Mathf.Abs(rb.velocity.x) > 0.6f)
        {
            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                Sfx.PlayStep();
                stepTimer = Mathf.Abs(rb.velocity.x) > walkThreshold ? 0.30f : 0.38f;
            }
        }
        else
        {
            stepTimer = 0f;
        }

        velocity = rb.velocity;
    }

    float stepTimer;

    void OnDrawGizmosSelected()
    {
        if (groundCheck != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(groundCheck.position, groundRadius);
        }
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(transform.position + Vector3.up * 0.7f,
                        transform.position + Vector3.up * 0.7f + Vector3.right * facing * wallCheckDist);
    }
}
