// ============================================================
//  BossPaper.cs —— 纸偶 Boss（三阶段 + 挥臂动画）
//  挂在 Boss 根节点上（子物体 Visual 放 SpriteRenderer）
//
//  阶段：HP 100→66（完整）→ 33（撕裂）→ 0（支架）
//  每阶段切换：2 秒无敌 + 闪红 + 抖一下 + 换图
//
//  挥臂（整张图做程序化演出，不靠骨骼）：
//    抬手 0.55s  后仰、被线吊起
//    挥下 0.12s  猛地下沉、前倾、压扁
//    命中 0.15s  定格 + 震颤
//    收回 0.40s  慢慢立正
// ============================================================
using UnityEngine;

public class BossPaper : MonoBehaviour, IDamageable, IHitFeedback
{
    enum Atk { None, Windup, Strike, Impact, Recover, StompUp, StompDown, StompHold, KickPlay, SwingPlay }

    [Header("引用")]
    public SpriteRenderer visual;
    public Transform player;

    [Header("手臂（可选：切出来的近侧手臂）")]
    public SpriteRenderer armVisual;
    public Sprite armP1;
    public Sprite armP2;
    public Sprite armP3;

    [Header("手臂位置（每个阶段肩关节不同）")]
    public Vector3 armOffsetP1 = new Vector3(0.10f, 6.00f, 0f);
    public Vector3 armOffsetP2 = new Vector3(0.10f, 6.00f, 0f);
    public Vector3 armOffsetP3 = new Vector3(0.38f, 5.50f, 0f);

    [Header("三阶段图")]
    public Sprite spriteP1;
    public Sprite spriteP2;
    public Sprite spriteP3;

    [Header("数值")]
    public int maxHp = 110;
    [Header("转阶段掉落的血包")]
    public Sprite healSprite;
    public int phase2At = 66;
    public int phase3At = 33;

    [Header("感知 / 移动")]
    public float detectRange = 14f;
    public float attackRange = 4.2f;
    public float moveSpeed = 1.1f;

    [Header("走路（程序化：被线拽着一步步挪）")]
    public float walkStepHeight = 0.14f;   // 每步起伏
    public float walkStepFreq = 1.5f;      // 每秒几步
    public float walkTiltDeg = 2.2f;       // 每步左右晃
    public float gravity = 20f;

    [Header("攻击节奏")]
    public float attackCooldown = 2.6f;
    public float windupTime = 0.55f;
    public float strikeTime = 0.12f;
    public float impactTime = 0.15f;
    public float recoverTime = 0.40f;

    [Header("攻击力度")]
    public int swingDamage = 1;
    public float swingRadius = 3.0f;
    public float swingForward = 1.6f;
    public float windupAngle = 10f;     // 后仰角度
    public float strikeAngle = -24f;    // 砸下角度
    public float liftHeight = 0.60f;    // 被吊起的高度
    public float dropDepth = 0.55f;     // 砸下去的下沉
    public float armWindupAngle = 55f;   // 手臂抬起角度（向后）
    public float armStrikeAngle = -95f;  // 手臂挥下角度（向前砸）

    [Header("踩踏（近距离用）")]
    public float stompRange = 3.0f;      // 比这近就改成踩
    public float stompUpTime = 0.55f;    // 抬身
    public float stompDownTime = 0.12f;  // 砸下
    public float stompHoldTime = 0.18f;  // 震地定格
    public float stompLift = 0.9f;       // 抬多高
    public float stompDrop = 0.35f;      // 砸多深（脚陷进地里的量，别太深）
    public float stompRadius = 3.2f;     // 震地范围（以脚为圆心）
    public int stompDamage = 1;

    [Header("踩踏帧动画（视频抽帧，留空则用程序化动作）")]
    public Sprite[] kickFrames;       // 一阶段踢腿
    public Sprite[] kickFramesP2;
    public Sprite[] kickFramesP3;
    public float kickFps = 16f;
    public int kickHitFrame = 5;

    [Header("二阶段专属：纸屑喷射")]
    public bool paperBurst = true;
    public Sprite scrapSprite;          // 留空则用白方块
    public int scrapCount = 4;          // 6 → 4：扇形纸屑数量减少，间隙变大
    public float scrapSpeed = 5.5f;
    public float scrapSpread = 52f;     // 扇面半角（46 → 52），纸屑间隙再大一点
    public float paperBurstChance = 0.3f;   // 二阶段每次挥臂触发纸屑喷射的概率（1.0 → 0.5 → 0.3）
    public float paperBurstWarn = 0.45f;     // 纸屑喷射前摇预警时长（秒）：头顶先冒「!」再喷

    [Header("弹幕：环形散射（二阶段起）")]
    public bool ringBurst = true;
    public int ringCount = 8;           // 一圈几发（10→8，间隙 36°→45°）
    public float ringSpeed = 5.2f;      // 弹速
    public float ringPeriod = 4.5f;     // 每隔几秒放一圈

    [Header("三阶段专属：舞台灯爆闪")]
    public bool lampBlink = true;

    [Header("三阶段：胸口灯的光弹")]
    public bool lampShot = true;
    public int lampBolts = 3;      // 一次打几发（小扇形）
    public int boltDamage = 1;

    [Header("三阶段：碎骨喷射")]
    public bool boneBurst = true;
    public Sprite boneSprite;
    public int boneCount = 5;

    [Header("挥臂帧动画（视频抽帧，留空则用程序化动作）")]
    public Sprite[] swingFrames;      // 一阶段挥臂
    public Sprite[] swingFramesP2;    // 二阶段普通攻击（留空则用程序化）
    public Sprite[] tetherFrames;     // 二阶段提线（每 3 次出招一次）
    public Sprite[] lampFramesP3;     // 三阶段熄灯时的蓄力动作

    [Header("走路帧动画（留空则用程序化颠步）")]
    public Sprite[] walkFrames;       // 一阶段
    public Sprite[] walkFramesP2;
    public Sprite[] walkFramesP3;
    public float walkFps = 12f;
    public Sprite[] swingFramesP3;    // 三阶段挥臂（留空则用程序化）
    public float swingFps = 16f;
    public int swingHitFrame = 6;

    [Header("演出")]
    public float phaseShiftTime = 2.0f;
    public float hitFlashTime = 0.12f;

    [Header("调试")]
    public bool debugKeys = false;   // 只在编辑器里手动打开
    public bool fightLocked;         // BossFight 开场前锁住：不行动、不受伤害

    int hp;
    BossPhaseFX fx;
    BossStrings strings;
    BossStringPull pull;

    int walkIdx;
    float walkT;
    bool walkingFrames;
    int p2AtkCount;
    int p3AtkCount;
    float ringCd;
    Sprite[] activeFrames;
    int kickIdx;
    float kickT;
    int swingIdx;
    float swingT;
    int phase = 1;
    int facing = -1;
    float vy;
    float cd;
    float flash;
    float phaseLock;
    Atk atk = Atk.None;
    float atkTimer;
    bool dead;
    bool paperWarnPending;
    float paperWarnT;
    Vector3 baseScale = Vector3.one;
    float walkPhase;
    bool moving;

    void Awake()
    {
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        if (maxHp <= 0) maxHp = 100;
        if (windupTime <= 0f) windupTime = 0.55f;
        if (strikeTime <= 0f) strikeTime = 0.12f;
        if (impactTime <= 0f) impactTime = 0.15f;
        if (recoverTime <= 0f) recoverTime = 0.40f;
        if (stompUpTime <= 0f) stompUpTime = 0.55f;
        if (stompDownTime <= 0f) stompDownTime = 0.12f;
        if (stompHoldTime <= 0f) stompHoldTime = 0.18f;
        if (stompLift <= 0f) stompLift = 0.9f;
        if (stompDrop <= 0f) stompDrop = 0.35f;
        if (stompRange <= 0f) stompRange = 3.0f;
        if (lampBolts <= 0) lampBolts = 3;
        if (boltDamage <= 0) boltDamage = 1;
        if (boneCount <= 0) boneCount = 5;
        if (!lampShot && !boneBurst) { lampShot = true; boneBurst = true; }   // 旧预制体里没这两个字段
        if (stompRadius <= 0f) stompRadius = 3.2f;
        if (Mathf.Abs(windupAngle) < 0.01f) windupAngle = 10f;
        if (Mathf.Abs(strikeAngle) < 0.01f) strikeAngle = -24f;
        if (liftHeight <= 0f) liftHeight = 0.60f;
        if (dropDepth <= 0f) dropDepth = 0.55f;
        hp = maxHp;
        baseScale = transform.localScale;
        ApplySprite();
        Face(facing);
        // 接触伤害箱：玩家撞到 Boss 身体就受伤、被弹开
        ContactDamage.Ensure(gameObject, 1, 0.8f);          // 一出生就按初始朝向来一次翻转（美术是朝右画的）
    }

    void Update()
    {
        if (dead) return;

#if UNITY_EDITOR
        if (debugKeys)
        {
            if (Input.GetKeyDown(KeyCode.H)) TakeDamage(20, transform.position);
            if (Input.GetKeyDown(KeyCode.J))
            {
                hp = Mathf.Min(hp, phase == 1 ? phase2At : phase3At);
                TakeDamage(1, transform.position);
            }
        }
#endif

        if (flash > 0f) { flash -= Time.deltaTime; if (flash <= 0f) SetTint(Color.white); }

        // 纸屑喷射预警倒计时：预警结束才真的喷
        if (paperWarnPending)
        {
            paperWarnT -= Time.deltaTime;
            if (paperWarnT <= 0f)
            {
                paperWarnPending = false;
                if (!dead) PaperBurst();
            }
        }

        // 转阶段：定住 + 抖
        if (phaseLock > 0f)
        {
            phaseLock -= Time.deltaTime;
            float k = Mathf.Clamp01(1f - phaseLock / phaseShiftTime);
            Pose(-6f * Mathf.Sin(k * Mathf.PI) + Mathf.Sin(k * 34f) * 2.6f, Mathf.Sin(k * 20f) * 0.08f, 1f, 1.015f);
            if (phaseLock <= 0f) Pose(0f, 0f, 1f, 1f);
            return;
        }

        // 弹幕：二阶段起按时间放，不管在不在出招中
        if (ringCd > 0f) ringCd -= Time.deltaTime;
        if (phase >= 2 && ringBurst && ringCd <= 0f && player != null
            && Mathf.Abs(player.position.x - transform.position.x) <= detectRange)
        {
            RingBurst();
            ringCd = Mathf.Max(0.5f, ringPeriod);
        }

        // 出招中
        if (atk != Atk.None) { TickAttack(); return; }

        if (player == null) { player = FindPlayer(); if (player == null) return; }

        float dx = player.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);
        if (cd > 0f) cd -= Time.deltaTime;

        if (dx * facing < 0f) Face(-facing);

        if (dist > detectRange) { moving = false; IdlePose(); return; }

        if (dist > attackRange)
        {
            transform.position += Vector3.right * Mathf.Sign(dx) * moveSpeed * Time.deltaTime;
            moving = true;
            ApplyGravity();
            IdlePose();
        }
        else
        {
            moving = false;
            IdlePose();
            if (cd <= 0f)
            {
                if (dist <= stompRange)
                {
                    var kf = CurrentKickFrames();
                    if (kf != null && kf.Length > 1)
                    {
                        atk = Atk.KickPlay; kickIdx = 0; kickT = 0f;
                        if (armVisual != null) armVisual.enabled = false;   // 踢的时候手臂先藏起来
                        if (visual != null) visual.sprite = kf[0];
                    }
                    else { atk = Atk.StompUp; atkTimer = stompUpTime; }
                }
                else
                {
                    var sf = CurrentSwingFrames();
                    bool useTether = false;
                    if (phase == 2 && tetherFrames != null && tetherFrames.Length > 1)
                    {
                        p2AtkCount++;
                        if (p2AtkCount % 3 == 0) { sf = tetherFrames; useTether = true; }
                    }
                    activeFrames = sf;
                    // 二阶段：先喷一圈纸屑；三阶段：灯爆闪
                    if (phase == 2 && paperBurst && UnityEngine.Random.value < paperBurstChance)
                    {
                        if (paperBurstWarn > 0f)
                        {
                            paperWarnPending = true;
                            paperWarnT = paperBurstWarn;
                            BossAttackWarning.Spawn(transform.position + Vector3.up * 8.2f, paperBurstWarn);
                        }
                        else PaperBurst();
                    }
                    if (useTether) StringsOn(sf.Length / Mathf.Max(1f, swingFps));
                    if (phase == 3)
                    {
                        p3AtkCount++;
                        int mode = p3AtkCount % 3;          // 0=灯弹 1=碎骨 2=熄灯
                        if (mode == 0 && lampShot) LampShot();
                        else if (mode == 1 && boneBurst) BoneBurst();
                        else if (lampBlink && fx != null)
                        {
                            fx.Blackout(0.9f);
                            if (lampFramesP3 != null && lampFramesP3.Length > 1) sf = lampFramesP3;
                        }
                        else if (lampBlink && fx != null) fx.Blink();
                    }

                    if (sf != null && sf.Length > 1)
                    {
                        Sfx.PlayESwing();
                        atk = Atk.SwingPlay; swingIdx = 0; swingT = 0f;
                        if (armVisual != null) armVisual.enabled = false;
                        if (visual != null) visual.sprite = sf[0];
                    }
                    else { atk = Atk.Windup; atkTimer = windupTime; }
                }
            }
        }
    }

    void TickAttack()
    {
        atkTimer -= Time.deltaTime;

        switch (atk)
        {
            case Atk.SwingPlay:
            {
                swingT += Time.deltaTime;
                float step = 1f / Mathf.Max(0.01f, swingFps);
                while (swingT >= step && atk == Atk.SwingPlay)
                {
                    swingT -= step;
                    swingIdx++;
                    if (swingIdx == swingHitFrame) DoHit();
                    var sf = activeFrames != null ? activeFrames : CurrentSwingFrames();
                    if (sf == null || swingIdx >= sf.Length) { atk = Atk.None; cd = attackCooldown; ApplySprite(); activeFrames = null; }
                    else if (visual != null) visual.sprite = sf[swingIdx];
                    if (strings != null && atk == Atk.None) { strings.Hide(); if (pull != null) pull.Stop(); }
                }
                break;
            }
            case Atk.KickPlay:
            {
                kickT += Time.deltaTime;
                float step = 1f / Mathf.Max(0.01f, kickFps);
                while (kickT >= step && atk == Atk.KickPlay)
                {
                    kickT -= step;
                    kickIdx++;
                    if (kickIdx == kickHitFrame) DoStomp();
                    var kf = CurrentKickFrames();
                    if (kf == null || kickIdx >= kf.Length) { atk = Atk.None; cd = attackCooldown; ApplySprite(); }
                    else if (visual != null) visual.sprite = kf[kickIdx];
                }
                break;
            }
            case Atk.StompUp:
            {
                float k = 1f - Mathf.Clamp01(atkTimer / stompUpTime);
                k = Mathf.SmoothStep(0f, 1f, k);
                Pose(-4f * k, stompLift * k, 1f - 0.03f * k, 1f + 0.05f * k);
                SetArmAngle(armWindupAngle * k * 0.5f);
                if (atkTimer <= 0f) { atk = Atk.StompDown; atkTimer = stompDownTime; }
                break;
            }
            case Atk.StompDown:
            {
                float k = 1f - Mathf.Clamp01(atkTimer / stompDownTime);
                k = k * k;
                Pose(Mathf.Lerp(-4f, 2f, k), Mathf.Lerp(stompLift, -stompDrop, k),
                     1f + 0.08f * k, 1f - 0.06f * k);
                SetArmAngle(Mathf.Lerp(armWindupAngle * 0.5f, 0f, k));
                if (atkTimer <= 0f) { DoStomp(); atk = Atk.StompHold; atkTimer = stompHoldTime; }
                break;
            }
            case Atk.StompHold:
            {
                float k = 1f - Mathf.Clamp01(atkTimer / stompHoldTime);
                float shake = Mathf.Sin(k * 45f) * 3f * (1f - k);
                Pose(2f + shake, -stompDrop, 1.08f, 0.94f);
                if (atkTimer <= 0f) { atk = Atk.None; cd = attackCooldown; Pose(0f, 0f, 1f, 1f); SetArmAngle(0f); }
                break;
            }
            case Atk.Windup:
            {
                float k = 1f - Mathf.Clamp01(atkTimer / windupTime);
                k = Mathf.SmoothStep(0f, 1f, k);
                Pose(windupAngle * k, liftHeight * k, 1f, 1f + 0.02f * k);
                SetArmAngle(armWindupAngle * k);
                if (atkTimer <= 0f) { atk = Atk.Strike; atkTimer = strikeTime; }
                break;
            }
            case Atk.Strike:
            {
                float k = 1f - Mathf.Clamp01(atkTimer / strikeTime);
                k = k * k;   // 加速砸下
                float a = Mathf.Lerp(windupAngle, strikeAngle, k);
                float h = Mathf.Lerp(liftHeight, -dropDepth, k);
                Pose(a, h, 1f + 0.06f * k, 1f - 0.05f * k);
                SetArmAngle(Mathf.Lerp(armWindupAngle, armStrikeAngle, k));
                if (atkTimer <= 0f) { DoHit(); atk = Atk.Impact; atkTimer = impactTime; }
                break;
            }
            case Atk.Impact:
            {
                float k = 1f - Mathf.Clamp01(atkTimer / impactTime);
                float shake = Mathf.Sin(k * 40f) * 2.5f * (1f - k);
                Pose(strikeAngle + shake, -dropDepth, 1.06f, 0.95f);
                SetArmAngle(armStrikeAngle);
                if (atkTimer <= 0f) { atk = Atk.Recover; atkTimer = recoverTime; }
                break;
            }
            case Atk.Recover:
            {
                float k = 1f - Mathf.Clamp01(atkTimer / recoverTime);
                k = Mathf.SmoothStep(0f, 1f, k);
                Pose(Mathf.Lerp(strikeAngle, 0f, k), Mathf.Lerp(-dropDepth, 0f, k),
                     Mathf.Lerp(1.06f, 1f, k), Mathf.Lerp(0.95f, 1f, k));
                SetArmAngle(Mathf.Lerp(armStrikeAngle, 0f, k));
                if (atkTimer <= 0f) { atk = Atk.None; cd = attackCooldown; Pose(0f, 0f, 1f, 1f); }
                break;
            }
        }
    }

    /// <summary>整张图做姿态：角度、上下位移、横向/纵向缩放。</summary>
    void SetArmAngle(float a)
    {
        if (armVisual == null) return;
        armVisual.transform.localRotation = Quaternion.Euler(0f, 0f, a * facing);
    }

    void Pose(float angle, float yOffset, float sx, float sy)
    {
        if (visual == null) return;
        visual.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        visual.transform.localPosition = new Vector3(0f, yOffset + Mathf.Sin(Time.time * 1.1f) * 0.04f, 0f);
        visual.transform.localScale = new Vector3(sx, sy, 1f);
    }

    void IdlePose()
    {
        if (moving)
        {
            var wf = CurrentWalkFrames();
            if (wf != null)
            {
                if (!walkingFrames)
                {
                    walkingFrames = true; walkIdx = 0; walkT = 0f;
                    if (armVisual != null) armVisual.enabled = false;   // 帧里有手臂
                }
                walkT += Time.deltaTime;
                float step = 1f / Mathf.Max(0.01f, walkFps);
                while (walkT >= step) { walkT -= step; walkIdx = (walkIdx + 1) % wf.Length; }
                if (visual != null) visual.sprite = wf[walkIdx];
                Pose(0f, 0f, 1f, 1f);
                return;
            }
            walkPhase += Time.deltaTime * walkStepFreq * Mathf.PI * 2f;
            float s = Mathf.Sin(walkPhase);
            Pose(s * walkTiltDeg * 0.6f, Mathf.Abs(s) * walkStepHeight, 1f + 0.008f * s, 1f - 0.008f * s);
        }
        else
        {
            if (walkingFrames) { walkingFrames = false; ApplySprite(); }
            Pose(0f, 0f, 1f, 1f);
            walkPhase = 0f;
        }
    }

    Sprite[] CurrentWalkFrames()
    {
        if (phase == 3) return (walkFramesP3 != null && walkFramesP3.Length > 1) ? walkFramesP3 : null;
        if (phase == 2) return (walkFramesP2 != null && walkFramesP2.Length > 1) ? walkFramesP2 : null;
        return (walkFrames != null && walkFrames.Length > 1) ? walkFrames : null;
    }

    void DoHit()
    {
        Vector2 center = (Vector2)transform.position + new Vector2(facing * swingForward, 1.2f);
        BossAttackFx.Arc(center, swingRadius, facing, new Color(1f, 0.86f, 0.55f, 0.85f), 0.24f);
        var hits = Physics2D.OverlapCircleAll(center, swingRadius);
        bool done = false;
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger) continue;
            if (h.transform.IsChildOf(transform)) continue;
            var hurt = h.GetComponentInParent<PlayerHurt>();
            if (hurt != null && !done) { hurt.TakeDamage(swingDamage, transform.position); done = true; }
        }
    }

    void StringsOn(float dur)
    {
        if (strings == null) strings = GetComponent<BossStrings>();
        if (strings == null) strings = gameObject.AddComponent<BossStrings>();
        Sfx.PlayNote();
        strings.Show(dur);
        if (pull == null) pull = GetComponent<BossStringPull>();
        if (pull == null) pull = gameObject.AddComponent<BossStringPull>();
        var pl = player != null ? player : FindPlayer();
        if (pl != null) pull.Play(pl);
        Debug.Log("[BossPaper] 提线出现");
    }

    Sprite[] CurrentSwingFrames()
    {
        if (phase == 3) return (swingFramesP3 != null && swingFramesP3.Length > 1) ? swingFramesP3 : null;
        if (phase == 2) return (swingFramesP2 != null && swingFramesP2.Length > 1) ? swingFramesP2 : null;
        return swingFrames;
    }

    Sprite[] CurrentKickFrames()
    {
        if (phase == 3) return (kickFramesP3 != null && kickFramesP3.Length > 1) ? kickFramesP3 : null;
        if (phase == 2) return (kickFramesP2 != null && kickFramesP2.Length > 1) ? kickFramesP2 : null;
        return kickFrames;
    }

    void LampShot()
    {
        if (player == null) return;
        Sfx.PlayEBolt();
        Vector2 origin = (Vector2)transform.position + new Vector2(facing * 0.9f, 3.1f);   // 胸口灯高度
        Vector2 aim = ((Vector2)player.position + Vector2.up * 1.0f - origin).normalized;
        int n = Mathf.Max(1, lampBolts);
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0f : Mathf.Lerp(-28f, 28f, i / (float)(n - 1));
            BossBolt.Spawn(origin, Quaternion.Euler(0f, 0f, a) * new Vector3(aim.x, aim.y, 0f), boltDamage, transform);
        }
    }

    void BoneBurst()
    {
        Sfx.PlayEPaper();
        Vector2 origin = (Vector2)transform.position + new Vector2(facing * 0.8f, 3.4f);
        int n = Mathf.Max(1, boneCount);
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Lerp(-52f, 52f, n == 1 ? 0.5f : i / (float)(n - 1));
            Vector3 d3 = Quaternion.Euler(0f, 0f, a) * new Vector3(facing, 0.3f, 0f);
            PaperNote.Spawn(origin, new Vector2(d3.x, d3.y).normalized * 6.5f, 16f, 1,
                            boneSprite != null ? boneSprite : scrapSprite, transform, 1.2f);
        }
    }

    void RingBurst()
    {
        if (!ringBurst || ringCount <= 0) return;
        Sfx.PlayEPaper();
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, 2.2f);
        for (int i = 0; i < ringCount; i++)
        {
            float a = 360f * i / ringCount;
            Vector3 d3 = Quaternion.Euler(0f, 0f, a) * Vector3.right;
            Vector2 dir = new Vector2(d3.x, d3.y).normalized;
            PaperNote.Spawn(origin, dir * ringSpeed, 0f, 1, scrapSprite, transform, 1.5f);   // 无重力直线
        }
    }

    void PaperBurst()
    {
        if (scrapCount <= 0) return;
        Sfx.PlayEPaper();
        Vector2 origin = (Vector2)transform.position + new Vector2(facing * 0.8f, 1.6f);
        for (int i = 0; i < scrapCount; i++)
        {
            float ang = Mathf.Lerp(-scrapSpread, scrapSpread, scrapCount == 1 ? 0.5f : i / (float)(scrapCount - 1));
            Vector3 d3 = Quaternion.Euler(0f, 0f, ang) * new Vector3(facing, 0.35f, 0f);
            Vector2 dir = new Vector2(d3.x, d3.y).normalized;
            PaperNote.Spawn(origin, dir * scrapSpeed, 16f, 1, scrapSprite, transform, 1.2f);
        }
    }

    void DoStomp()
    {
        Sfx.PlayEStomp();
        Vector2 center = (Vector2)transform.position + new Vector2(0f, 0.3f);
        BossAttackFx.Ring(center, stompRadius, new Color(1f, 0.82f, 0.5f, 0.85f), 0.34f, 0.6f, 1.03f);
        var hits = Physics2D.OverlapCircleAll(center, stompRadius);
        bool done = false;
        foreach (var h in hits)
        {
            if (h == null || h.isTrigger) continue;
            if (h.transform.IsChildOf(transform)) continue;
            var hurt = h.GetComponentInParent<PlayerHurt>();
            if (hurt != null && !done) { hurt.TakeDamage(stompDamage, transform.position); done = true; }
        BossShockwave.Spawn(transform.position, new Color(0.9f, 0.8f, 0.62f, 0.9f), stompRadius * (phase == 3 ? 3.2f : 2.2f));
        }
    }

    void ApplyGravity()
    {
        var hits = Physics2D.RaycastAll(transform.position + Vector3.up * 0.2f, Vector2.down, 0.8f);
        foreach (var h in hits)
        {
            if (h.collider == null || h.collider.isTrigger) continue;
            if (h.collider.transform.IsChildOf(transform)) continue;
            var p = transform.position; p.y = h.point.y; transform.position = p; vy = 0f; return;
        }
        vy -= gravity * Time.deltaTime;
        transform.position += Vector3.up * vy * Time.deltaTime;
    }

    void Face(int dir)
    {
        facing = dir >= 0 ? 1 : -1;
        var s = baseScale;
        s.x = Mathf.Abs(baseScale.x) * facing;
        transform.localScale = s;
    }

    // ---------------- 受伤 / 阶段 ----------------
    // ---- 只读状态（外部 UI / 场地逻辑用）----
    public int Hp => hp;
    public int MaxHp => maxHp;
    public bool IsDead => dead;
    public int Phase => phase;

    /// <summary>远程小数命中没扣血时：仍然闪红受击。</summary>
    public void OnHitFeedback(Vector2 fromPosition)
    {
        if (dead || phaseLock > 0f) return;
        flash = hitFlashTime;
        SetTint(new Color(1f, 0.5f, 0.5f));
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (dead || phaseLock > 0f || fightLocked) return;
        hp -= amount;
        flash = hitFlashTime;
        SetTint(new Color(1f, 0.5f, 0.5f));

        // 一次只进一个阶段：就算一刀打掉 70 血，也要先看到「撕裂」，再看到「支架」
        if (phase == 1 && hp <= phase2At) { EnterPhase(2); return; }
        if (phase == 2 && hp <= phase3At) { EnterPhase(3); return; }
        if (hp <= 0 && phase >= 3) { Die(); return; }
        if (hp <= 0 && phase < 3) { EnterPhase(phase + 1); return; }
    }

    void EnterPhase(int p)
    {
        phase = p;
        hp = Mathf.Max(hp, p == 2 ? phase3At + 1 : 1);
        phaseLock = phaseShiftTime;
        atk = Atk.None;
        if (fx == null) fx = GetComponent<BossPhaseFX>();
        if (fx == null) fx = gameObject.AddComponent<BossPhaseFX>();
        fx.Play(p);
        if (p >= 2) HealPickup.Spawn(transform.position + Vector3.up * 1.2f, healSprite, 3);   // 转阶段掉个血包（回 3）
        ApplySprite();
        SetTint(Color.white);
        Debug.Log($"[BossPaper] 进入第 {p} 阶段（HP {hp}）");
    }

    void ApplySprite()
    {
        if (visual == null) return;
        walkingFrames = false;
        visual.sprite = phase == 1 ? spriteP1 : phase == 2 ? spriteP2 : spriteP3;
        if (armVisual != null)
        {
            var a = phase == 1 ? armP1 : phase == 2 ? armP2 : armP3;
            armVisual.enabled = a != null;
            if (a != null)
            {
                armVisual.sprite = a;
                armVisual.transform.localPosition = phase == 1 ? armOffsetP1 : phase == 2 ? armOffsetP2 : armOffsetP3;
            }
        }
    }

    /// <summary>开发者模式（F2 一刀秒）：无视阶段锁直接击败。</summary>
    public void DevKill()
    {
        if (dead) return;
        phaseLock = 0f;
        phase = 3;
        hp = 0;
        Die();
    }

    void Die()
    {
        dead = true;
        paperWarnPending = false;
        Sfx.PlayEDie();
        var contact = GetComponent<ContactDamage>();
        if (contact != null) contact.Deactivate();
        SetTint(new Color(0.6f, 0.6f, 0.6f));
        Pose(strikeAngle, -dropDepth, 1f, 0.95f);
        Debug.Log("[BossPaper] 被击败");
        Destroy(gameObject, 4f);
    }

    void SetTint(Color c)
    {
        if (visual != null) visual.color = c;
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
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position + new Vector3(facing * swingForward, 1.2f, 0f), swingRadius);
    }
}


























