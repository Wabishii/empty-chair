// ============================================================
//  BossDuelist.cs —— 刀剑 Boss「首席」（两阶段）
//  阶段：HP 100→50（决斗，墨绿燕尾服）→ 50→0（破面，面具碎裂）
//
//  一阶段招式：突刺 / 三连斩 / 架剑格挡（挡下后反击突刺）
//  二阶段招式：双连突刺 / 旋风斩（低扫）/ 插剑冲击波
//
//  挂载：根节点 BoxCollider2D(Trigger) + Rigidbody2D(Kinematic)
//        SpriteRenderer 放在子物体 Visual 上。
// ============================================================
using UnityEngine;

public class BossDuelist : MonoBehaviour, IDamageable, IHitFeedback
{
    // 只读状态（BossFight / UI 用）
    public int Hp => hp;
    public int MaxHp => maxHp;
    public bool IsDead => dead;

    enum State { Idle, LungeWindup, Lunge, Combo, Block, SpinWindup, Spin, SlamWindup, Slam, P2Slash, Recover }

    [Header("引用")]
    public SpriteRenderer visual;
    public Transform player;
    public Sprite spriteP1;
    public Sprite spriteP2;

    [Header("数值")]
    public int maxHp = 110;
    [Header("转阶段掉落的血包")]
    public Sprite healSprite;
    public int phase2At = 50;

    [Header("移动 / 感知")]
    public float moveSpeed = 1.9f;
    public float detectRange = 18f;
    public float lungeRange = 8.0f;
    public float meleeRange = 2.6f;

    [Header("突刺")]
    public float lungeWindup = 0.55f;
    public float lungeSpeed = 16f;
    public float lungeTime = 0.26f;
    public float lungeRecover = 0.75f;
    public int lungeDamage = 2;
    public float lungeHitRadius = 1.15f;

    [Header("三连斩")]
    public int comboHits = 3;
    public float comboInterval = 0.25f;
    public int comboDamage = 1;
    public float comboRadius = 2.1f;
    public float comboForward = 1.5f;
    public float comboRecover = 0.65f;

    [Header("格挡")]
    public float blockTime = 1.2f;
    public float blockCooldown = 4.0f;

    [Header("二阶段")]
    public float p2SpeedMul = 1.2f;
    public float p2LungeWindup = 0.4f;
    public float p2LungeRecover = 0.45f;
    public float spinWindup = 0.45f;
    public float spinTime = 0.55f;
    public float spinRadius = 3.0f;
    public int spinDamage = 2;
    public float slamWindup = 0.55f;
    public float slamRadius = 3.6f;
    public int slamDamage = 2;

    [Header("走路帧（留空则程序化）")]
    public Sprite[] walkFramesP1;
    public Sprite[] walkFramesP2;
    public float walkFps = 12f;

    [Header("招式帧（留空则程序化）")]
    public Sprite[] lungeFrames;      // 14 帧：0-6 蓄力 / 7-11 突刺 / 12-13 收招
    public Sprite[] blockFrames;      // 8 帧：举剑 → 架剑
    public Sprite[] comboFrames;      // 三连刺：突刺帧 ×3
    public Sprite[] spinFrames;       // 旋风斩：18 帧
    public Sprite[] slamFrames;       // 插剑冲击波：16 帧
    public Sprite[] phaseFrames;      // 转阶段：0-112 段 11 帧，播完交叉溶解到 P2
    public float atkFps = 16f;
    public float spinFps = 12f;
    public float slamFps = 11f;
    public float phaseFps = 12f;

    [Header("死亡帧")]
    public Sprite[] deathFrames;      // 16 帧：站姿→掉剑→跪→伏倒
    public float deathFps = 8f;
    public float deathHoldTime = 2f;

    [Header("二阶段普通攻击：斜劈")]
    public Sprite[] p2SlashFrames;    // 16 帧
    public float p2SlashFps = 12f;
    public float p2SlashHitTime = 0.58f;
    public float p2SlashRecover = 0.35f;
    public float phaseBlendTime = 0.3f;
    public int comboRepLen = 14;
    public int comboHitIdx = 10;

    [Header("演出")]
    public float phaseShiftTime = 1.8f;
    public float hitFlashTime = 0.12f;

    [Header("调试")]
    public bool debugKeys = false;
    public bool fightLocked;         // BossFight 开场前锁住：不行动、不受伤害

    int hp;
    int phase = 1;
    int facing = 1;
    State state = State.Idle;
    float timer;
    float flash;
    float phaseLock;
    float attackCd;
    float blockCd;
    int atkCount;
    int comboDone;
    bool comboHitPending;
    bool spinHit;
    bool counterLunge;
    bool dead;
    Vector3 baseScale;
    SpriteRenderer[] rends;
    int walkIdx;
    float walkT;
    bool walkingFrames;
    bool atkAnim;
    float stateTotal;
    int comboIdx;
    float comboT;
    int comboHitDone;
    bool spinAnim;
    float spinT;
    bool slamAnim;
    float slamT;
    bool phaseAnim;
    float phaseT;
    bool phaseSwapped;
    bool deathAnim;
    float deathT;
    bool p2SlashHit;
    Transform vt;
    Vector2 lockedDir;

    void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (visual != null) vt = visual.transform;
        if (maxHp <= 0) maxHp = 100;
        if (lungeWindup <= 0f) lungeWindup = 0.55f;
        if (lungeSpeed <= 0f) lungeSpeed = 16f;
        if (lungeTime <= 0f) lungeTime = 0.26f;
        if (lungeRecover <= 0f) lungeRecover = 0.75f;
        if (comboInterval <= 0f) comboInterval = 0.25f;
        if (spinWindup <= 0f) spinWindup = 0.45f;
        if (spinTime <= 0f) spinTime = 0.55f;
        if (slamWindup <= 0f) slamWindup = 0.55f;
        hp = maxHp;
        baseScale = transform.localScale;
        rends = GetComponentsInChildren<SpriteRenderer>(true);
        ApplySprite();

        // 接触伤害箱：玩家撞到 Boss 身体就受伤、被弹开
        ContactDamage.Ensure(gameObject, 1, 0.8f);
    }

    void Update()
    {
        if (dead)
        {
            if (deathAnim && visual != null && deathFrames != null && deathFrames.Length > 0)
            {
                deathT += Time.deltaTime;
                int di = Mathf.Min(deathFrames.Length - 1, (int)(deathT * Mathf.Max(1f, deathFps)));
                visual.sprite = deathFrames[di];
            }
            return;
        }

#if UNITY_EDITOR
        if (debugKeys)
        {
            if (Input.GetKeyDown(KeyCode.H)) TakeDamage(20, transform.position);
            if (Input.GetKeyDown(KeyCode.J)) { hp = Mathf.Min(hp, phase == 1 ? phase2At : 1); TakeDamage(1, transform.position); }
        }
#endif

        if (flash > 0f) { flash -= Time.deltaTime; if (flash <= 0f) SetTint(Color.white); }

        if (phaseLock > 0f)
        {
            phaseLock -= Time.deltaTime;
            float k = Mathf.Clamp01(1f - phaseLock / Mathf.Max(0.01f, phaseShiftTime));
            if (phaseAnim) TickPhaseAnim();
            else if (visual != null) vt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(k * 36f) * 2.5f);
            if (phaseLock <= 0f)
            {
                if (visual != null)
                {
                    vt.localRotation = Quaternion.identity;
                    if (phaseAnim) { var c = visual.color; c.a = 1f; visual.color = c; }
                }
                phaseAnim = false;
                state = State.Idle;
            }
            return;
        }

        if (attackCd > 0f) attackCd -= Time.deltaTime;
        if (blockCd > 0f) blockCd -= Time.deltaTime;

        if (player == null) { player = FindPlayer(); if (player == null) return; }

        float dx = player.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);
        float spd = moveSpeed * (phase == 2 ? p2SpeedMul : 1f);

        switch (state)
        {
            case State.Idle: TickIdle(dx, dist, spd); break;
            case State.LungeWindup: TickLungeWindup(); break;
            case State.Lunge: TickLunge(dist); break;
            case State.Combo: TickCombo(); break;
            case State.Block: TickBlock(); break;
            case State.SpinWindup: TickSpinWindup(); break;
            case State.Spin: TickSpin(); break;
            case State.SlamWindup: TickSlamWindup(); break;
            case State.Slam: TickSlam(); break;
            case State.P2Slash: TickP2Slash(); break;
            case State.Recover: TickRecover(); break;
        }
    }

    // ---------------- 待机 / 选招 ----------------
    void TickIdle(float dx, float dist, float speed)
    {
        Face(dx >= 0f ? 1 : -1);
        if (visual != null) vt.localRotation = Quaternion.identity;

        if (dist > detectRange) return;

        if (attackCd > 0f)
        {
            if (dist > meleeRange) MoveToward(dx, speed);
            else StopWalking();
            return;
        }

        if (dist < meleeRange)
        {
            StartAttack(dist);
            return;
        }
        if (dist <= lungeRange)
        {
            StartAttack(dist);
            return;
        }
        StopWalking();
        MoveToward(dx, speed);
    }

    void StartAttack(float dist)
    {
        StopWalking();
        atkCount++;
        counterLunge = false;
        if (phase == 1)
        {
            int m = atkCount % 3;
            if (m == 2 && blockCd <= 0f) { StartBlock(); return; }
            if (m == 1 && dist < meleeRange) { StartCombo(); return; }
            StartLunge(lungeWindup);
        }
        else
        {
            int m = atkCount % 4;
            if (m == 0) StartLunge(p2LungeWindup);
            else if (m == 1 && dist < 5.5f) StartSpin();
            else if (m == 2 && dist < 9f) StartSlam();
            else if (m == 3 && p2SlashFrames != null && p2SlashFrames.Length > 1 && dist < 4.5f) StartP2Slash();
            else StartLunge(p2LungeWindup);
        }
    }

    void MoveToward(float dx, float speed)
    {
        transform.position += Vector3.right * Mathf.Sign(dx) * speed * Time.deltaTime;
        var wf = CurrentWalkFrames();
        if (wf != null)
        {
            if (!walkingFrames) { walkingFrames = true; walkIdx = 0; walkT = 0f; }
            walkT += Time.deltaTime;
            float step = 1f / Mathf.Max(0.01f, walkFps);
            while (walkT >= step) { walkT -= step; walkIdx = (walkIdx + 1) % wf.Length; }
            if (visual != null) visual.sprite = wf[walkIdx];
            return;
        }
        // 走动轻微上下起伏
        if (vt != null)
        {
            var p = vt.localPosition;
            p.y = Mathf.Abs(Mathf.Sin(Time.time * 6f)) * 0.06f;
            vt.localPosition = p;
        }
    }

    Sprite[] CurrentWalkFrames()
    {
        if (phase == 2) return (walkFramesP2 != null && walkFramesP2.Length > 1) ? walkFramesP2 : null;
        return (walkFramesP1 != null && walkFramesP1.Length > 1) ? walkFramesP1 : null;
    }

    void StopWalking()
    {
        if (!walkingFrames) return;
        walkingFrames = false;
        if (visual != null) visual.sprite = phase == 1 ? spriteP1 : spriteP2;
    }

    // ---------------- 突刺 ----------------
    bool HasLungeFrames => lungeFrames != null && lungeFrames.Length >= 14;

    void StartLunge(float windup)
    {
        state = State.LungeWindup;
        timer = windup;
        stateTotal = Mathf.Max(0.01f, windup);
        lockedDir = new Vector2(facing, 0f);
        atkAnim = HasLungeFrames;
        if (atkAnim)
        {
            if (visual != null) visual.sprite = lungeFrames[0];
            if (vt != null) vt.localRotation = Quaternion.identity;
        }
        else if (vt != null) vt.localRotation = Quaternion.Euler(0f, 0f, -9f);
    }

    void TickLungeWindup()
    {
        timer -= Time.deltaTime;
        if (atkAnim)
        {
            float k = 1f - Mathf.Clamp01(timer / stateTotal);
            int idx = Mathf.Min(6, (int)(k * 7f));
            if (visual != null) visual.sprite = lungeFrames[idx];
        }
        if (timer <= 0f)
        {
            Sfx.PlayDuelLunge();
            {
                float len = lungeSpeed * lungeTime * 0.85f + 1.2f;
                Vector2 sc = (Vector2)transform.position + new Vector2(lockedDir.x * (len * 0.5f + 0.6f), 1.8f);
                BossAttackFx.Streak(sc, facing, len, lungeHitRadius * 2f, new Color(1f, 0.86f, 0.62f, 0.72f), 0.26f);
            }
            state = State.Lunge;
            timer = lungeTime;
            stateTotal = Mathf.Max(0.01f, lungeTime);
            if (atkAnim) { if (visual != null) visual.sprite = lungeFrames[7]; }
            else if (vt != null) vt.localRotation = Quaternion.Euler(0f, 0f, 10f);
        }
    }

    void TickLunge(float dist)
    {
        timer -= Time.deltaTime;
        transform.position += (Vector3)(lockedDir * lungeSpeed * Time.deltaTime);
        if (atkAnim)
        {
            float k = 1f - Mathf.Clamp01(timer / stateTotal);
            int idx = 7 + Mathf.Min(4, (int)(k * 5f));
            if (visual != null) visual.sprite = lungeFrames[idx];
        }

        if (HitPlayer(transform.position + (Vector3)(lockedDir * 1.2f) + Vector3.up * 1.8f, lungeHitRadius, lungeDamage))
        {
            BossAttackFx.Ring((Vector2)transform.position + lockedDir * 1.2f + Vector2.up * 1.8f, lungeHitRadius,
                              new Color(1f, 0.9f, 0.7f, 0.9f), 0.26f);
            EnterRecoverFromLunge();
            return;
        }
        if (timer <= 0f)
        {
            // 二阶段：双连突刺
            if (phase == 2 && counterLunge == false && atkCount % 3 == 0)
            {
                counterLunge = true;   // 借用标记：已经补了第二下
                state = State.LungeWindup;
                timer = 0.18f;
                stateTotal = 0.18f;
                lockedDir = new Vector2(facing, 0f);
                if (atkAnim && visual != null) visual.sprite = lungeFrames[0];
                return;
            }
            EnterRecoverFromLunge();
        }
    }

    void EnterRecoverFromLunge()
    {
        state = State.Recover;
        timer = phase == 2 ? p2LungeRecover : lungeRecover;
        stateTotal = Mathf.Max(0.01f, timer);
        if (atkAnim && HasLungeFrames && visual != null) visual.sprite = lungeFrames[12];
    }

    // ---------------- 三连斩 ----------------
    void StartCombo()
    {
        Sfx.PlayDuelSlash();
        state = State.Combo;
        comboDone = 0;
        timer = 0.15f;
        comboHitPending = false;
        comboIdx = 0; comboT = 0f; comboHitDone = 0;
        atkAnim = comboFrames != null && comboFrames.Length > 1;
        if (atkAnim && visual != null) visual.sprite = comboFrames[0];
        if (atkAnim && vt != null) vt.localRotation = Quaternion.identity;
    }

    void TickCombo()
    {
        if (comboFrames != null && comboFrames.Length > 1)
        {
            comboT += Time.deltaTime * Mathf.Max(1f, atkFps);
            int idx = (int)comboT;
            if (idx >= comboFrames.Length)
            {
                atkAnim = false;
                state = State.Recover;
                timer = comboRecover;
                stateTotal = Mathf.Max(0.01f, comboRecover);
                ApplySprite();
                return;
            }
            if (idx != comboIdx)
            {
                comboIdx = idx;
                if (visual != null) visual.sprite = comboFrames[idx];
                int repLen = Mathf.Max(1, comboRepLen);
                if (idx % repLen == comboHitIdx && comboHitDone < comboHits)
                {
                    comboHitDone++;
                    Vector2 cc = (Vector2)transform.position + new Vector2(facing * comboForward, 1.6f);
                    BossAttackFx.Arc(cc, comboRadius, facing, new Color(1f, 0.92f, 0.78f, 0.9f));
                    HitPlayer(cc, comboRadius, comboDamage);
                }
            }
            return;
        }
        timer -= Time.deltaTime;
        if (comboHitPending && timer <= 0f)
        {
            // 砍出去
            Vector2 c = (Vector2)transform.position + new Vector2(facing * comboForward, 1.6f);
            BossAttackFx.Arc(c, comboRadius, facing, new Color(1f, 0.92f, 0.78f, 0.9f));
            HitPlayer(c, comboRadius, comboDamage);
            comboDone++;
            comboHitPending = false;
            if (comboDone >= comboHits)
            {
                state = State.Recover;
                timer = comboRecover;
                return;
            }
            timer = comboInterval;
            if (visual != null) vt.localRotation = Quaternion.Euler(0f, 0f, comboDone % 2 == 1 ? 8f : -8f);
            return;
        }
        if (!comboHitPending && timer <= 0f)
        {
            comboHitPending = true;
            timer = 0.06f;
        }
    }

    // ---------------- 格挡 ----------------
    void StartBlock()
    {
        Sfx.PlayDuelBlock();
        state = State.Block;
        timer = blockTime;
        stateTotal = Mathf.Max(0.01f, blockTime);
        blockCd = blockCooldown;
        atkAnim = blockFrames != null && blockFrames.Length > 1;
        if (atkAnim)
        {
            if (visual != null) visual.sprite = blockFrames[0];
            if (vt != null) vt.localRotation = Quaternion.identity;
        }
        else if (vt != null) vt.localRotation = Quaternion.Euler(0f, 0f, -3f);
    }

    void TickBlock()
    {
        timer -= Time.deltaTime;
        if (atkAnim && blockFrames != null && blockFrames.Length > 1)
        {
            float k = 1f - Mathf.Clamp01(timer / stateTotal);
            int idx = Mathf.Min(blockFrames.Length - 1, (int)(k * blockFrames.Length));
            if (visual != null) visual.sprite = blockFrames[idx];
        }
        if (timer <= 0f)
        {
            // 挡完反击
            StartLunge(0.25f);
        }
    }

    void OnBlock(Vector2 fromPosition)
    {
        Sfx.PlayDuelBlock();
        // 弹开玩家，不扣血
        var hurt = FindObjectOfType<PlayerHurt>();
        if (hurt != null)
        {
            var rb = hurt.GetComponent<Rigidbody2D>();
            var pc = hurt.GetComponent<PlayerController>();
            float dir = Mathf.Sign(hurt.transform.position.x - transform.position.x);
            if (dir == 0f) dir = facing;
            if (rb != null) rb.velocity = new Vector2(dir * 7f, 3.2f);
            if (pc != null) pc.HurtLock(0.2f);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.12f, 0.12f);
        }
        if (visual != null) vt.localRotation = Quaternion.Euler(0f, 0f, 6f);
        state = State.LungeWindup;
        timer = 0.2f;
        lockedDir = new Vector2(facing, 0f);
    }

    // ---------------- 旋风斩（二阶段） ----------------
    void StartSpin()
    {
        state = State.SpinWindup;
        timer = spinWindup;
        spinHit = false;
        spinT = 0f;
        spinAnim = spinFrames != null && spinFrames.Length > 1;
        atkAnim = false;
        if (spinAnim)
        {
            if (visual != null) visual.sprite = spinFrames[0];
            if (vt != null) vt.localRotation = Quaternion.identity;
        }
    }

    void AdvanceSpinFrames()
    {
        if (!spinAnim) return;
        spinT += Time.deltaTime;
        int idx = Mathf.Min(spinFrames.Length - 1, (int)(spinT * Mathf.Max(1f, spinFps)));
        if (visual != null) visual.sprite = spinFrames[idx];
    }

    void TickSpinWindup()
    {
        timer -= Time.deltaTime;
        if (spinAnim) AdvanceSpinFrames();
        else if (vt != null) vt.localRotation = Quaternion.Euler(0f, 0f, -12f);
        if (timer <= 0f)
        {
            Sfx.PlayDuelSpin();
            BossAttackFx.Spin((Vector2)transform.position + Vector2.up * 1.6f, spinRadius, facing,
                              new Color(1f, 0.9f, 0.72f, 0.85f), spinTime);
            state = State.Spin;
            timer = spinTime;
            spinHit = false;
        }
    }

    void TickSpin()
    {
        timer -= Time.deltaTime;
        float k = 1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, spinTime));
        if (spinAnim) AdvanceSpinFrames();
        else if (vt != null) vt.localRotation = Quaternion.Euler(0f, 0f, -360f * k * facing);
        if (!spinHit)
        {
            if (HitPlayer((Vector2)transform.position + new Vector2(0f, 1.6f), spinRadius, spinDamage))
            {
                BossAttackFx.Ring((Vector2)transform.position + new Vector2(0f, 1.6f), spinRadius,
                                  new Color(1f, 0.92f, 0.72f, 0.9f), 0.28f);
                spinHit = true;
            }
        }
        if (timer <= 0f)
        {
            if (!spinAnim && vt != null) vt.localRotation = Quaternion.identity;
            state = State.Recover;
            timer = 0.6f;
        }
    }

    // ---------------- 插剑冲击波（二阶段） ----------------
    void StartSlam()
    {
        state = State.SlamWindup;
        timer = slamWindup;
        slamT = 0f;
        slamAnim = slamFrames != null && slamFrames.Length > 1;
        atkAnim = false;
        if (slamAnim)
        {
            if (visual != null) visual.sprite = slamFrames[0];
            if (vt != null) vt.localRotation = Quaternion.identity;
        }
    }

    void AdvanceSlamFrames()
    {
        if (!slamAnim) return;
        slamT += Time.deltaTime;
        int idx = Mathf.Min(slamFrames.Length - 1, (int)(slamT * Mathf.Max(1f, slamFps)));
        if (visual != null) visual.sprite = slamFrames[idx];
    }

    void TickSlamWindup()
    {
        timer -= Time.deltaTime;
        if (slamAnim) AdvanceSlamFrames();
        else if (vt != null) vt.localRotation = Quaternion.Euler(0f, 0f, -6f);
        if (timer <= 0f)
        {
            Sfx.PlayDuelSlam();
            BossAttackFx.Ring((Vector2)transform.position + new Vector2(0f, 0.6f), slamRadius,
                              new Color(1f, 0.82f, 0.55f, 0.85f), 0.36f, 0.55f, 1.02f);
            BossShockwave.Spawn(transform.position + Vector3.up * 0.3f, new Color(0.92f, 0.85f, 0.7f, 0.9f), slamRadius * 2.2f);
            HitPlayer((Vector2)transform.position + new Vector2(0f, 0.6f), slamRadius, slamDamage);
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.2f, 0.25f);
            state = State.Slam;
            timer = 0.25f;
        }
    }

    void TickSlam()
    {
        timer -= Time.deltaTime;
        AdvanceSlamFrames();
        if (timer <= 0f)
        {
            if (!slamAnim && vt != null) vt.localRotation = Quaternion.identity;
            state = State.Recover;
            timer = 0.7f;
        }
    }

    // ---------------- 二阶段普通攻击：斜劈 ----------------
    void StartP2Slash()
    {
        Sfx.PlayDuelSlash();
        state = State.P2Slash;
        p2SlashHit = false;
        atkAnim = false;
        stateTotal = p2SlashFrames.Length / Mathf.Max(1f, p2SlashFps);
        timer = stateTotal;
        if (vt != null) vt.localRotation = Quaternion.identity;
        if (visual != null) visual.sprite = p2SlashFrames[0];
    }

    void TickP2Slash()
    {
        timer -= Time.deltaTime;
        float elapsed = stateTotal - Mathf.Max(0f, timer);
        if (visual != null && p2SlashFrames != null && p2SlashFrames.Length > 1)
        {
            int idx = Mathf.Min(p2SlashFrames.Length - 1, (int)(elapsed * Mathf.Max(1f, p2SlashFps)));
            visual.sprite = p2SlashFrames[idx];
        }
        if (!p2SlashHit && elapsed >= p2SlashHitTime)
        {
            p2SlashHit = true;
            Vector2 c = (Vector2)transform.position + new Vector2(facing * comboForward, 1.6f);
            BossAttackFx.Arc(c, comboRadius, facing, new Color(1f, 0.92f, 0.78f, 0.92f), 0.22f);
            HitPlayer(c, comboRadius, comboDamage);
        }
        if (timer <= 0f)
        {
            state = State.Recover;
            timer = p2SlashRecover;
            stateTotal = Mathf.Max(0.01f, p2SlashRecover);
        }
    }

    void TickRecover()
    {
        timer -= Time.deltaTime;
        if (spinAnim) AdvanceSpinFrames();
        if (slamAnim) AdvanceSlamFrames();
        if (atkAnim && HasLungeFrames)
        {
            float k = 1f - Mathf.Clamp01(timer / stateTotal);
            int idx = Mathf.Min(13, 12 + (int)(k * 2f));
            if (visual != null) visual.sprite = lungeFrames[idx];
        }
        if (vt != null) vt.localRotation = Quaternion.identity;
        if (timer <= 0f)
        {
            atkAnim = false;
            spinAnim = false;
            slamAnim = false;
            state = State.Idle;
            attackCd = 0.4f;
            ApplySprite();
        }
    }

    // ---------------- 判定 / 工具 ----------------
    bool HitPlayer(Vector2 center, float radius, int dmg)
    {
        var hits = Physics2D.OverlapCircleAll(center, radius);
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger) continue;
            if (h.transform == transform || h.transform.IsChildOf(transform)) continue;
            var d = h.GetComponentInParent<IDamageable>();
            if (d is PlayerHurt)
            {
                d.TakeDamage(dmg, transform.position);
                return true;
            }
        }
        return false;
    }

    void Face(int dir)
    {
        facing = dir >= 0 ? 1 : -1;
        var s = baseScale;
        s.x = Mathf.Abs(baseScale.x) * facing;
        transform.localScale = s;
    }

    void ApplySprite()
    {
        if (visual == null) return;
        visual.sprite = phase == 1 ? spriteP1 : spriteP2;
    }

    // ---------------- 受伤 / 阶段 ----------------
    /// <summary>远程小数命中没扣血时：仍然闪红受击（格挡另有反馈）。</summary>
    public void OnHitFeedback(Vector2 fromPosition)
    {
        if (dead || phaseLock > 0f) return;
        if (state == State.Block) return;
        flash = hitFlashTime;
        SetTint(new Color(1f, 0.5f, 0.5f));
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (dead || phaseLock > 0f || fightLocked) return;

        if (state == State.Block)
        {
            OnBlock(fromPosition);
            return;
        }

        hp -= amount;
        flash = hitFlashTime;
        SetTint(new Color(1f, 0.5f, 0.5f));

        if (hp <= 0) { hp = 0; Die(); return; }
        if (phase == 1 && hp <= phase2At) EnterPhase(2);
    }

    void TickPhaseAnim()
    {
        if (!phaseAnim || visual == null || phaseFrames == null || phaseFrames.Length == 0) return;
        float total = phaseFrames.Length / Mathf.Max(1f, phaseFps);
        phaseT += Time.deltaTime;
        if (phaseT < total)
        {
            int idx = Mathf.Min(phaseFrames.Length - 1, (int)(phaseT * Mathf.Max(1f, phaseFps)));
            visual.sprite = phaseFrames[idx];
            return;
        }
        float bt = phaseT - total;
        float half = Mathf.Max(0.01f, phaseBlendTime * 0.5f);
        if (bt < half)
        {
            var c = visual.color; c.a = 1f - bt / half; visual.color = c;
        }
        else
        {
            if (!phaseSwapped) { visual.sprite = spriteP2; phaseSwapped = true; }
            var c = visual.color; c.a = Mathf.Clamp01((bt - half) / half); visual.color = c;
            if (bt >= phaseBlendTime)
            {
                c.a = 1f; visual.color = c;
                phaseAnim = false;
            }
        }
    }

    void EnterPhase(int p)
    {
        phase = p;
        if (p == 2) hp = Mathf.Max(hp, 1);
        phaseLock = phaseShiftTime;
        state = State.Idle;
        atkAnim = false;
        spinAnim = false;
        slamAnim = false;
        atkCount = 0;
        if (visual != null) { vt.localRotation = Quaternion.identity; vt.localPosition = Vector3.zero; }
        ApplySprite();
        SetTint(Color.white);
        if (p == 2 && phaseFrames != null && phaseFrames.Length > 1)
        {
            phaseAnim = true; phaseT = 0f; phaseSwapped = false;
            if (visual != null) visual.sprite = phaseFrames[0];
        }

        var fx = GetComponent<BossPhaseFX>();
        if (fx == null) fx = gameObject.AddComponent<BossPhaseFX>();
        fx.Play(p);
        if (p == 2) HealPickup.Spawn(transform.position + Vector3.up * 1.2f, healSprite, 3);   // 转阶段掉个血包（回 3）
        Debug.Log($"[BossDuelist] 进入第 {p} 阶段（HP {hp}）");
    }

    /// <summary>开发者模式（F2 一刀秒）：无视阶段锁直接击败。</summary>
    public void DevKill()
    {
        if (dead) return;
        phaseLock = 0f;
        phase = 2;
        hp = 0;
        Die();
    }

    void Die()
    {
        dead = true;
        Sfx.PlayEDie();
        var col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        if (deathFrames != null && deathFrames.Length > 1)
        {
            deathAnim = true;
            deathT = 0f;
            if (visual != null) { vt.localRotation = Quaternion.identity; visual.sprite = deathFrames[0]; }
            SetTint(Color.white);
            Debug.Log("[BossDuelist] 被击败");
            Destroy(gameObject, deathFrames.Length / Mathf.Max(1f, deathFps) + deathHoldTime);
        }
        else
        {
            SetTint(new Color(0.6f, 0.6f, 0.6f));
            if (visual != null) vt.localRotation = Quaternion.Euler(0f, 0f, -70f);
            Debug.Log("[BossDuelist] 被击败");
            Destroy(gameObject, 3f);
        }
    }

    void SetTint(Color c)
    {
        if (rends == null) return;
        for (int i = 0; i < rends.Length; i++)
            if (rends[i] != null) rends[i].color = c;
    }

    Transform FindPlayer()
    {
        var byTag = GameObject.FindWithTag("Player");
        if (byTag != null) return byTag.transform;
        var pc = FindObjectOfType<PlayerController>();
        return pc != null ? pc.transform : null;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, lungeRange);
        Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position + new Vector3(facing * comboForward, 1.6f, 0f), comboRadius);
    }
}
