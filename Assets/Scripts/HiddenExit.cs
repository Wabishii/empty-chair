using System.Collections;
using UnityEngine;

/// <summary>
/// 隐藏区域出口：角色走到触发器里 → 渐黑 → 回到主路径的指定位置。
/// 挂在隐藏区尽头的出口物体上。
/// </summary>
public class HiddenExit : MonoBehaviour
{
    public Transform player;
    public PlayerController pc;
    public AreaTransition areaTr;

    [Header("回到哪里")]
    public int targetArea = 5;        // 第 6 屏（索引从 0 开始）
    public float enterOffset = 1.4f;  // 距离该屏左边缘多远
    public float standY = 2.7f;

    bool busy;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (busy) return;
        if (!other.CompareTag("Player")) return;
        StartCoroutine(Go());
    }

    IEnumerator Go()
    {
        busy = true;
        if (pc != null) pc.enabled = false;
        var rb = player.GetComponent<Rigidbody2D>();
        if (rb != null) rb.velocity = Vector2.zero;

        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeOut(0.30f);
        else
            yield return new WaitForSeconds(0.30f);

        if (areaTr != null)
        {
            areaTr.inHiddenArea = false;
            areaTr.ApplyCamY(false);
            areaTr.ForceArea(targetArea);
            player.position = new Vector3(targetArea * areaTr.AreaWidth + enterOffset, standY, 0f);
            areaTr.SnapCameraToPlayer();
        }
        if (rb != null) rb.velocity = Vector2.zero;

        yield return null;

        if (ScreenFader.Instance != null)
            yield return ScreenFader.Instance.FadeIn(0.30f);

        if (pc != null) pc.enabled = true;
        Debug.Log($"[Hidden] 已返回主路径 targetArea={targetArea} pos={player.position} inHidden={areaTr.inHiddenArea}");
        busy = false;
    }
}
