using UnityEngine;
using UnityEngine.Playables;
using Cinemachine;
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
    public BossPaper boss;            // 中 Boss：纸侯爵
    public BossDuelist duelist;       // 最终 Boss：首席（刀剑 Boss）
    public PlayableDirector introDirector;      // Boss 登场名卡（Timeline）
    public CinemachineVirtualCamera introCam;   // Boss 登场特写（第二台 vcam）
    public AudioClip endBgm;                    // 剧终音乐

    [Header("最终掉落 / 结局")]
    public Sprite dropSprite;               // 掉落物贴图
    public string endingScene = "EndingA";

    [Header("Boss 定位 / 掉落配置")]
    public bool isFinalBoss = true;
    public string nextScene = "Act2_Level";         // 非最终 Boss：拾取后走向的场景
    public string dropItemId = "violin_broken";
    public string dropItemName = "缺琴头的小提琴";
    [TextArea] public string[] dropLore;
    public string requireItemId = "neck";
    public string synthItemId = "violin";
    public string synthName = "小提琴";
    [TextArea] public string[] synthLore;

    [Header("结算")]
    public CanvasGroup endGroup;
    public Text endTitle;
    public Text endHint;
    public string mainMenuScene = "MainMenu";
    public float endHold = 4f;

    int BossHp => boss != null ? boss.Hp : (duelist != null ? duelist.Hp : 0);
    int BossMaxHp => boss != null ? boss.MaxHp : (duelist != null ? duelist.MaxHp : 1);
    bool BossDead => boss != null ? boss.IsDead : (duelist != null ? duelist.IsDead : true);

    bool started;
    bool cleared;
    bool dropSpawned;
    bool goingEnding;
    bool dropHintShown;

    bool HasBossDrop()
    {
        if (GameState.HasItem(dropItemId)) return true;
        if (!string.IsNullOrEmpty(synthItemId) && GameState.HasItem(synthItemId)) return true;
        return false;
    }

    static string BossClearedKey(string scene) { return "ec_bf_" + scene + "_cleared"; }

    void Start()
    {
        Time.timeScale = 1f;
        string bfs = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        GameState.SaveProgress(bfs, -1);
        if (PlayerPrefs.GetInt(BossClearedKey(bfs), 0) == 1)
        {
            RestoreCleared(bfs);
            return;
        }
        if (endGroup != null) { endGroup.alpha = 0f; endGroup.blocksRaycasts = false; }
        if (barGroup != null) { barGroup.alpha = 0f; barGroup.blocksRaycasts = false; }
        if (leftDoor != null) leftDoor.enabled = false;
        if (rightDoor != null) rightDoor.enabled = false;
        ApplyCameraBounds();
        if (bossName != null) bossName.text = duelist != null ? "首 席" : "纸侯爵";

        // Boss 碰撞体设为 Trigger：玩家可以穿过 Boss，不再像一堵墙
        if (boss != null)
            foreach (var c in boss.GetComponentsInChildren<Collider2D>(true)) c.isTrigger = true;

        // 开场前锁住 Boss：不追击、不受伤、无接触伤害（正式开战才解锁）
        LockBoss(true);
    }

    // 继续演出：这关 Boss 已击败且已选过奖励 → 恢复战后状态（Boss 不再出现、掉落物重新生成），不重打也不重发奖励
    void RestoreCleared(string bfs)
    {
        started = true;
        cleared = true;
        if (endGroup != null) { endGroup.alpha = 0f; endGroup.blocksRaycasts = false; }
        if (barGroup != null) { barGroup.alpha = 0f; barGroup.blocksRaycasts = false; }
        if (leftDoor != null) leftDoor.enabled = false;
        if (rightDoor != null) rightDoor.enabled = false;
        if (bossName != null) bossName.text = duelist != null ? "首 席" : "纸侯爵";
        if (boss != null) { boss.fightLocked = true; boss.enabled = false; boss.gameObject.SetActive(false); }
        if (duelist != null) { duelist.fightLocked = true; duelist.enabled = false; duelist.gameObject.SetActive(false); }
        ApplyCameraBounds();
        SpawnFinalDrop();
        Debug.Log($"[Boss] 继续演出：{bfs} 已通关过 Boss，直接恢复战后状态（掉落物重新出现，不重发奖励）");
    }

    /// <summary>开场前 / 结束后锁住或解锁 Boss 的 AI、受伤与接触伤害。</summary>
    void LockBoss(bool locked)
    {
        if (boss != null) LockOne(boss.gameObject, locked, () => boss.fightLocked = locked,
                                  v => { boss.fightLocked = v; boss.enabled = !v; });
        if (duelist != null) LockOne(duelist.gameObject, locked, () => duelist.fightLocked = locked,
                                     v => { duelist.fightLocked = v; duelist.enabled = !v; });
    }

    void LockOne(GameObject go, bool locked, System.Action setFlag, System.Action<bool> apply)
    {
        if (go == null) return;
        apply(locked);
        foreach (var c in go.GetComponents<ContactDamage>())
        {
            if (locked) { c.Deactivate(); c.enabled = false; }
            else { c.active = true; c.enabled = true; }
        }
    }

    void Update()
    {
        if (!started && player != null && player.transform.position.x > bossTriggerX)
            StartFight();

        if (started && !cleared)
        {
            if (BossDead)
            {
                HandleDefeated();
            }
            else if (barFill != null)
            {
                float f = Mathf.Clamp01((float)BossHp / Mathf.Max(1, BossMaxHp));
                barFill.fillAmount = f;
            }
        }

        // 打完 Boss + 拾取过掉落物，走到场地右端 → 最终 Boss 进结局 A / 中 Boss 进下一关
        if (cleared && dropSpawned && !goingEnding && player != null
            && player.transform.position.x > arenaRight - 2.5f)
        {
            // 必须先拾取掉落物（否则不该跳过；提示回去捡）
            if (!HasBossDrop())
            {
                if (!dropHintShown)
                {
                    dropHintShown = true;
                    SimpleLore.Show("", new[] { "先回头拾起刚才掉落的「" + dropItemName + "」吧。" }, 4.5f);
                }
                return;
            }
            goingEnding = true;
            string target = isFinalBoss ? endingScene : nextScene;
            Debug.Log($"[Boss] 离开场地 → {target}（isFinalBoss={isFinalBoss}）");
            UnityEngine.SceneManagement.SceneManager.LoadScene(target);
        }
    }

    void StartFight()
    {
        started = true;
        LockBoss(false);
        // 13：开战后 Boss 始终能追到玩家（不再因为离屏/超警戒距离站桩被单向射击）
        if (boss != null) boss.detectRange = Mathf.Max(boss.detectRange, 60f);
        if (duelist != null) duelist.detectRange = Mathf.Max(duelist.detectRange, 60f);
        if (leftDoor != null) leftDoor.enabled = true;
        if (rightDoor != null) rightDoor.enabled = true;
        if (barGroup != null) barGroup.alpha = 1f;
        if (introDirector != null) introDirector.Play();     // Timeline：名卡
        if (introCam != null) { introCam.Priority = 20; StartCoroutine(IntroCamBack()); }   // 切 Boss 特写再切回
        Debug.Log($"[Boss] 战斗开始，boss={(boss != null ? "BossPaper" : (duelist != null ? "BossDuelist" : "null"))} hp={BossHp}");
    }

    System.Collections.IEnumerator IntroCamBack()
    {
        yield return new WaitForSecondsRealtime(3.0f);
        if (introCam != null) introCam.Priority = 0;
    }

    void HandleDefeated()
    {
        cleared = true;
        if (leftDoor != null) leftDoor.enabled = false;
        if (rightDoor != null) rightDoor.enabled = false;
        if (barGroup != null) StartCoroutine(FadeBarOut());
        // 最终 Boss：三选一 → 生成掉落（缺琴头的小提琴）→ 走到场地右端进入结局 A
        RewardUI.Show("残  响 · 选择一项", () =>
        {
            // 选完奖励才记为已通关：退出后继续不再重打 Boss、不再重发奖励
            PlayerPrefs.SetInt(BossClearedKey(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name), 1);
            PlayerPrefs.Save();
            StartCoroutine(AfterBossReward());
        });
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

    System.Collections.IEnumerator AfterBossReward()
    {
        yield return null;
        SpawnFinalDrop();
    }

    void SpawnFinalDrop()
    {
        if (dropSpawned) return;
        dropSpawned = true;

        float px = (arenaLeft + arenaRight) * 0.5f;
        var go = new GameObject("Item_ViolinBroken");
        go.transform.position = new Vector3(px, 2.7f + 1.1f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.6f, 2.4f);

        var vis = new GameObject("Visual");
        vis.transform.SetParent(go.transform, false);
        var sr = vis.AddComponent<SpriteRenderer>();
        sr.sprite = dropSprite;
        sr.sortingOrder = 8;
        vis.transform.localScale = Vector3.one * 0.82f;

        var ip = go.AddComponent<ItemPickup>();
        ip.itemId = dropItemId;
        ip.itemName = dropItemName;
        ip.visual = vis.transform;
        ip.requireItemId = requireItemId;
        ip.synthItemId = synthItemId;
        ip.synthName = synthName;
        ip.lore = (dropLore != null && dropLore.Length > 0) ? dropLore : new[] {
            "一把上了些年头的小提琴，琴颈的上端已经折断，暗红色的漆面上留有几道细小的划痕。",
            "轻轻倾斜琴身，便能听见里面传来纸张摩擦的声音。",
            "透过音孔，可以看见一张折叠起来的歌剧票根，背面似乎还写着些什么。"
        };
        ip.synthLore = (synthLore != null && synthLore.Length > 0) ? synthLore : new[] {
            "把琴头接回去的时候，我终于想起自己为什么要把那张票根藏进琴里了。",
            "小时候，我常在开演前躲在侧幕旁练习，每当拉错一个音，就得从第一个小节重新开始。",
            "有一晚台下已经坐满了人，衣帽间那个穿红制服的小男孩，替坐在第一排的一位先生送来了这张票根。",
            "「亲爱的小提琴家，前半段我已经会哼了，今晚我有幸听到后半段吗？」"
        };
        Debug.Log("[Boss] 掉落：" + dropItemName);
    }

    void ApplyCameraBounds()
    {
        if (camFollow == null) return;
        camFollow.minX = arenaLeft + cameraHalfWidth;
        camFollow.maxX = arenaRight - cameraHalfWidth;
    }
}
