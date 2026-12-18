// ============================================================
//  BossStringPull.cs —— 二阶段「提线」把玩家拽过去
//  提线出现后，玩家被慢慢拉向 Boss；
//  按跳跃可以挣脱（会给一次向上弹开），否则会被拉到身前。
// ============================================================
using UnityEngine;

public class BossStringPull : MonoBehaviour
{
    public float pullSpeed = 3.2f;      // 拉扯速度
    public float pullTime = 1.4f;       // 最多拉多久
    public float reachDist = 2.2f;      // 拉到这么近就停
    public float escapeBoost = 7.5f;    // 挣脱时的上跳速度
    public float escapePush = 4f;       // 挣脱时的反方向速度

    Rigidbody2D rb;
    Transform target;
    PlayerController pc;      // 拉的时候先关掉玩家自己的控制，否则速度每帧被覆盖
    float timer;
    bool active;
    bool jumpQueued;
    bool heldControl;

    public void Play(Transform player)
    {
        if (player == null) return;
        target = player;
        rb = player.GetComponent<Rigidbody2D>();
        pc = player.GetComponent<PlayerController>();
        timer = pullTime;
        active = rb != null;
        jumpQueued = false;
        heldControl = false;
        if (active && pc != null && pc.enabled)          // 只在我们真的关掉它时才记下
        {
            pc.enabled = false;
            heldControl = true;
        }
    }

    public void Stop()
    {
        if (!active && !heldControl) return;
        active = false;
        jumpQueued = false;
        if (heldControl && pc != null)
        {
            var hurt = pc.GetComponent<PlayerHurt>();
            bool dying = hurt != null && hurt.IsDeadOrDying;
            if (!dying) pc.enabled = true;                 // 死亡/过场中不抢着还控制权
            heldControl = false;
        }
    }

    void Update()
    {
        // 在 Update 缓存按键，FixedUpdate 只消费一次（避免短按落在两次物理更新之间被漏掉）
        if (active && !TimeScaleHub.IsModal && KeyBinds.Down(GameAction.Jump)) jumpQueued = true;
    }

    void OnDisable() { Stop(); }   // Boss 死了/被销毁也要把控制权还回去

    void FixedUpdate()
    {
        if (!active || target == null || rb == null) return;

        timer -= Time.fixedDeltaTime;
        if (timer <= 0f) { Stop(); return; }

        // 按跳跃 = 挣脱
        if (jumpQueued)
        {
            jumpQueued = false;
            Vector2 away = (target.position - transform.position).normalized;
            rb.velocity = new Vector2(away.x * escapePush, escapeBoost);
            Stop();
            Debug.Log("[StringPull] 玩家挣脱");
            return;
        }

        Vector2 toBoss = (Vector2)transform.position - (Vector2)target.position;
        float dist = Mathf.Abs(toBoss.x);
        if (dist <= reachDist) { rb.velocity = new Vector2(0f, rb.velocity.y); Stop(); return; }

        // 横向拉向 Boss，纵向保持玩家自己的重力
        float dir = Mathf.Sign(toBoss.x);
        rb.velocity = new Vector2(dir * pullSpeed, rb.velocity.y);
    }
}


