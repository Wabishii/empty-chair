using System;
using System.Collections;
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
/// 由关卡构建器按房间把敌人分好组，运行时只负责激活/计数。
/// </summary>
public class WaveDirector : MonoBehaviour
{
    public Transform player;
    public RoomWave[] rooms;
    public float waveDelay = 0.7f;
    public float popInTime = 0.25f;
    public bool rewardOnNextRoom = true;   // 房间清完 → 进下一个房间时弹三选一

    bool[] started;
    int[] waveIdx;
    bool[] done;
    float[] timer;
    bool[] rewarded;
    int lastRoom = -1;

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
            if (rooms[i] == null || rooms[i].waves == null) continue;
            foreach (var w in rooms[i].waves)
            {
                if (w == null || w.enemies == null) continue;
                foreach (var e in w.enemies)
                    if (e != null) e.SetActive(false);       // 全部先藏起来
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

        // 离开的房间已清完 → 一旦进入任意有效房间（含隐藏区返回、跳关）就补发三选一；
        // curRoom == -1（隐藏区等区外）不覆盖 lastRoom，避免丢掉待领的奖励。
        if (rewardOnNextRoom && curRoom >= 0 && lastRoom >= 0 && curRoom != lastRoom
            && lastRoom < rewarded.Length && done[lastRoom] && !rewarded[lastRoom])
        {
            rewarded[lastRoom] = true;
            RewardUI.Show("残  响 · 选择一项", null);
        }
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
                    Activate(i, 0);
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
            else done[i] = true;
        }
    }

    void Activate(int room, int w)
    {
        var g = rooms[room].waves[w];
        if (g == null || g.enemies == null) { timer[room] = waveDelay; return; }

        foreach (var e in g.enemies)
        {
            if (e == null) continue;
            e.SetActive(true);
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
            t.localScale = new Vector3(baseScale.x, baseScale.y * s, baseScale.z);
            yield return null;
        }
        if (t != null) t.localScale = baseScale;
    }
}
