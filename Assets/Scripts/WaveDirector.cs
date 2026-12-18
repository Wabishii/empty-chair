using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class WaveGroup
{
    public GameObject[] enemies;
}

[Serializable]
public class RoomWave
{
    public float xMin, xMax;
    public WaveGroup[] waves;
}

/// <summary>
/// 小怪分波次：进房间出第一波，当前波清完后再出下一波。
/// 战斗中锁住当前房间两头的门；房间清完掉一个回血道具；
/// 进入房间时保存进度（继续演出用）。
/// </summary>
public class WaveDirector : MonoBehaviour
{
    public Transform player;
    public RoomWave[] rooms;
    public float waveDelay = 0.7f;
    public float popInTime = 0.25f;
    public bool rewardOnNextRoom = true;   // 房间清完 → 进下一个房间时弹三选一
    public int rewardEveryRooms = 1;       // 每清完几间房给一次三选一（1 = 每间房都给）
    public float groundY = 2.70f;
    public Sprite healSprite;
    public bool lockDoors = true;
    public Collider2D[] pitBlockers;      // 按房间索引：该房间没清完时堵住坑口（清完放行）

    bool[] started;
    int[] waveIdx;
    bool[] done;
    float[] timer;
    bool[] rewarded;
    int lastRoom = -1;

    Collider2D[] doorL, doorR;
    bool pendingOffered;

    void Start()
    {
        int n = rooms != null ? rooms.Length : 0;
        started = new bool[n];
        waveIdx = new int[n];
        done = new bool[n];
        timer = new float[n];
        rewarded = new bool[n];

        for (int i = 0; i < n; i++)
        {
            var r = rooms[i];
            if (r == null || r.waves == null) continue;

            // 候选怪池：把这个房间的所有候选都收起来（builder 每间房放了 6 只候选）
            var pool = new List<GameObject>();
            foreach (var w in r.waves)
            {
                if (w == null || w.enemies == null) continue;
                foreach (var e in w.enemies) if (e != null) pool.Add(e);
            }
            foreach (var e in pool) e.SetActive(false);       // 全部先藏起来

            // 随机分波：每间房 1~2 波，每波 2~3 只（第一间房没有候选怪，自动跳过）
            if (pool.Count >= 2)
            {
                for (int k = pool.Count - 1; k > 0; k--)
                {
                    int j = UnityEngine.Random.Range(0, k + 1);
                    var tmp = pool[k]; pool[k] = pool[j]; pool[j] = tmp;
                }

                int waveCount = pool.Count >= 4 ? UnityEngine.Random.Range(1, 3) : 1;    // 1 或 2 波
                var newWaves = new List<WaveGroup>();
                int idx = 0;
                for (int wi = 0; wi < waveCount; wi++)
                {
                    int wavesLeft = waveCount - wi - 1;
                    int maxTake = Mathf.Min(3, pool.Count - idx - wavesLeft * 2);
                    if (maxTake < 2) break;
                    int take = UnityEngine.Random.Range(2, maxTake + 1);            // 2~3 只
                    newWaves.Add(new WaveGroup { enemies = pool.GetRange(idx, take).ToArray() });
                    idx += take;
                }
                r.waves = newWaves.ToArray();     // 没被选中的候选怪保持隐藏
            }
        }

        BuildDoors();

        // 继续演出：恢复已清房间的完成状态（之前打完并选完奖励退出，再进仍是该状态；没打完的重打）
        {
            string scene0 = SceneKey();
            for (int i = 0; i < n; i++)
                if (IsRoomCleared(scene0, i)) done[i] = true;
        }
    }

    void BuildDoors()
    {
        int n = rooms != null ? rooms.Length : 0;
        doorL = new Collider2D[n];
        doorR = new Collider2D[n];
        var root = new GameObject("RoomDoors").transform;
        root.SetParent(transform, false);
        for (int i = 0; i < n; i++)
        {
            if (rooms[i] == null) continue;
            doorL[i] = MakeDoor(root, "DoorL_" + i, rooms[i].xMin + 0.6f);
            doorR[i] = MakeDoor(root, "DoorR_" + i, rooms[i].xMax - 0.6f);
        }
    }

    Collider2D MakeDoor(Transform root, string nm, float x)
    {
        var go = new GameObject(nm);
        go.transform.SetParent(root, false);
        go.transform.position = new Vector3(x, groundY + 4.5f, 0f);
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(0.3f, 9f);
        bc.enabled = false;
        return bc;
    }

    void UpdateDoors(int curRoom)
    {
        if (doorL == null) return;
        for (int i = 0; i < doorL.Length; i++)
        {
            bool on = lockDoors && curRoom == i && started[i] && !done[i];
            if (doorL[i] != null) doorL[i].enabled = on;
            if (doorR[i] != null) doorR[i].enabled = on;
        }

        // 坑口：这个房间没打完怪之前堵住，清完才放行
        if (pitBlockers != null)
        {
            for (int i = 0; i < pitBlockers.Length; i++)
            {
                if (pitBlockers[i] == null) continue;
                bool cleared = i < done.Length && done[i];
                pitBlockers[i].enabled = !cleared;
            }
        }
    }

    void Update()
    {
        if (player == null || rooms == null) return;
        float px = player.position.x;

        // 当前所在房间
        int curRoom = -1;
        for (int i = 0; i < rooms.Length; i++)
        {
            if (rooms[i] != null && px >= rooms[i].xMin && px < rooms[i].xMax) { curRoom = i; break; }
        }

        // 进入新房间 → 存进度（继续演出用）
        if (curRoom >= 0 && curRoom != lastRoom)
            GameState.SaveProgress(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, curRoom);

        // 离开的房间已清完 → 一旦进入任意有效房间（含隐藏区返回、跳关）就补发三选一；
        // curRoom == -1（隐藏区等区外）不覆盖 lastRoom，避免丢掉待领的奖励。
        if (rewardOnNextRoom && curRoom >= 0 && lastRoom >= 0 && curRoom != lastRoom
            && lastRoom < rewarded.Length && done[lastRoom] && !rewarded[lastRoom])
        {
            rewarded[lastRoom] = true;
            // 没有怪的开场房（第一幕/第二幕第 0 间）不算战斗房间，不给奖励
            bool hadWaves = rooms[lastRoom] != null && rooms[lastRoom].waves != null && rooms[lastRoom].waves.Length > 0;
            // 成长节奏：每 rewardEveryRooms 间房才给一次三选一（1 = 原来的每间房都给）
            if (hadWaves && (rewardEveryRooms <= 1 || (lastRoom + 1) % rewardEveryRooms == 0))
                OfferReward(lastRoom);
        }
        TryReofferPending();
        if (curRoom >= 0) lastRoom = curRoom;

        for (int i = 0; i < rooms.Length; i++)
        {
            var r = rooms[i];
            if (r == null || done[i]) continue;

            if (!started[i])
            {
                if (px >= r.xMin && px < r.xMax)
                {
                    started[i] = true;
                    waveIdx[i] = 0;
                    if (r.waves != null && r.waves.Length > 0) Activate(i, 0);
                    else { done[i] = true; MarkRoomCleared(SceneKey(), i); }     // 没有怪的房间（开场第一间）直接算清完
                }
                continue;
            }

            var cur = r.waves[waveIdx[i]];
            bool alive = false;
            if (cur != null && cur.enemies != null)
            {
                foreach (var e in cur.enemies)
                {
                    if (e != null && e.activeInHierarchy) { alive = true; break; }
                }
            }

            if (alive) { timer[i] = waveDelay; continue; }

            timer[i] -= Time.deltaTime;
            if (timer[i] > 0f) continue;

            waveIdx[i]++;
            if (waveIdx[i] < r.waves.Length) Activate(i, waveIdx[i]);
            else
            {
                done[i] = true;
                MarkRoomCleared(SceneKey(), i);          // 清房状态存盘（退出继续后不重打这一间）
                GameState.SaveProgress(SceneKey(), i);
                SpawnHeal(i);
            }
        }

        UpdateDoors(curRoom);
    }

    // ---------------- 奖励领取状态（跨重载/继续持久化：同一房间只能领一次，14） ----------------
    const string PendingKey = "ec_rw_pending";
    static string SceneKey() { return UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; }
    static string ClaimKey(string scene, int room) { return "ec_rw_" + scene + "_" + room; }
    static string ClearKey(string scene, int room) { return "ec_clr_" + scene + "_" + room; }
    static bool IsRoomCleared(string scene, int room) { return PlayerPrefs.GetInt(ClearKey(scene, room), 0) == 1; }
    static void MarkRoomCleared(string scene, int room) { PlayerPrefs.SetInt(ClearKey(scene, room), 1); PlayerPrefs.Save(); }
    static bool IsRewardClaimed(string scene, int room) { return PlayerPrefs.GetInt(ClaimKey(scene, room), 0) == 1; }
    static void MarkRewardClaimed(string scene, int room) { PlayerPrefs.SetInt(ClaimKey(scene, room), 1); PlayerPrefs.Save(); }

    /// <summary>新游戏/清档时调用：清掉两幕所有房间的领奖记录与待领记录。</summary>
    public static void ClearRewardState()
    {
        string[] scenes = { "Act1_Level", "Act2_Level" };
        for (int s = 0; s < scenes.Length; s++)
        {
            for (int r = 0; r < 8; r++)
            {
                PlayerPrefs.DeleteKey(ClaimKey(scenes[s], r));
                PlayerPrefs.DeleteKey(ClearKey(scenes[s], r));
            }
            PlayerPrefs.DeleteKey("ec_bf_" + scenes[s] + "_cleared");
        }
        PlayerPrefs.DeleteKey("ec_bf_BossArena_cleared");
        PlayerPrefs.DeleteKey("ec_bf_BossArena_Final_cleared");
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
    }

    /// <summary>暂停菜单「重新开始本关」：清掉本场景的清房记录、领奖记录、待领记录与 Boss 通关记录。</summary>
    public static void ResetSceneProgress(string scene)
    {
        if (string.IsNullOrEmpty(scene)) return;
        for (int r = 0; r < 8; r++)
        {
            PlayerPrefs.DeleteKey(ClaimKey(scene, r));
            PlayerPrefs.DeleteKey(ClearKey(scene, r));
        }
        string pend = PlayerPrefs.GetString(PendingKey, "");
        if (pend.StartsWith(scene + "|")) PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.DeleteKey("ec_bf_" + scene + "_cleared");
        PlayerPrefs.Save();
    }

    void OfferReward(int room)
    {
        string scene = SceneKey();
        if (IsRewardClaimed(scene, room)) return;
        PlayerPrefs.SetString(PendingKey, scene + "|" + room);
        PlayerPrefs.Save();
        int r = room;
        RewardUI.Show("残  响 · 选择一项", () =>
        {
            MarkRewardClaimed(scene, r);
            if (PlayerPrefs.GetString(PendingKey, "") == scene + "|" + r) PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        });
    }

    /// <summary>上次弹了卡但没选就退出/重载 → 读档后重新弹出（选了才记已领）。</summary>
    void TryReofferPending()
    {
        if (pendingOffered) return;
        string pend = PlayerPrefs.GetString(PendingKey, "");
        if (string.IsNullOrEmpty(pend)) return;
        string[] parts = pend.Split('|');
        if (parts.Length != 2) { PlayerPrefs.DeleteKey(PendingKey); return; }
        if (parts[0] != SceneKey()) return;
        int room;
        if (!int.TryParse(parts[1], out room)) { PlayerPrefs.DeleteKey(PendingKey); return; }
        if (IsRewardClaimed(parts[0], room)) { PlayerPrefs.DeleteKey(PendingKey); PlayerPrefs.Save(); return; }
        if (TimeScaleHub.IsModal || RewardUI.IsOpen || ChoiceListOpen()) return;   // 等其他模态/选择界面
        pendingOffered = true;
        string scene = parts[0];
        RewardUI.Show("残  响 · 选择一项", () =>
        {
            MarkRewardClaimed(scene, room);
            if (PlayerPrefs.GetString(PendingKey, "") == scene + "|" + room) PlayerPrefs.DeleteKey(PendingKey);
            PlayerPrefs.Save();
        });
    }

    static bool ChoiceListOpen() { return ChoiceUI.IsOpen; }

    void SpawnHeal(int room)
    {
        var r = rooms[room];
        if (r == null) return;
        var go = new GameObject("HealPickup");
        go.transform.position = new Vector3((r.xMin + r.xMax) * 0.5f, groundY + 1.1f, 0f);
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.2f, 1.6f);
        var hp = go.AddComponent<HealPickup>();
        hp.sprite = healSprite;
    }

    void Activate(int room, int w)
    {
        var g = rooms[room].waves[w];
        if (g == null || g.enemies == null) { timer[room] = waveDelay; return; }

        foreach (var e in g.enemies)
        {
            if (e == null) continue;
            e.SetActive(true);
            SpawnFx.Burst(e.transform.position + Vector3.up * 1.2f, 8);
            if (popInTime > 0f) StartCoroutine(PopIn(e.transform));
        }
        timer[room] = waveDelay;
        Debug.Log($"[Wave] 房间{room} 第{w + 1}波 出现（{g.enemies.Length} 只）");
    }

    IEnumerator PopIn(Transform t)
    {
        Vector3 baseScale = t.localScale;
        float k = 0f;
        while (k < popInTime && t != null)
        {
            k += Time.deltaTime;
            float s = Mathf.Lerp(0.25f, 1f, k / popInTime);
            // x 用当前值：木偶转向会把 localScale.x 取负，不能在这里被 baseScale 覆盖回去
            t.localScale = new Vector3(t.localScale.x, baseScale.y * s, baseScale.z);
            yield return null;
        }
        if (t != null) t.localScale = new Vector3(t.localScale.x, baseScale.y, baseScale.z);
    }
}
