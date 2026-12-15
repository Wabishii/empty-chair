using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Boss 战管理器：进场锁门、显示血条、相机在整个场地内自由跟随。
/// 正式 Boss 是队友做的 BossPaper（三阶段纸偶）。
/// </summary>
public class BossFight : MonoBehaviour
{
    [Header("引用")]
    public CameraFollow camFollow;
    public PlayerController player;
    public CanvasGroup barGroup;
    public Image barFill;
    public Text bossName;
    public Collider2D leftDoor;
    public Collider2D rightDoor;

    [Header("场地")]
    public float arenaLeft = 0f;
    public float arenaRight = 56.7f;
    public float cameraHalfWidth = 12.8f;

    [Header("Boss")]
    public float bossTriggerX = 40f;      // 玩家越过这里，战斗开始
    public BossPaper boss;

    bool started;
    bool cleared;

    void Start()
    {
        Time.timeScale = 1f;
        if (barGroup != null) { barGroup.alpha = 0f; barGroup.blocksRaycasts = false; }
        if (leftDoor != null) leftDoor.enabled = false;
        if (rightDoor != null) rightDoor.enabled = false;
        ApplyCameraBounds();
        if (bossName != null) bossName.text = "纸 偶";
    }

    void Update()
    {
        if (!started && player != null && player.transform.position.x > bossTriggerX)
            StartFight();

        if (started && !cleared)
        {
            if (boss == null || boss.IsDead)
            {
                HandleDefeated();
            }
            else if (barFill != null)
            {
                float f = Mathf.Clamp01((float)boss.Hp / Mathf.Max(1, boss.MaxHp));
                barFill.fillAmount = f;
            }
        }
    }

    void StartFight()
    {
        started = true;
        if (leftDoor != null) leftDoor.enabled = true;
        if (rightDoor != null) rightDoor.enabled = true;
        if (barGroup != null) barGroup.alpha = 1f;
        Debug.Log($"[Boss] 战斗开始，boss={(boss != null)} hp={(boss != null ? boss.Hp : -1)}");
    }

    void HandleDefeated()
    {
        cleared = true;
        if (leftDoor != null) leftDoor.enabled = false;
        if (rightDoor != null) rightDoor.enabled = false;
        if (barGroup != null) StartCoroutine(FadeBarOut());
        Debug.Log("[Boss] 已击败");
    }

    System.Collections.IEnumerator FadeBarOut()
    {
        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.unscaledDeltaTime;
            barGroup.alpha = 1f - Mathf.Clamp01(t / 1.2f);
            yield return null;
        }
        barGroup.alpha = 0f;
    }

    void ApplyCameraBounds()
    {
        if (camFollow == null) return;
        camFollow.minX = arenaLeft + cameraHalfWidth;
        camFollow.maxX = arenaRight - cameraHalfWidth;
    }
}
