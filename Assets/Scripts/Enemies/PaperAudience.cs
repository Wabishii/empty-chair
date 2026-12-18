using UnityEngine;

/// <summary>
/// 纸人观众（远程杂兵）
/// 行为：站桩 → 抬手预警 → 扔节目单 → 收手冷却；贴脸会鼓掌击退。
/// 会转向玩家（原先固定朝一个方向、被绕背不回头）。
/// 挂载：根节点放 BoxCollider2D(isTrigger) + Rigidbody2D(Kinematic)；
///      SpriteRenderer 放子物体 Visual 上（脚本会自动找）。
/// </summary>
public class PaperAudience : MonoBehaviour, IHitFeedback
{
    enum State { Idle, Windup, Recover, Clap, Hit, Dead }

    [Header("识别")]
    public float detectRange = 9f;      // 横向识别距离
    public float sameHeight = 2.5f;     // 纵向容差（同一层才打）
    public int facing = -1;             // 1 = 朝右, -1 = 朝左

    [Header("投掷")]
    public float windup = 0.6f;         // 抬手预警
    public float recover = 0.45f;
    public float cooldown = 2.2f;
    public Transform throwPoint;        // 不填就用头顶
    public float throwSpeedX = 6.5f;
    public float throwSpeedY = 4.5f;
    public float noteGravity = 18f;
    [Header("弹幕（扇形）")]
    public int fanCount = 3;            // 一次扔几发
    public float fanSpread = 42f;       // 扇形张角（度）

    [Header("贴脸鼓掌")]
    public float clapRange = 1.6f;
    public int clapDamage = 1;
    public float clapKnockback = 7f;
    public float clapCooldown = 3f;

    [Header("受击")]
    public int hp = 5;
    public float hitStun = 0.22f;
    public float backstabMultiplier = 2f;   // 从背后打的伤害倍率
    public float knockback = 3.5f;

    [Header("外观（程序化，不用逐帧）")]
    public float bobAmp = 0.06f;        // 呼吸浮动
    public float bobSpeed = 2.2f;
    public float squash = 0.18f;        // 抬手时被压扁

    [Header("姿势图（可选，留空就用同一张）")]
    public Sprite spriteIdle;           // 站桩
    public Sprite spriteWindup;         // 抬手（预警）
    public Sprite spriteThrow;          // 扔出去那一瞬
    public Sprite spriteHit;            // 受击
    public Sprite spriteClap;           // 贴脸鼓掌
    public Sprite noteSprite;           // 扔出去的节目单（投掷物贴图）

    [Header("移动（远程怪：保持距离）")]
    public bool disableAutoMove = false;   // 勾上才不动；用反向开关，老场景里也默认会走
    public float preferredMin = 4f;    // 比这近就后退
    public float preferredMax = 7f;    // 比这远就前进
    public float moveSpeed = 1.8f;     // 前进速度
    public float retreatSpeed = 1.6f;  // 后退速度（比玩家慢，追得上）
    public LayerMask wallMask = ~0;    // 撞到这些层就停
    [Header("脚步（待机 / 攻击 / 移动共用）")]
    public Rigidbody2D body;          // 可选：拖上刚体，按速度自动走
    public float walkSpeedRef = 3f;   // 刚体速度 -> 步频的参考值
    public float walkSpeed01 = 0f;    // 也可以由 AI 直接写 0~1
    public float stepFreq = 8f;       // 每秒步数
    public float stepHeight = 0.07f;  // 每步起伏
    public float stepSwayDeg = 2.5f;  // 重心左右摆
    public float stepForward = 0.10f; // 攻击时前踏的距离
    [Header("动画手感（弹簧）")]
    public float springK = 220f;   // 刚度：越大越快到位
    public float springD = 20f;    // 阻尼：越大越不晃
    public float hitImpulse = 9f;  // 受击冲量

    [Header("调试")]
    public bool debugKeys = false;      // 只在编辑器里手动打开（J/K）
    public bool debugLog = false;       // 默认安静（发行版）

    // ---- 运行时 ----
    State state = State.Idle;
    float t;                 // 当前状态计时
    float cd;                // 投掷冷却
    float clapCd;
    Vector3 basePos;
    Transform visual;
    SpriteRenderer sr;
    Collider2D col;
    int hpLeft;
    Transform player;
    float flashT;
    bool loggedFound;
    float leanVal, leanVel, sxVal = 1f, sxVel, syVal = 1f, syVel, oyVal, oyVel;
    float hitLean = 1f;
    bool warnedNoteSprite;
    float walkPhase;
    float oxVal, oxVel;
    bool warnedNoPlayer;

    void Awake()
    {
        hpLeft = hp;

        // 老场景里已存在的实例，新加的参数可能是 0，这里补默认值，避免弹簧不工作
        if (springK <= 0.01f) springK = 220f;
        if (springD <= 0.01f) springD = 20f;
        if (hitImpulse <= 0.01f) hitImpulse = 9f;
        if (stepFreq <= 0.01f) stepFreq = 8f;
        if (stepHeight <= 0.001f) stepHeight = 0.07f;
        if (stepSwayDeg <= 0.001f) stepSwayDeg = 2.5f;
        if (stepForward <= 0.001f) stepForward = 0.10f;
        if (walkSpeedRef <= 0.01f) walkSpeedRef = 3f;
        if (preferredMax <= 0.01f) preferredMax = 7f;
        if (preferredMin <= 0.01f) preferredMin = 4f;
        if (moveSpeed <= 0.01f) moveSpeed = 1.8f;
        if (retreatSpeed <= 0.01f) retreatSpeed = 1.6f;
        col = GetComponent<Collider2D>();
        basePos = transform.position;

        // 视觉子物体：所有挤压/浮动都作用在它身上，碰撞体不动
        visual = transform.Find("Visual");
        if (visual == null)
        {
            var go = new GameObject("Visual");
            go.transform.SetParent(transform, false);
            visual = go.transform;
        }

        sr = visual.GetComponent<SpriteRenderer>();
        if (sr == null) sr = GetComponentInChildren<SpriteRenderer>();
        if (sr == null)
        {
            sr = visual.gameObject.AddComponent<SpriteRenderer>();
            Debug.LogWarning("[PaperAudience] 没找到 SpriteRenderer，已在 Visual 上补一个，记得拖贴图。");
        }

        // 没配站桩图就以当前贴图为准，避免换姿势时把默认图丢掉
        if (spriteIdle == null) spriteIdle = sr.sprite;

        player = FindPlayer();

        ApplyFacing();

        // 接触伤害箱：玩家撞到纸人就受伤、被弹开
        ContactDamage.Ensure(gameObject, 1, 0.8f);
    }

    void Update()
    {
        if (state == State.Dead) return;

        // 玩家可能是运行时才实例化/激活的，所以每帧补一次查找
        if (player == null) player = FindPlayer();

        // 转向玩家（原来固定朝一个方向，被绕背就不理人）
        if (player != null)
        {
            float fx = player.position.x - transform.position.x;
            if (Mathf.Abs(fx) > 0.05f)
            {
                int want = fx > 0f ? 1 : -1;
                if (want != facing) { facing = want; ApplyFacing(); }
            }
        }

        t += Time.deltaTime;
        cd -= Time.deltaTime;
        clapCd -= Time.deltaTime;
        flashT -= Time.deltaTime;

        Animate();

#if UNITY_EDITOR
        if (debugKeys) DebugInput();
#endif

        switch (state)
        {
            case State.Idle: TickIdle(); break;
            case State.Windup: if (t >= windup) Throw(); break;
            case State.Recover:
                // 投掷姿势只亮 0.15 秒，避免烤进图里的纸片一直挂在那里
                if (t >= 0.15f && spriteThrow != null && sr != null && sr.sprite == spriteThrow) ApplyPose(State.Idle);
                if (t >= recover) Enter(State.Idle);
                break;
            case State.Clap: if (t >= 0.25f) Enter(State.Idle); break;
            case State.Hit: if (t >= hitStun) Enter(State.Idle); break;
        }
    }

    // ---------------- 状态 ----------------
    void TickIdle()
    {
        TickMove();

        if (player == null) return;

        float dx = player.position.x - transform.position.x;
        float dy = Mathf.Abs(player.position.y - transform.position.y);

        // 玩家在背后：不看、不打（这就是"绕背"解法）
        bool inFront = dx * facing >= 0f;
        if (!inFront) return;

        if (dy > sameHeight) return;
        if (Mathf.Abs(dx) > clapRange && Mathf.Abs(dx) > detectRange) return;

        // 贴脸 → 鼓掌
        if (Mathf.Abs(dx) <= clapRange && clapCd <= 0f)
        {
            Clap();
            return;
        }

        // 远程 → 抬手
        if (Mathf.Abs(dx) <= detectRange && cd <= 0f)
        {
            Enter(State.Windup);
        }
    }

    /// <summary>远程怪的距离保持：太远走近、太近后退，背后不管。只改位置，朝向永远不变。</summary>
    void TickMove()
    {
        if (disableAutoMove || player == null) { walkSpeed01 = 0f; return; }

        float dx = player.position.x - transform.position.x;
        float dist = Mathf.Abs(dx);

        // 玩家在背后：站住不动（它不回头）
        if (dx * facing < 0f) { walkSpeed01 = 0f; return; }

        float dir = 0f;
        if (dist > preferredMax) dir = Mathf.Sign(dx);
        else if (dist < preferredMin) dir = -Mathf.Sign(dx);

        if (dir == 0f) { walkSpeed01 = 0f; return; }

        // 前面有墙就先停下，别一头撞进去
        // 注意：纸人自己的碰撞体是 Trigger，而 Physics2D 默认会命中 Trigger，
        // 直接用 Raycast 会在原地"撞到自己"，永远不移动。
        if (WallAhead(dir))
        {
            walkSpeed01 = 0f;
            return;
        }

        float spd = (dir * Mathf.Sign(dx) > 0f) ? moveSpeed : retreatSpeed;

        if (debugLog && Time.frameCount % 120 == 0)
            if (debugLog && Time.frameCount % 180 == 0) Debug.Log("[PaperAudience] 移动中 dist=" + dist.ToString("F1") + " dir=" + dir + " spd=" + spd.ToString("F1"));

        transform.position += Vector3.right * dir * spd * Time.deltaTime;

        // 动画层用 0~1 的速度驱动脚步；后退走慢一点，步子也小
        walkSpeed01 = Mathf.Clamp01(spd / Mathf.Max(0.01f, moveSpeed));
    }
    /// <summary>前方 0.8 米内有没有实体墙（跳过 Trigger、自己、玩家）。</summary>
    bool WallAhead(float dir)
    {
        var hits = Physics2D.RaycastAll(transform.position + Vector3.up * 1.2f, Vector3.right * dir, 0.8f, wallMask);
        for (int i = 0; i < hits.Length; i++)
        {
            var c = hits[i].collider;
            if (c == null) continue;
            if (c.isTrigger) continue;
            if (c.CompareTag("Player")) continue;
            if (c.transform != null && c.transform.IsChildOf(transform)) continue;
            return true;
        }
        return false;
    }

    /// <summary>受击：抬手(Windup)阶段不打断，只保留闪白/后仰的视觉；其它状态才进入 Hit。</summary>
    void EnterHitOrKeepWindup()
    {
        if (state == State.Windup) return;
        Enter(State.Hit);
    }

    void Enter(State s)
    {
        state = s;
        t = 0f;
        if (s != State.Idle) walkSpeed01 = 0f;   // 出招瞬间停下脚步
        ApplyPose(s);
    }

    /// <summary>按状态换姿势图；没配图就保持原样。</summary>
    void ApplyPose(State s)
    {
        if (sr == null) return;

        Sprite target = spriteIdle;
        if (s == State.Windup) target = spriteWindup;
        else if (s == State.Recover) target = spriteThrow;
        else if (s == State.Hit) target = spriteHit;
        else if (s == State.Clap) target = spriteClap;

        if (target != null && sr.sprite != target) sr.sprite = target;
    }

    void Throw()
    {
        if (noteSprite == null && !warnedNoteSprite)
        {
            warnedNoteSprite = true;
            Debug.LogWarning("[PaperAudience] Note Sprite 没配，投掷物会用程序白方块。把 paper_note 拖到 Note Sprite，或跑 Theater → 12。");
        }

        Vector3 origin = throwPoint != null ? throwPoint.position : transform.position + Vector3.up * 1.8f;

        int n = Mathf.Max(1, fanCount);
        for (int i = 0; i < n; i++)
        {
            float a = n == 1 ? 0f : Mathf.Lerp(-fanSpread * 0.5f, fanSpread * 0.5f, i / (float)(n - 1));
            Vector3 v3 = Quaternion.Euler(0f, 0f, a) * new Vector3(facing * throwSpeedX, throwSpeedY, 0f);
            PaperNote.Spawn(origin, new Vector2(v3.x, v3.y), 0f, 1, noteSprite, null, 1.25f);
                Sfx.PlayEShot();   // 无重力直线
        }
        cd = cooldown;
        Enter(State.Recover);
    }

    void Clap()
    {
        Sfx.PlayClap();
        var rb = player ? player.GetComponent<Rigidbody2D>() : null;
        if (rb != null)
        {
            float dir = Mathf.Sign(player.position.x - transform.position.x);
            rb.velocity = new Vector2(dir * clapKnockback, Mathf.Max(rb.velocity.y, 4f));
        }
        var dmg = player ? player.GetComponent<IDamageable>() : null;
        if (dmg != null) dmg.TakeDamage(clapDamage, transform.position);

        clapCd = clapCooldown;
        Enter(State.Clap);
    }

    // ---------------- 受击 ----------------
    /// <summary>远程小数命中没扣血时：也给一次受击(后仰)反馈。</summary>
    public void OnHitFeedback(Vector2 fromPosition)
    {
        if (state == State.Dead) return;
        hitLean = -Mathf.Sign(transform.position.x - fromPosition.x);
        leanVel += hitLean * hitImpulse * facing;
        syVel -= 2.5f;
        flashT = 0.12f;
        sr.color = Color.white;
        EnterHitOrKeepWindup();
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (state == State.Dead) return;

        bool fromBehind = Mathf.Sign(fromPosition.x - transform.position.x) != facing;

        // 受击方向：身体朝远离攻击者的方向弹
        hitLean = -Mathf.Sign(transform.position.x - fromPosition.x);
        leanVel += hitLean * hitImpulse * facing;
        syVel -= 2.5f;
        int real = fromBehind ? Mathf.RoundToInt(amount * backstabMultiplier) : amount;

        hpLeft -= real;
        flashT = 0.12f;
        sr.color = Color.white;

        // 轻击退
        transform.position += Vector3.right * Mathf.Sign(transform.position.x - fromPosition.x) * knockback * 0.1f;

        if (hpLeft <= 0) { Die(); return; }

        EnterHitOrKeepWindup();
    }

    void Die()
    {
        state = State.Dead;
        if (col) col.enabled = false;

        // 倒地（同贴图生成尸体） + 散成一地纸片
        Sfx.PlayEDie();
        EnemyDeathBody.Spawn(sr, transform.position.y, -facing);
        ScatterPaper(8, sr.sprite);

        Destroy(gameObject, 0.05f);
    }

    void ScatterPaper(int count, Sprite sprite)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("paper_scrap");
            go.transform.position = transform.position + Vector3.up * Random.Range(0.6f, 2.2f);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = new Color(1f, 1f, 1f, 0.9f);
            r.sortingOrder = sr.sortingOrder - 1;
            go.transform.localScale = Vector3.one * Random.Range(0.18f, 0.32f);
            var scrap = go.AddComponent<PaperScrap>();
            scrap.velocity = new Vector2(Random.Range(-4f, 4f), Random.Range(3f, 8f));
            scrap.spin = Random.Range(-360f, 360f);
        }
    }

    // ---------------- 表现 ----------------
    void Animate()
    {
        if (visual == null) return;

        // ---- 移动层：0 = 站住，1 = 全速 ----
        float speed = MoveSpeed01();
        if (speed > 0.01f) walkPhase += Time.deltaTime * stepFreq * Mathf.Max(0.5f, speed);

        float tx = 1f, ty = 1f, tlean = 0f, toy = 0f, tox = 0f;

        switch (state)
        {
            case State.Windup:
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, windup)));
                tx = 1f + squash * 0.55f * k;
                ty = 1f - squash * 0.55f * k;
                tlean = -6f * k * facing;
                toy = -0.02f * k;
                tox = -stepForward * 0.5f * k;          // 重心后坐
                break;
            }
            case State.Recover:
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / Mathf.Max(0.01f, recover)));
                tx = 1f - 0.07f * (1f - k);
                ty = 1f + 0.07f * (1f - k);
                tlean = 8f * (1f - k) * facing;
                tox = stepForward * (1f - k);           // 前踏一步，再收回来
                break;
            }
            case State.Clap:
            {
                float k = Mathf.Clamp01(t / 0.12f);
                tx = 1f + 0.05f * (1f - k);
                ty = 1f - 0.05f * (1f - k);
                tlean = 3f * (1f - k) * facing;
                tox = stepForward * 0.4f * (1f - k);    // 拍人的时候往前顶一下
                break;
            }
            default:
            {
                // 站住时：双层呼吸 + 极慢的重心摆动
                toy = Mathf.Sin(Time.time * bobSpeed) * bobAmp
                    + Mathf.Sin(Time.time * bobSpeed * 0.43f + 1.7f) * bobAmp * 0.6f;
                tlean = Mathf.Sin(Time.time * 0.8f + 0.5f) * 1.1f;
                break;
            }
        }

        // ---- 脚步：只在站立状态叠加；出招时必须停，否则会把攻击姿势搅乱 ----
        bool walking = speed > 0.01f && state == State.Idle;
        if (walking)
        {
            float s = Mathf.Sin(walkPhase);
            toy += Mathf.Abs(s) * stepHeight * speed;                        // 每步一颠
            tox += Mathf.Sin(walkPhase * 0.5f) * 0.035f * speed;             // 左右重心
            tlean += Mathf.Sin(walkPhase * 0.5f + 0.6f) * stepSwayDeg * speed; // 肩跟着摆
            if (Mathf.Abs(s) < 0.18f) ty *= 0.985f;                          // 落脚瞬间压一下
            toy -= stepHeight * 0.45f * speed;                               // 整体略沉，贴地
        }

        // 受击：给弹簧一个冲量，让它自己弹回来
        if (state == State.Hit) tlean += hitLean * 10f * facing;

        leanVal = Spring(leanVal, ref leanVel, tlean);
        sxVal = Spring(sxVal, ref sxVel, tx);
        syVal = Spring(syVal, ref syVel, ty);
        oyVal = Spring(oyVal, ref oyVel, toy);
        oxVal = Spring(oxVal, ref oxVel, tox);

        visual.localPosition = new Vector3(oxVal, oyVal, 0f);
        visual.localScale = new Vector3(sxVal, syVal, 1f);
        visual.localRotation = Quaternion.Euler(0f, 0f, leanVal);

        // 受击闪红
        sr.color = flashT > 0f ? new Color(1f, 0.55f, 0.55f) : Color.white;
    }

    /// <summary>0 = 站住，1 = 全速。AI 可以直接写 walkSpeed01，或拖个刚体让它自己算。</summary>
    float MoveSpeed01()
    {
        if (walkSpeed01 > 0.01f) return Mathf.Clamp01(walkSpeed01);
        if (body != null && body.bodyType == RigidbodyType2D.Dynamic)
            return Mathf.Clamp01(Mathf.Abs(body.velocity.x) / Mathf.Max(0.01f, walkSpeedRef));
        return 0f;
    }

    /// <summary>临界阻尼弹簧：cur 追 target，返回新值，vel 会被更新。</summary>
    float Spring(float cur, ref float vel, float target)
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f);
        float acc = (target - cur) * springK - vel * springD;
        vel += acc * dt;
        return cur + vel * dt;
    }

    void ApplyFacing()
    {
        var s = transform.localScale;
        s.x = Mathf.Abs(s.x) * (facing >= 0 ? 1f : -1f);
        transform.localScale = s;
    }

    // ---------------- 找玩家（懒查找，兼容"运行时才出现"的情况） ----------------
    Transform FindPlayer()
    {
        // 1) 标签
        var byTag = GameObject.FindWithTag("Player");
        if (byTag != null) { LogFound(byTag, "标签"); return byTag.transform; }

        // 2) 所有已加载场景，含未激活
        for (int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(s);
            if (!sc.isLoaded) continue;
            foreach (var root in sc.GetRootGameObjects())
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                    if (tr.CompareTag("Player")) { LogFound(tr.gameObject, "场景遍历"); return tr; }
        }

        // 3) 按 PlayerController 组件
        foreach (var mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
        {
            if (mb == null || !mb.gameObject.scene.IsValid()) continue;
            if (mb.GetType().Name == "PlayerController") { LogFound(mb.gameObject, "PlayerController"); return mb.gameObject.transform; }
        }

        if (!warnedNoPlayer)
        {
            warnedNoPlayer = true;
            Debug.LogWarning("[PaperAudience] 找不到玩家（tag / 场景遍历 / PlayerController 都失败），这只纸人不会出招。");
        }
        return null;
    }

    void LogFound(GameObject go, string how)
    {
        if (loggedFound) return;
        loggedFound = true;
        if (debugLog) Debug.Log("[PaperAudience] 找到玩家：" + go.name + "（" + how + "）");
    }

    void DebugInput()
    {
        if (player == null) return;
        if (Vector2.Distance(player.position, transform.position) > 3f) return;

        if (Input.GetKeyDown(KeyCode.J)) TakeDamage(1, player.position - Vector3.right * facing);
        if (Input.GetKeyDown(KeyCode.K)) TakeDamage(1, transform.position + Vector3.right * facing); // 模拟背刺
    }

    // 编辑/运行时都画：橙色线 = 识别方向与距离，黄圈 = 贴脸鼓掌范围
    void OnDrawGizmos()
    {
        Vector3 p = transform.position + Vector3.up * 1.5f;
        Gizmos.color = new Color(1f, 0.55f, 0.2f, 0.6f);
        Gizmos.DrawLine(p, p + Vector3.right * facing * detectRange);
        Gizmos.DrawWireSphere(p, clapRange);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0.2f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.right * facing * detectRange);
        Gizmos.DrawWireSphere(transform.position, clapRange);
    }
}

/// <summary>被打的东西实现这个接口（玩家以后接上）</summary>
public interface IDamageable
{
    void TakeDamage(int amount, Vector2 fromPosition);
}
















