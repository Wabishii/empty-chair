// ============================================================
//  PlaySmokeTest.cs —— 自动进 Play 跑几秒，抓运行时报错 + 角色位移
//  用法：Theater → 15. Play Smoke Test（或命令行 -executeMethod）
//  注意：不往场景里加对象（进 Play 会重载场景，加的对象会丢），
//        改用编辑器 update 轮询 + SessionState 跨域重载续跑。
// ============================================================
#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    [InitializeOnLoad]
    public static class PlaySmokeTest
    {
        const string PendingKey = "ec_smoke_pending";
        static double _t0;
        static int _errors;
        static readonly StringBuilder _errLog = new StringBuilder();
        static int _ticks;
        static Vector3 _firstPos;
        static bool _hooked;
        static int _contactHpBefore = -1;
        static MarionetteAI _maTest;
        static int _dashHpBefore = -1;
        static float _dashStartX;

        static PlaySmokeTest()
        {
            if (SessionState.GetBool(PendingKey, false)) Hook();
        }

        [MenuItem("Theater/15. Play Smoke Test", false, 15)]
        public static void Run()
        {
            RunScene("Assets/Scenes/Act1_EmptyChair.unity");
        }

        [MenuItem("Theater/16. Play Smoke Test (Act1_Level)", false, 16)]
        public static void RunLevel()
        {
            RunScene("Assets/Scenes/Act1_Level.unity");
        }

        public static void RunScene(string scenePath)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            SessionState.SetBool(PendingKey, true);
            _t0 = 0; _errors = 0; _ticks = 0; _hooked = false;
            _errLog.Clear();
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            Hook();
            EditorApplication.isPlaying = true;
        }

        static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errors++;
                if (_errLog.Length < 3000) _errLog.AppendLine($"[{type}] {msg}\n{stack}\n");
            }
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;

            if (_t0 == 0) { _t0 = EditorApplication.timeSinceStartup; return; }
            if (EditorApplication.timeSinceStartup - _t0 < _ticks * 0.5) return;

            _ticks++;
            var pc = Object.FindObjectOfType<PlayerController>();
            var foe = Object.FindObjectOfType<MarionetteAI>();
            var boss = Object.FindObjectOfType<BossPaper>();
            var duelist = Object.FindObjectOfType<BossDuelist>();
            var cam = Camera.main;
            string pos = pc != null ? pc.transform.position.ToString() : "无";
            if (_ticks == 1 && pc != null) _firstPos = pc.transform.position;
            if (_ticks == 1)
            {
                var wdv = Object.FindObjectOfType<WaveDirector>();
                if (wdv != null && wdv.rooms != null)
                {
                    var sb2 = new StringBuilder();
                    for (int ri = 0; ri < wdv.rooms.Length; ri++)
                    {
                        var rw = wdv.rooms[ri];
                        sb2.Append($"房间{ri}:");
                        if (rw != null && rw.waves != null)
                            foreach (var w in rw.waves)
                                sb2.Append((w.enemies != null ? w.enemies.Length : 0) + "只 ");
                        sb2.Append("| ");
                    }
                    Debug.Log("[Smoke] 随机波次: " + sb2);
                }
            }
            if (_ticks == 3 && boss != null) { boss.TakeDamage(70, boss.transform.position); Debug.Log("[Smoke] 强制把 Boss 打到二阶段"); }
            if (_ticks == 6 && boss != null) { var pp = boss.transform.position; boss.transform.position = new Vector3(pp.x - 8f, pp.y, 0f); Debug.Log("[Smoke] 把 Boss 挪近，逼它出招"); }
            if (_ticks == 4 && duelist != null && pc != null)
            {
                var hurt4 = pc.GetComponent<PlayerHurt>();
                _contactHpBefore = hurt4 != null ? hurt4.hp : -1;
                pc.transform.position = new Vector3(duelist.transform.position.x, duelist.transform.position.y + 0.9f, 0f);
                Debug.Log("[Smoke] 把玩家塞进刀剑 Boss 碰撞箱（验证接触伤害）hp=" + _contactHpBefore);
            }
            if (_ticks == 5 && pc != null)
            {
                var hurt5 = pc.GetComponent<PlayerHurt>();
                var rb5 = pc.GetComponent<Rigidbody2D>();
                Debug.Log($"[Smoke] 接触伤害：hp {_contactHpBefore} → {(hurt5 != null ? hurt5.hp : -1)}，velocity={(rb5 != null ? rb5.velocity.ToString() : "无")}");
                if (hurt5 != null)
                {
                    int hpNow = hurt5.hp;
                    hurt5.TakeDamage(1, hurt5.transform.position);   // 无敌帧内再打一下，应该不掉血
                    Debug.Log($"[Smoke] 无敌帧测试：hp {hpNow} → {hurt5.hp}（应不变）");
                }
            }
            if (_ticks == 6 && duelist != null && pc != null)
            {
                var at = Object.FindObjectOfType<AreaTransition>();
                if (at != null) at.enabled = false;      // 防止瞬移测试被区域切换打断
                duelist.enabled = false;                 // 只测冲刺穿身，先停掉 Boss 的招式判定
                var rb6 = pc.GetComponent<Rigidbody2D>();
                if (rb6 != null) rb6.velocity = Vector2.zero;
                pc.transform.position = new Vector3(duelist.transform.position.x - 1.6f, duelist.transform.position.y, 0f);
                pc.facing = 1;
                var hurt6 = pc.GetComponent<PlayerHurt>();
                _dashHpBefore = hurt6 != null ? hurt6.hp : -1;
                _dashStartX = pc.transform.position.x;
                bool dashing = pc.TryDash();
                Debug.Log($"[Smoke] 冲刺穿 Boss：起点 x={_dashStartX:F2} TryDash={dashing} hp={_dashHpBefore}");
            }
            if (_ticks == 7 && pc != null)
            {
                var hurt7 = pc.GetComponent<PlayerHurt>();
                float moved = pc.transform.position.x - _dashStartX;
                Debug.Log($"[Smoke] 冲刺穿 Boss 结果：x={pc.transform.position.x:F2}（+{moved:F2}）hp {_dashHpBefore} → {(hurt7 != null ? hurt7.hp : -1)}（应不变）");
                if (duelist != null) duelist.enabled = true;
            }
            if (_ticks == 8 && duelist != null) { duelist.TakeDamage(100, duelist.transform.position); Debug.Log("[Smoke] 击杀刀剑 Boss（验证死亡动画）"); }
            if (_ticks == 9)
            {
                SettingsPanel.Open();
                Debug.Log("[Smoke] 打开设置面板 IsOpen=" + SettingsPanel.IsOpen);
            }
            if (_ticks == 10)
            {
                KeyCode before = KeyBinds.GetByIndex(4);
                KeyBinds.SetByIndex(4, KeyCode.Q);
                bool changed = KeyBinds.GetByIndex(4) == KeyCode.Q;
                KeyBinds.ResetAll();
                bool restored = KeyBinds.GetByIndex(4) == before;
                Debug.Log($"[Smoke] 改键读写：{before} → Q = {changed}，恢复默认 = {restored}");
                SettingsPanel.Close();
                Debug.Log("[Smoke] 关闭设置面板 IsOpen=" + SettingsPanel.IsOpen);
            }
            if (_ticks == 11) Debug.Log("[Smoke] 设置面板关闭后 IsOpen=" + SettingsPanel.IsOpen);
            if (_ticks == 13 && pc != null)
            {
                var mas = Object.FindObjectsOfType<MarionetteAI>(true);
                if (mas.Length > 0)
                {
                    _maTest = mas[0];
                    _maTest.gameObject.SetActive(true);
                    var mp = _maTest.transform.position;
                    pc.transform.position = new Vector3(mp.x - 3f, 2.7f, 0f);
                    Debug.Log($"[Smoke] 木偶朝向测试 放置 {_maTest.name} x={mp.x:F1} scale={_maTest.transform.localScale}");
                }
            }
            if (_ticks == 16 && _maTest != null)
            {
                Debug.Log($"[Smoke] 木偶朝向测试 结果 scale={_maTest.transform.localScale} pos={_maTest.transform.position.x:F1} playerX={(pc != null ? pc.transform.position.x.ToString("F1") : "无")}");
                _maTest.TakeDamage(999, _maTest.transform.position);
                var man = _maTest.GetComponent<MarionetteAnimator>();
                Debug.Log("[Smoke] 木偶死亡测试 state=" + (man != null ? man.state.ToString() : "无anim"));
            }
            if (_ticks == 12 && pc != null)
            {
                var pu = pc.GetComponent<PlayerUpgrades>();
                var pa = pc.GetComponent<PlayerAttack>();
                var ph = pc.GetComponent<PlayerHurt>();
                if (pu != null && pa != null && ph != null)
                {
                    int blade0 = Upgrades.Count("blade");
                    int d0 = pa.meleeDamage;
                    Upgrades.Apply("blade"); pu.ApplyAll(); int d1 = pa.meleeDamage;
                    Upgrades.Apply("blade"); pu.ApplyAll(); int d2 = pa.meleeDamage;
                    int lamp0 = Upgrades.Count("lamp");
                    int h0 = ph.maxHp;
                    Upgrades.Apply("lamp"); pu.ApplyAll(); int h1 = ph.maxHp;
                    Upgrades.Apply("lamp"); pu.ApplyAll(); int h2 = ph.maxHp;
                    Debug.Log($"[Smoke] 奖励生效：blade {blade0}→{blade0 + 2}，melee {d0}→{d1}→{d2}；lamp {lamp0}→{lamp0 + 2}，maxHp {h0}→{h1}→{h2}");
                    PlayerPrefs.SetInt("ec_upg_blade", blade0);
                    PlayerPrefs.SetInt("ec_upg_lamp", lamp0);
                    PlayerPrefs.Save();
                    pu.ApplyAll();
                }
            }
            if (_ticks == 2 && duelist != null && pc != null)
            {
                pc.transform.position = new Vector3(duelist.transform.position.x - 4f, pc.transform.position.y, 0f);
                Debug.Log("[Smoke] 把玩家挪到刀剑 Boss 附近");
                duelist.TakeDamage(55, duelist.transform.position);
                Debug.Log("[Smoke] 把刀剑 Boss 打到二阶段");
            }
            Debug.Log($"[Smoke] {_ticks * 0.5f:F1}s Duelist={(duelist != null ? duelist.transform.position.ToString() : "无")} pos={pos} 木偶={(foe != null ? foe.transform.position.ToString() : "无")} Boss={(boss != null ? boss.transform.position.x.ToString("F1") : "无")} cam={(cam != null ? cam.transform.position.ToString() : "无")} 报错={_errors}");

            if (_ticks < 17) return;

            var sb = new StringBuilder();
            sb.AppendLine("=== 运行时体检 ===");
            sb.AppendLine($"跑 {_ticks * 0.5f:F1}s，报错 {_errors} 条");
            sb.AppendLine(pc != null ? $"玩家起点 {_firstPos} → 终点 {pc.transform.position}" : "! 玩家控制器找不到");
            sb.AppendLine(cam != null ? $"主相机 {cam.transform.position} orthoSize={cam.orthographicSize}" : "! 没有 MainCamera");
            if (_errors > 0) sb.AppendLine(_errLog.ToString());
            Debug.Log(sb.ToString());

            SessionState.SetBool(PendingKey, false);
            EditorApplication.update -= Tick;
            Application.logMessageReceived -= OnLog;
            EditorApplication.Exit(0);
        }
    }
}
#endif
