using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 演示用：让主角能被纸人打到。
/// 挂在带 Player 标签的物体上（PlayerController 的根节点），
/// 受击时把所有子 SpriteRenderer 闪红、并给一个击退。
/// 正式版请换成真正的玩家血量系统，这个只用于验证敌人。
/// </summary>
public class PlayerHurt : MonoBehaviour, IDamageable
{
    public int maxHp = 5;
    public int hp = 5;
    public FallRespawn respawn;
    public bool useRespawnPos;          // 没有 FallRespawn 的场景（Boss 场）用固定复活点
    public Vector2 respawnPos = new Vector2(8f, 2.7f);
    public float respawnInvuln = 1.2f;  // 复活后短暂无敌
    public float knockback = 6f;
    public float flashTime = 0.12f;

    [Header("受伤无敌帧（闪烁）")]
    public float invulnTime = 0.9f;          // 受伤后的无敌时间（秒）
    public float blinkInterval = 0.06f;     // 闪烁切换间隔（秒）
    [Range(0f, 1f)] public float blinkAlpha = 0.3f;   // 闪烁时的透明度

    SpriteRenderer[] rends;
    float flash;
    Color appliedColor = Color.white;

    float invuln;       // 无敌帧剩余时间
    float blinkT;       // 闪烁计时
    bool blinkOn;       // 当前是否处于「半透明」的那一拍

    bool dead;
    float invulnT;

    /// <summary>死亡流程中（供 BossStringPull 判控制权）。</summary>
    public bool IsDeadOrDying => dead;

    void Awake()
    {
        rends = GetComponentsInChildren<SpriteRenderer>(true);
        if (hp <= 0) hp = maxHp;
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (dead) return;
        if (invulnT > 0f) return;      // 复活无敌

        // 受伤后的无敌帧：这段时间内再被打也不掉血、不击退
        if (invuln > 0f) return;

        // 闪避无敌帧：Dash 期间不受伤、不击退
        var pcInv = GetComponent<PlayerController>();
        if (pcInv != null && pcInv.IsDashInvulnerable)
        {
            Debug.Log("[PlayerHurt] 闪避无敌，伤害被闪掉");
            return;
        }

        hp -= amount;
        flash = flashTime;
        invuln = Mathf.Max(0f, invulnTime);   // 开始无敌帧 + 闪烁
        blinkT = 0f;
        blinkOn = true;

        var rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            float dir = Mathf.Sign(transform.position.x - fromPosition.x);
            rb.velocity = new Vector2(dir * knockback, Mathf.Max(rb.velocity.y, 3f));

            // 让 PlayerController 进入受击硬直，否则击退会被它每帧的速度控制抹掉
            var pc = GetComponent<PlayerController>();
            if (pc != null) pc.HurtLock(0.20f);

            // 受击动画：后仰 + 压扁
            var sw = GetComponent<VisualSwitcher>();
            if (sw != null) sw.PlayHurt(dir);
        }

        Sfx.PlayHurt();
        if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.20f, 0.22f);

        Debug.Log("[PlayerHurt] 受到 " + amount + " 点伤害，剩余 " + Mathf.Max(hp, 0));

        if (hp <= 0) StartCoroutine(DeathRoutine());
    }

    System.Collections.IEnumerator DeathRoutine()
    {
        dead = true;
        hp = 0;
        invulnT = 0f;
        var pull = FindObjectOfType<BossStringPull>();
        if (pull != null) pull.Stop();          // 死亡时解除提线，别再拽尸体
        var pc = GetComponent<PlayerController>();
        var vsD = GetComponent<VisualSwitcher>();
        if (vsD != null) vsD.SetDeath(true, pc != null && pc.facing >= 0 ? 1f : -1f);
        if (pc != null) pc.enabled = false;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

        // 先让死亡动画（倒下）播完大半再黑屏
        yield return new WaitForSeconds(0.9f);

        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeOut(0.45f);
        else
            yield return new WaitForSeconds(0.45f);

        bool hard = Difficulty.Hard;

        if (hard)
        {
            // 困难：黑屏显示「又一遍……」，然后从头开始
            yield return ShowDeathText(1.4f);
            GameState.ClearAll();
            GameState.SkipIntro = true;       // 困难死亡也跳过开场苏醒与章节卡
            GameState.SkipChapter = true;
            SceneManager.LoadScene("Act1_Level");
            yield break;
        }

        // 简单：显示「又一遍……」，重载当前场景，从当前房间起点重新开始（关卡进度重置）
        yield return ShowDeathText(0.7f);
        var atD = FindObjectOfType<AreaTransition>();
        GameState.PendingRoom = atD != null ? atD.CurrentArea : -1;
        GameState.SkipIntro = true;
        GameState.SkipChapter = true;        // 复活不播章节卡（09）
        TimeScaleHub.ResetAll();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        yield break;
        if (rb != null) rb.velocity = Vector2.zero;
        invuln = 0f;
        blinkOn = false;
        appliedColor = Color.white;
        SetTint(Color.white);
        flash = 0f;

        yield return null;

        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeIn(0.45f);

        if (pc != null) pc.enabled = true;
        dead = false;
        Debug.Log("[PlayerHurt] 已重生，血量回满");
    }

    /// <summary>黑屏上淡入一行「又一遍……」，停留 hold 秒后销毁</summary>
    System.Collections.IEnumerator ShowDeathText(float hold)
    {
        var go = new GameObject("DeathTextCanvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 3000;

        var tgo = new GameObject("T");
        tgo.transform.SetParent(go.transform, false);
        var rt = tgo.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(900f, 80f);
        var t = tgo.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 40;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.85f, 0.82f, 0.75f, 0f);
        t.text = "从第一个小节再来一遍。";
        t.raycastTarget = false;

        float k = 0f;
        while (k < 0.35f)
        {
            k += Time.unscaledDeltaTime;
            var c = t.color; c.a = Mathf.Clamp01(k / 0.35f); t.color = c;
            yield return null;
        }
        yield return new WaitForSecondsRealtime(hold);
        Destroy(go);
    }

    void Update()
    {
        if (invulnT > 0f) invulnT -= Time.deltaTime;
        if (rends == null || rends.Length == 0) return;

        // 无敌帧计时 + 闪烁（on/off 交替）
        if (invuln > 0f)
        {
            invuln -= Time.deltaTime;
            blinkT -= Time.deltaTime;
            if (blinkT <= 0f)
            {
                blinkT = Mathf.Max(0.02f, blinkInterval);
                blinkOn = !blinkOn;
            }
            if (invuln <= 0f) blinkOn = false;   // 无敌结束：恢复不透明
        }
        else if (blinkOn) blinkOn = false;

        flash -= Time.deltaTime;
        bool on = flash > 0f;

        // 受击闪红 + 无敌帧半透明闪烁 = 最终颜色
        Color target = on ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white;
        if (invuln > 0f && blinkOn) target.a = blinkAlpha;

        // 只在状态切换时改颜色，避免每帧刷材质
        if (target != appliedColor)
        {
            appliedColor = target;
            SetTint(target);
        }
    }

    void SetTint(Color c)
    {
        for (int i = 0; i < rends.Length; i++)
            if (rends[i] != null) rends[i].color = c;
    }
}
