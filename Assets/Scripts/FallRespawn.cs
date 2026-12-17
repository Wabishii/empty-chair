using System.Collections;
using UnityEngine;

/// <summary>
/// 掉坑判定：角色掉到死亡线以下 → 渐黑 → 回到最近的安全落脚点 → 渐亮。
/// 安全点 = 最近一次「站在地面上」的位置，所以不会掉回坑里。
/// </summary>
public class FallRespawn : MonoBehaviour
{
    public Transform player;
    public PlayerController pc;
    public float deathY = -3f;          // 掉到这个世界高度以下算摔死
    public float respawnY = 2.7f;       // 落到新区域的站立高度
    public AreaTransition areaTr;       // 掉下去切到下一屏
    public float hiddenX = 200f;        // 隐藏区域起点
    public bool useHiddenArea = true;   // true=掉进隐藏区，false=直接下一屏

    Vector3 lastSafe;
    bool busy;

    public int deathCount;

    void Start()
    {
        if (player != null) lastSafe = player.position;
    }

    void Update()
    {
        if (busy || player == null) return;

        // 站得住 + 在死亡线之上 → 记录安全点
        if (pc != null && pc.Grounded && player.position.y > deathY + 1f)
            lastSafe = player.position;

        if (player.position.y < deathY)
            StartCoroutine(Respawn());
    }

    /// <summary>死亡后回到当前屏的起点（给 PlayerHurt 调）</summary>
    public void TeleportToAreaStart()
    {
        if (player == null) return;
        if (areaTr == null) { player.position = lastSafe; return; }

        int cur = areaTr.CurrentArea;
        if (areaTr.inHiddenArea) { areaTr.inHiddenArea = false; areaTr.ApplyCamY(false); }
        areaTr.ForceArea(cur);
        player.position = new Vector3(cur * areaTr.AreaWidth + 1.4f, respawnY, 0f);
        areaTr.SnapCameraToPlayer();
        lastSafe = player.position;
    }

    IEnumerator Respawn()
    {
        busy = true;
        deathCount++;
        if (pc != null) pc.enabled = false;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeOut(0.30f);
        else
            yield return new WaitForSeconds(0.30f);

        // 掉下去 → 隐藏区域
        Vector3 target;
        if (areaTr != null && useHiddenArea)
        {
            areaTr.inHiddenArea = true;
            areaTr.ApplyCamY(true);
            areaTr.SnapCameraTo(hiddenX + 9.6f);   // 隐藏房宽 19.2，不是房间宽 25.2
            target = new Vector3(hiddenX + 1.6f, respawnY, 0f);
        }
        else if (areaTr != null)
        {
            int cur = areaTr.CurrentArea;
            int next = Mathf.Min(cur + 1, areaTr.AreaCount - 1);
            areaTr.ForceArea(next);
            target = new Vector3(next * areaTr.AreaWidth + 1.4f, respawnY, 0f);
        }
        else
        {
            target = lastSafe;
        }

        if (rb != null) rb.velocity = Vector2.zero;
        player.position = target;
        if (areaTr != null) areaTr.SnapCameraToPlayer();
        if (pc != null) pc.HurtLock(0.1f);

        yield return null;

        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeIn(0.25f);

        if (pc != null) pc.enabled = true;
        Debug.Log($"[Fall] 掉坑第 {deathCount} 次，落到 {target}");
        busy = false;
    }
}
