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
    public float knockback = 6f;
    public float flashTime = 0.12f;

    SpriteRenderer[] rends;
    float flash;
    bool wasFlashing;

    bool dead;

    void Awake()
    {
        rends = GetComponentsInChildren<SpriteRenderer>(true);
        if (hp <= 0) hp = maxHp;
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (dead) return;

        // 闪避无敌帧：Dash 期间不受伤、不击退
        var pcInv = GetComponent<PlayerController>();
        if (pcInv != null && pcInv.IsDashing)
        {
            Debug.Log("[PlayerHurt] 闪避无敌，伤害被闪掉");
            return;
        }

        hp -= amount;
        flash = flashTime;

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
        var pc = GetComponent<PlayerController>();
        var vsD = GetComponent<VisualSwitcher>();
        if (vsD != null) vsD.SetDeath(true, pc != null && pc.facing >= 0 ? 1f : -1f);
        if (pc != null) pc.enabled = false;
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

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
            SceneManager.LoadScene("Act1_Level");
            yield break;
        }

        // 简单：显示「又一遍……」，回当前房间起点
        yield return ShowDeathText(0.7f);

        if (vsD != null) vsD.SetDeath(false);
        if (respawn != null) respawn.TeleportToAreaStart();
        hp = maxHp;
        if (rb != null) rb.velocity = Vector2.zero;
        SetTint(Color.white);
        wasFlashing = false;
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
        t.text = "第一乐章第一小节";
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
        if (rends == null || rends.Length == 0) return;

        flash -= Time.deltaTime;
        bool on = flash > 0f;

        // 只在状态切换时改颜色，避免每帧刷材质
        if (on && !wasFlashing) SetTint(new Color(1f, 0.55f, 0.55f, 1f));
        else if (!on && wasFlashing) SetTint(Color.white);

        wasFlashing = on;
    }

    void SetTint(Color c)
    {
        for (int i = 0; i < rends.Length; i++)
            if (rends[i] != null) rends[i].color = c;
    }
}
