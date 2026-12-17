using System.Collections;
using UnityEngine;

/// <summary>
/// 玩家攻击：
///   J = 断弦鞭（近战扇形，伤害高，冷却短）
///   K = 指挥棒（远程音符弹，伤害低，冷却长）
/// 两者都走 IDamageable，敌人的背刺加成会自动生效。
/// </summary>
public class PlayerAttack : MonoBehaviour
{
    public PlayerController pc;

    [Header("近战（断弦鞭）")]
    public int meleeDamage = 1;
    public float meleeRange = 1.20f;   // 判定圆心距角色（原 0.95，加长一个手臂）
    public float meleeRadius = 1.20f;  // 判定圆半径（原 0.95）
    public float meleeCooldown = 0.34f;
    public float meleeWindup = 0.06f;
    public float meleeRecover = 0.10f;

    [Header("远程（音符弹）")]
    public float rangedDamage = 0.1f;   // 初始远程伤害 0.25→0.1：每 10 次命中合计 1 点
    public float rangedCooldown = 0.62f;
    public float rangedSpeed = 14f;
    public float rangedLife = 1.6f;
    public Sprite noteSprite;

    [Header("近战刀光（代码绘制）")]
    public Sprite slashSprite;
    public float slashLife = 0.20f;
    public Vector2 slashOffset = new Vector2(0.50f, 1.15f);
    public bool useCodeSlash = false;   // 动画帧自带弧线时关；换成无弧线帧后打开

    [Header("视觉")]
    public Sprite whipSprite;
    public float whipLife = 0.16f;
    public int sortingOrder = 30;

    float meleeCd, rangedCd;
    bool busy;

    void Update()
    {
        if (TimeScaleHub.IsModal) return;      // 暂停/选择界面时不响应攻击输入
        meleeCd -= Time.deltaTime;
        rangedCd -= Time.deltaTime;

        if (SettingsPanel.IsOpen) return;      // 设置面板打开时不响应游戏操作

        if (KeyBinds.Down(GameAction.Melee) && meleeCd <= 0f && !busy)
            StartCoroutine(Melee());

        if (KeyBinds.Down(GameAction.Ranged) && rangedCd <= 0f && !busy)
            Ranged();
    }

    IEnumerator Melee()
    {
        busy = true;
        meleeCd = meleeCooldown + meleeWindup + meleeRecover;

        if (meleeWindup > 0f) yield return new WaitForSeconds(meleeWindup);

        int dir = pc != null ? pc.facing : 1;
        Vector2 center = (Vector2)transform.position
                       + new Vector2(dir * meleeRange, 1.0f);

        // 攻击动作：有动画帧（自带白色弧线）就只播动画，不再叠 fx_whip
        var vsw = GetComponent<VisualSwitcher>();
        bool hasAtkAnim = vsw != null && vsw.attackAnim != null
                          && vsw.attackAnim.frames != null && vsw.attackAnim.frames.Length > 0;
        if (useCodeSlash) SpawnSlash(dir);
        else if (!hasAtkAnim) SpawnWhip(dir, center);
        Sfx.PlayWhip();
        if (vsw != null) vsw.PlayAttack();

        // 判定
        var hits = Physics2D.OverlapCircleAll(center, meleeRadius);
        int count = 0;
        foreach (var h in hits)
        {
            if (h == null) continue;
            if (h.transform.IsChildOf(transform)) continue;      // 自己
            var d = h.GetComponentInParent<IDamageable>();
            if (d == null)
            {
                // 兜底：没实现接口但挂着 PaperAudience 的也能打
                var pa = h.GetComponentInParent<PaperAudience>();
                if (pa != null) { pa.TakeDamage(meleeDamage, transform.position); count++; }
                continue;
            }
            if (d is PlayerHurt) continue;                        // 别打自己
            d.TakeDamage(meleeDamage, transform.position);
            count++;
        }
        if (count > 0)
        {
            HitStop();
            Sfx.PlayHit();
            if (CameraShake.Instance != null) CameraShake.Instance.Shake(0.13f, 0.16f);
        }

        if (meleeRecover > 0f) yield return new WaitForSeconds(meleeRecover);
        busy = false;
    }

    void Ranged()
    {
        rangedCd = rangedCooldown;
        int dir = pc != null ? pc.facing : 1;

        Sfx.PlayNote();
        var go = new GameObject("NoteShot");
        go.transform.position = transform.position + new Vector3(dir * 0.7f, 1.05f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = noteSprite;
        sr.sortingOrder = sortingOrder;
        if (dir < 0) go.transform.localScale = new Vector3(-1f, 1f, 1f);

        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.28f;

        var shot = go.AddComponent<NoteShot>();
        shot.Init(dir * rangedSpeed, rangedDamage, rangedLife, transform);
    }

    void SpawnSlash(int dir)
    {
        if (slashSprite == null) return;
        var go = new GameObject("WhipSlash");
        go.transform.position = transform.position
            + new Vector3(dir * slashOffset.x, slashOffset.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = slashSprite;
        sr.sortingOrder = sortingOrder - 1;
        StartCoroutine(FadeSlash(go, sr, dir));
    }

    IEnumerator FadeSlash(GameObject go, SpriteRenderer sr, int dir)
    {
        float t = 0f;
        Color c = sr.color;
        while (t < slashLife)
        {
            t += Time.deltaTime;
            float f = Mathf.Clamp01(t / slashLife);
            c.a = 1f - f;
            sr.color = c;
            float sc = 1f + 0.10f * f;
            go.transform.localScale = new Vector3(dir * sc, sc, 1f);
            yield return null;
        }
        Destroy(go);
    }

    void SpawnWhip(int dir, Vector2 center)
    {
        if (whipSprite == null) return;
        var go = new GameObject("WhipFX");
        go.transform.position = new Vector3(center.x + dir * 0.35f, center.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = whipSprite;
        sr.sortingOrder = sortingOrder - 1;
        go.transform.localScale = new Vector3(dir * 1.0f, 1.0f, 1f);
        StartCoroutine(FadeWhip(go, sr));
    }

    IEnumerator FadeWhip(GameObject go, SpriteRenderer sr)
    {
        float t = 0f;
        var c = sr.color;
        Vector3 s0 = go.transform.localScale;
        while (t < whipLife)
        {
            t += Time.deltaTime;
            float f = Mathf.Clamp01(t / whipLife);
            c.a = 1f - f;
            sr.color = c;
            go.transform.localScale = new Vector3(s0.x * (1f + 0.25f * f), s0.y * (1f + 0.25f * f), 1f);
            yield return null;
        }
        Destroy(go);
    }

    /// <summary>命中时轻微顿帧，增加打击感</summary>
    void HitStop()
    {
        StartCoroutine(HitStopRoutine());
    }

    IEnumerator HitStopRoutine()
    {
        TimeScaleHub.PushSlow(0.05f);
        yield return new WaitForSecondsRealtime(0.045f);
        TimeScaleHub.PopSlow(0.05f);
    }
}
