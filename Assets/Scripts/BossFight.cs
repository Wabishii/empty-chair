using UnityEngine;
using UnityEngine.Playables;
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
    public PlayableDirector introDirector;      // Boss 登场名卡（Timeline）
    public AudioClip endBgm;                    // 剧终音乐

    [Header("结算")]
    public CanvasGroup endGroup;
    public Text endTitle;
    public Text endHint;
    public string mainMenuScene = "MainMenu";
    public float endHold = 4f;

    bool started;
    bool cleared;

    void Start()
    {
        Time.timeScale = 1f;
        if (endGroup != null) { endGroup.alpha = 0f; endGroup.blocksRaycasts = false; }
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
        if (introDirector != null) introDirector.Play();     // Timeline：名卡
        Debug.Log($"[Boss] 战斗开始，boss={(boss != null)} hp={(boss != null ? boss.Hp : -1)}");
    }

    void HandleDefeated()
    {
        cleared = true;
        if (leftDoor != null) leftDoor.enabled = false;
        if (rightDoor != null) rightDoor.enabled = false;
        if (barGroup != null) StartCoroutine(FadeBarOut());
        // 每一关打完三选一：Boss 击败后先选奖励，再放剧终
        if (endGroup != null) RewardUI.Show("终  幕 · 选择一项", () => StartCoroutine(ShowEnding()));
        PlayerPrefs.SetInt("ec_boss_cleared", 1);
        PlayerPrefs.Save();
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

    System.Collections.IEnumerator ShowEnding()
    {
        if (endBgm != null && BgmPlayer.Instance != null) BgmPlayer.Instance.PlayClip(endBgm);   // 剧终音乐
        yield return new WaitForSecondsRealtime(1.0f);
        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.unscaledDeltaTime;
            endGroup.alpha = Mathf.Clamp01(t / 1.2f);
            yield return null;
        }
        endGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(endHold);
        UnityEngine.SceneManagement.SceneManager.LoadScene(mainMenuScene);
    }

    void ApplyCameraBounds()
    {
        if (camFollow == null) return;
        camFollow.minX = arenaLeft + cameraHalfWidth;
        camFollow.maxX = arenaRight - cameraHalfWidth;
    }
}
