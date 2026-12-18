// ============================================================
//  Act1LevelBuilder.cs —— 数据驱动：读 act1_layout.json 生成整关
//  放置：Assets/Editor/Act1LevelBuilder.cs
//  用法：Theater → 13. Build Act1 Level
//
//  坐标约定：布局文件用像素，y=0 在底部；场景用世界单位，1 单位 = 100px
//            地面顶面 = 270px = 2.7 单位
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Cinemachine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EmptyChair.EditorTools
{
    public static class Act1LevelBuilder
    {
        const string LayoutPath = "Assets/Design/act1_layout.json";
        const string ScenePath  = "Assets/Scenes/Act1_Level.unity";
        const string CratePath  = "Assets/Art/Props/prop_crate.png";
        const string BeamPath   = "Assets/Art/Props/prop_beam.png";
        const string CablePath  = "Assets/Art/Props/wire_cable.png";
        const string RopePath   = "Assets/Art/Props/wire_rope.png";
        const string Bg1        = "Assets/Art/Act1/Backdrop/bg_act1_backstage.png";
        const string Bg2        = "Assets/Art/Act1/Backdrop/bg_act1_curtain.png";
        const string Bg3        = "Assets/Art/Act1/Backdrop/bg_act1_corridor.png";
        const string Bg4        = "Assets/Art/Act1/Backdrop/bg_act1_collapse.png";
        const string Bg5        = "Assets/Art/Act1/Backdrop/bg_act1_rigging.png";
        const string Bg6        = "Assets/Art/Act1/Backdrop/bg_act1_proproom.png";

        // 一个「房间」= 一张 21:9 背景 = 25.2 单位宽（相机 19.2，可在房间内平移 6 单位）
        public const float RoomW = 25.2f;
        // 木偶脚底微调：正值抬高，负值下沉。实测自动对齐后是 0，留作手动微调
        public const float MarionetteFootLift = 0f;
        static readonly string[] RoomBackdrops = {
            "Assets/Art/Act1/Backdrop/room1_corridor.png",
            "Assets/Art/Act1/Backdrop/room2_curtain.png",
            "Assets/Art/Act1/Backdrop/room3_stage.png",
            "Assets/Art/Act1/Backdrop/room4_collapse.png",
            "Assets/Art/Act1/Backdrop/room5_rigging.png",
            "Assets/Art/Act1/Backdrop/room6_proproom.png",
        };
        // 每张图的地面交界距底比例（画参考线实测）
        static readonly float[] RoomFloorFrac = { 0.145f, 0.148f, 0.150f, 0.200f, 0.160f, 0.150f };

        // 两张背幕各自的光斑距底比例（实测）
        const float Bg1FloorFrac = 0.1906f;
        const float Bg2FloorFrac = 0.2078f;

        const float PPU = 100f;
        const float GROUND_Y = 2.70f;      // 地面顶面（270px）

        [Serializable] public class Zone  { public string id, label; public int x1, x2; }
        [Serializable] public class Plat  { public int x, y, w, h; public string type; }
        [Serializable] public class Layout{ public string name; public int levelWidth, levelHeight, groundY;
                                            public Zone[] zones; public Plat[] platforms;
                                            public Enemy[] enemies; }
        [Serializable] public class Enemy { public int x, y; public string type; }

        [MenuItem("Theater/13. Build Act1 Level", false, 13)]
        public static void BuildAndSave()
        {
            _crate = AssetDatabase.LoadAssetAtPath<Sprite>(CratePath);
            _beam  = AssetDatabase.LoadAssetAtPath<Sprite>(BeamPath);
            _cable = AssetDatabase.LoadAssetAtPath<Sprite>(CablePath);
            _rope  = AssetDatabase.LoadAssetAtPath<Sprite>(RopePath);
            if (_crate == null) { Debug.LogError("[Level] 缺少木箱素材"); return; }
            if (_beam == null) Debug.LogWarning("[Level] 缺少横梁素材，长条平台将用木箱顶替");

            var data = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
            float levelW = data.levelWidth / PPU;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- 背幕：一个房间一张 21:9 ----------
            var roots = new GameObject("Backdrops").transform;
            float bgCenterY = 2.7f + 5.4f;
            int roomCount = Mathf.CeilToInt(levelW / RoomW);
            for (int i = 0; i < roomCount; i++)
            {
                int bi = i % RoomBackdrops.Length;
                float cx = i * RoomW + RoomW * 0.5f;
                bgCenterY = BuildBackdrop(roots, cx, RoomBackdrops[bi], RoomFloorFrac[bi],
                                          System.IO.Path.GetFileNameWithoutExtension(RoomBackdrops[bi]), RoomW);
                if (i == 0) AddCurtainForeground(roots, cx, bgCenterY);   // 第 0 间右侧的红幕布：前景层
            }
            Debug.Log($"[Level] 房间 {roomCount} 个（每个 {RoomW} 单位宽）");

            // ---------- 地面：分段，在第 5 屏塌陷区留缺口 ----------
            // 第 5 屏 = x 76.8~96.0；画里左边 ~45% 是完整地板，右边是塌陷
            const float PitStart = 91.0f;
            const float PitEnd   = 97.5f;

            var groundRoot = new GameObject("Ground").transform;
            MakeGround(groundRoot, 0f, PitStart);
            MakeGround(groundRoot, PitEnd, levelW);
            Debug.Log($"[Level] 地面缺口 x {PitStart}~{PitEnd}（宽 {PitEnd - PitStart}）");

            // 坑口封条：房间没打完怪之前先把缺口堵上（WaveDirector 每帧按 done[房间] 开关）
            var pitBlockGo = new GameObject("PitBlocker");
            pitBlockGo.transform.SetParent(groundRoot, false);
            pitBlockGo.transform.position = new Vector3((PitStart + PitEnd) * 0.5f, GROUND_Y - 0.5f, 0f);
            var pitBlockCol = pitBlockGo.AddComponent<BoxCollider2D>();
            pitBlockCol.size = new Vector2(PitEnd - PitStart, 1f);

            // ---------- 钢丝平台（按手绘标注的位置，世界坐标）----------
            var proots = new GameObject("Platforms").transform;
            int n = 0;
            var wires = new (float x1, float x2, float y)[]
            {
                // 房间0
                (2.53f, 7.86f, 5.17f), (10.52f, 17.59f, 7.61f),
                // 房间1
                (28.94f, 34.35f, 5.65f), (36.98f, 43.05f, 8.12f),
                // 房间2
                (55.22f, 59.44f, 5.15f), (62.32f, 68.17f, 7.08f), (66.56f, 70.73f, 5.29f),
                // 房间3
                (79.34f, 83.91f, 5.15f), (86.94f, 92.92f, 6.55f), (93.37f, 99.80f, 7.59f),
                // 房间6
                (155.20f, 159.36f, 5.26f), (161.42f, 164.21f, 7.35f), (166.96f, 169.05f, 5.98f),
                // 房间7
                (184.55f, 186.55f, 5.69f), (190.64f, 192.90f, 7.25f), (194.77f, 197.21f, 6.52f),
            };
            foreach (var w in wires)
            {
                var wp = new Plat
                {
                    x = Mathf.RoundToInt(w.x1 * PPU),
                    y = Mathf.RoundToInt(w.y * PPU),
                    w = Mathf.RoundToInt((w.x2 - w.x1) * PPU),
                    h = 24,
                    type = "wire"
                };
                BuildPlatform(proots, wp);
                n++;
            }
            Debug.Log($"[Level] 钢丝平台 {n} 条");

            // ---------- 玩家 ----------
            var player = BuildPlayer(new Vector3(9.6f, GROUND_Y, 0f));

            // ---------- 相机 ----------
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.4f;
            cam.transform.position = new Vector3(9.6f, bgCenterY, -10f);
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f);

            // CameraRig：原来的跟随/抖动逻辑挂在 rig 上；实际相机位姿由 Cinemachine 驱动
            var rigGo = new GameObject("CameraRig");
            rigGo.transform.position = new Vector3(9.6f, bgCenterY, 0f);
            rigGo.AddComponent<CameraShake>();
            var follow = rigGo.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.offset = new Vector2(0f, bgCenterY - GROUND_Y);
            follow.minX = RoomW * 0.5f - 3f;        // 房间内可平移 ±3
            follow.maxX = RoomW * 0.5f + 3f;
            follow.minY = bgCenterY; follow.maxY = bgCenterY;   // 垂直锁定
            SetupCinemachine(cam, rigGo.transform);

            // ---------- 光照与后处理 ----------
            var lightGo = new GameObject("Global Light 2D");
            var l2d = lightGo.AddComponent<Light2D>();
            l2d.lightType = Light2D.LightType.Global;
            l2d.intensity = 0.9f;
            l2d.color = new Color(1f, 0.97f, 0.92f);

            // ---------- 黑幕（场景切换用） ----------
            var canvasGo = new GameObject("FadeCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            var imgGo = new GameObject("FadeCover");
            imgGo.transform.SetParent(canvasGo.transform, false);
            var img = imgGo.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var fader = canvasGo.AddComponent<ScreenFader>();
            fader.cover = img;

            // ---------- 区域转场 ----------
            int areaCount = Mathf.CeilToInt(levelW / RoomW);
            var atGo = new GameObject("AreaTransition");
            var at = atGo.AddComponent<AreaTransition>();
            at.player = player.transform;
            at.camFollow = follow;
            at.pc = player.GetComponent<PlayerController>();
            at.areaWidth = RoomW;
            at.areaCount = areaCount;
            at.groundY = GROUND_Y;
            at.mainCamY = bgCenterY;
            at.hiddenCamY = GROUND_Y + 5.4f - 10.8f * 0.201f;   // 和隐藏区背景的 floorFrac 对齐

            // ---------- 敌人：按布局放置（只放有素材的纸人观众） ----------
            var enemyRoot = new GameObject("Enemies").transform;
            int enemyCount = 0;
            if (data.enemies != null)
            {
                foreach (var e in data.enemies)
                {
                    float ex = e.x / PPU;
                    if (ex < RoomW) continue;     // 第一间房（开场房）不放怪
                    // 平台已删除：地面怪一律贴地（布局里的高位是当年站在平台上的）
                    float ey = GROUND_Y;

                    if (e.type == "marionette")
                        BuildMarionette(enemyRoot, ex, ey);
                    else if (e.type == "paper_audience")
                        BuildEnemy(enemyRoot, ex, ey, -1);
                    else if (e.type == "duelist")
                        BuildDuelist(enemyRoot, ex, ey);
                    else continue;
                    enemyCount++;
                }
            }
            Debug.Log($"[Level] 敌人 {enemyCount} 个（布局里共 {(data.enemies == null ? 0 : data.enemies.Length)}）");

            // ---------- 额外敌人：保证每个房间至少 2 波 ----------
            var extraEnemies = new (string type, float x)[]
            {
                ("paper_audience", 17f),
                ("paper_audience", 38f),
                ("paper_audience", 44f),
                ("paper_audience", 68f),
                ("paper_audience", 148f),
                // 新旧房间里的纸蛾（飞行弹幕）
                ("flyer", 95f),
                ("flyer", 112f),
                // 新房间 6 / 7
                ("paper_audience", 156f),
                ("flyer", 163f),
                ("paper_audience", 172f),
                ("flyer", 188f),
                ("paper_audience", 196f),
            };
            foreach (var xe in extraEnemies)
            {
                if (xe.x < RoomW) continue;   // 第一间房不放怪
                if (xe.type == "paper_audience") BuildEnemy(enemyRoot, xe.x, GROUND_Y, -1);
                else if (xe.type == "flyer") BuildFlyer(enemyRoot, xe.x, GROUND_Y + 2.8f);
                enemyCount++;
            }
            // ---------- 补齐候选怪池：除第一间房外，每间房补到 6 只候选（运行时随机 1~2 波 × 2~3 只） ----------
            int roomTotalPad = Mathf.CeilToInt(levelW / RoomW);
            for (int r = 1; r < roomTotalPad; r++)
            {
                float rx0 = r * RoomW;
                var have = new List<GameObject>();
                for (int k = 0; k < enemyRoot.childCount; k++)
                {
                    var ch = enemyRoot.GetChild(k).gameObject;
                    if (ch.GetComponent<BossDuelist>() != null) continue;   // Boss 不参与小怪波次
                    float cx = ch.transform.position.x;
                    if (cx >= rx0 && cx < rx0 + RoomW) have.Add(ch);
                }
                int need = 6 - have.Count;
                for (int add = 0; add < need; add++)
                {
                    float gx = rx0 + 2.5f + UnityEngine.Random.value * (RoomW - 5f);
                    for (int tries = 0; tries < 12; tries++)
                    {
                        bool clash = false;
                        for (int k = 0; k < enemyRoot.childCount; k++)
                        {
                            var ch = enemyRoot.GetChild(k);
                            if (Mathf.Abs(ch.position.x - gx) < 1.5f) { clash = true; break; }
                        }
                        if (!clash) break;
                        gx = rx0 + 2.5f + UnityEngine.Random.value * (RoomW - 5f);
                    }
                    int kind = (have.Count + add) % 3;
                    if (kind == 0) BuildEnemy(enemyRoot, gx, GROUND_Y, -1);
                    else if (kind == 1) BuildMarionette(enemyRoot, gx, GROUND_Y);
                    else BuildFlyer(enemyRoot, gx, GROUND_Y + 2.8f);
                    enemyCount++;
                }
            }
            Debug.Log($"[Level] 敌人共 {enemyCount} 个（含额外补充）");

            // ---------- 波次：每个房间至少 2 波 ----------
            var wdGo = new GameObject("WaveDirector");
            var wd = wdGo.AddComponent<WaveDirector>();
            wd.player = player.transform;
            wd.groundY = GROUND_Y;
            wd.healSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/hp_full.png");
            var roomList = new List<RoomWave>();
            int roomWaveCount = 0;

            int roomTotal = Mathf.CeilToInt(levelW / RoomW);
            for (int r = 0; r < roomTotal; r++)
            {
                var bucket = new List<GameObject>();
                float rx0 = r * RoomW, rx1 = rx0 + RoomW;
                for (int k = 0; k < enemyRoot.childCount; k++)
                {
                    var ch = enemyRoot.GetChild(k).gameObject;
                    if (ch.GetComponent<BossDuelist>() != null) continue;   // 刀剑 Boss 不参与小怪波次，常驻
                    float ex = ch.transform.position.x;
                    if (ex >= rx0 && ex < rx1) bucket.Add(ch);
                }
                bucket.Sort((a, bb) => a.transform.position.x.CompareTo(bb.transform.position.x));

                var rw = new RoomWave { xMin = rx0, xMax = rx1 };
                if (bucket.Count == 1)
                {
                    rw.waves = new[] { new WaveGroup { enemies = new[] { bucket[0] } } };
                }
                else if (bucket.Count >= 2)
                {
                    int cut = Mathf.Clamp(bucket.Count / 2, 1, bucket.Count - 1);
                    rw.waves = new[] {
                        new WaveGroup { enemies = bucket.GetRange(0, cut).ToArray() },
                        new WaveGroup { enemies = bucket.GetRange(cut, bucket.Count - cut).ToArray() },
                    };
                }
                else rw.waves = new WaveGroup[0];

                roomList.Add(rw);
                roomWaveCount += rw.waves.Length;
                Debug.Log($"[Level] 房间{r} 敌人 {bucket.Count} → {rw.waves.Length} 波");
            }
            wd.rooms = roomList.ToArray();
            wd.pitBlockers = new Collider2D[roomTotal];
            wd.pitBlockers[3] = pitBlockCol;      // 房间3（x 75.6~100.8）的塌陷口：清完这间才放行
            Debug.Log($"[Level] 波次：{roomTotal} 个房间共 {roomWaveCount} 波");

            // ---------- 操作说明牌（开场房） ----------
            var signGo = new GameObject("Sign_Controls");
            signGo.transform.position = new Vector3(14.2f, GROUND_Y, 0f);
            signGo.AddComponent<SignPrompt>();
            Debug.Log("[Level] 操作说明牌已放置 x=14.2");

            // ---------- 剧情 NPC：剧场看守 ----------
            var npcSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/NPC/npc_keeper.png");
            if (npcSprite != null)
            {
                var npcGo = new GameObject("NPC_Keeper");
                npcGo.transform.position = new Vector3(30.5f, GROUND_Y + 1.0f, 0f);
                var nsr = npcGo.AddComponent<SpriteRenderer>();
                nsr.sprite = npcSprite;
                nsr.sortingOrder = 6;
                float nh = npcSprite.bounds.size.y;
                float nk = 2.0f / Mathf.Max(0.01f, nh);
                npcGo.transform.localScale = new Vector3(nk, nk, 1f);
                var ncol = npcGo.AddComponent<BoxCollider2D>();
                ncol.isTrigger = true;
                ncol.size = new Vector2(1.2f, 2.0f);
                ncol.offset = new Vector2(0f, 1.0f);
                var nd = npcGo.AddComponent<NpcDialogue>();
                nd.title = "剧场看守";
                nd.pages = new[] {
                    "我敢说，全城最有趣的男声合唱团，曾经就藏在我们剧院的衣帽间里。",
                    "每逢《弄臣》散场，先生们挤在柜台前等着取大衣，人人都哼着公爵的咏叹调，却很难找出两个唱在同一个调上的。",
                    "我还记得空袭那晚，第二幕刚刚结束，乐师们甚至还没来得及离开乐池。",
                    "等到了平常散场的钟点，整个前厅里，只听得见那座落地钟的滴答声。",
                    "刚才似乎有个孩子在向我问路，可光凭声音，我实在想不起她是谁了。",
                    "我从前总告诉那些初来排练的孩子，沿着长廊一直往前走，听见双簧管在定音，就快到舞台了。"
                };
                nd.pagesAfter = new[] {
                    "刚才我还有些拿不准，不过听听她回来的脚步，到了门口，果然又少了一拍。",
                    "市政厅把那份名单送来的时候，我也曾在那一页上停留了很久。",
                    "我带着一支铅笔，走遍了城里的每一家医院，盼着能从那份名单上划掉哪怕一个名字。",
                    "后面那架老摄影机倒是给过我一些希望，只要按下开关，整个夜晚就能重新开始。",
                    "可是每一次翻到第七页，她的名字都还在倒数第二行。"
                };
                nd.afterRequiresItem = "roster";    // 没有名册就只显示普通对白

                Debug.Log("[Level] 剧情 NPC 已放置 x=30.5");
            }
            else Debug.Log("[Level] NPC 贴图缺失，跳过：Assets/Art/Characters/NPC/npc_keeper.png");

            // ---------- 隐藏区域：舞台下方（独立一屏，x=260） ----------
            const float HiddenX = 260f;
            var hiddenRoot = new GameObject("HiddenArea").transform;
            MakeGround(hiddenRoot, HiddenX, HiddenX + 19.2f);
            BuildBackdrop(hiddenRoot, HiddenX + 9.6f,
                          "Assets/Art/Act1/Backdrop/bg_act1_understage.png", 0.201f, "BG_Hidden", 19.2f);

            // 隐藏区出口：走到尽头触发
            var exitGo = new GameObject("HiddenExit");
            exitGo.transform.SetParent(hiddenRoot, false);
            exitGo.transform.position = new Vector3(HiddenX + 18.4f, GROUND_Y + 1.5f, 0f);
            var exitCol = exitGo.AddComponent<BoxCollider2D>();
            exitCol.isTrigger = true;
            exitCol.size = new Vector2(1.2f, 3f);
            // 出口视觉标记（灰色条太丑，改成一根细竖线，不强眼）
            var exitVis = new GameObject("ExitGlow");
            exitVis.transform.SetParent(exitGo.transform, false);
            var exitSr = exitVis.AddComponent<SpriteRenderer>();
            var sq = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Platforms/Placeholder/plat_beam_mid.png");
            if (sq != null) { exitSr.sprite = sq; exitSr.drawMode = SpriteDrawMode.Sliced; exitSr.size = new Vector2(0.12f, 2.4f); }
            exitSr.sortingOrder = 5;
            exitSr.color = new Color(0.85f, 0.78f, 0.6f, 0.5f);
            Debug.Log($"[Level] 隐藏区域 x {HiddenX}~{HiddenX + 19.2f}，出口在 x={HiddenX + 18.4f}");

            // ---------- 第一幕终点 ----------
            var endCanvasGo = new GameObject("EndCanvas");
            var endCanvas = endCanvasGo.AddComponent<Canvas>();
            endCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            endCanvas.sortingOrder = 1001;
            var endScaler = endCanvasGo.AddComponent<CanvasScaler>();
            endScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            endScaler.referenceResolution = new Vector2(1920f, 1080f);

            var endBgGo = new GameObject("EndBG");
            endBgGo.transform.SetParent(endCanvasGo.transform, false);
            var endBgRt = endBgGo.AddComponent<RectTransform>();
            endBgRt.anchorMin = Vector2.zero; endBgRt.anchorMax = Vector2.one;
            endBgRt.offsetMin = Vector2.zero; endBgRt.offsetMax = Vector2.zero;
            var endBgImg = endBgGo.AddComponent<Image>();
            endBgImg.color = new Color(0.02f, 0.015f, 0.02f, 1f);
            endBgImg.raycastTarget = false;
            var endCg = endBgGo.AddComponent<CanvasGroup>();

            var endFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Text MakeEndText(string nm, string txt, float y, int size, bool bold, Color col)
            {
                var g = new GameObject(nm);
                g.transform.SetParent(endBgGo.transform, false);
                var rt = g.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, y); rt.anchorMax = new Vector2(0.5f, y);
                rt.sizeDelta = new Vector2(1400f, 120f);
                var t2 = g.AddComponent<Text>();
                t2.font = endFont; t2.fontSize = size;
                t2.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                t2.alignment = TextAnchor.MiddleCenter;
                var c2 = col; c2.a = 0f; t2.color = c2;
                t2.text = txt; t2.raycastTarget = false;
                return t2;
            }

            var endAct  = MakeEndText("EndAct",  "第一幕　序曲", 0.60f, 40, false, new Color(0.86f,0.76f,0.60f));
            var endName = MakeEndText("EndName", "Overture", 0.48f, 68, true, new Color(0.97f,0.93f,0.85f));
            var endHint = MakeEndText("EndHint", "按任意键继续", 0.30f, 26, false, new Color(0.75f,0.72f,0.66f));

            // 触发器
            var endTrigGo = new GameObject("ActEndTrigger");
            endTrigGo.transform.position = new Vector3(levelW - 1.2f, GROUND_Y + 1.5f, 0f);
            var endCol = endTrigGo.AddComponent<BoxCollider2D>();
            endCol.isTrigger = true;
            endCol.size = new Vector2(1.6f, 3.0f);
            var actEnd = endTrigGo.AddComponent<ActEnd>();
            actEnd.group = endCg;
            actEnd.actText = endAct;
            actEnd.endText = endName;
            actEnd.hintText = endHint;
            Debug.Log($"[Level] 结束触发点 x={levelW - 1.2f:F1}");

            // ---------- EventSystem（暂停菜单按钮需要）----------
            if (UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var esGo = new GameObject("EventSystem");
                esGo.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esGo.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // ---------- 暂停菜单 ----------
            var pauseCanvasGo = new GameObject("PauseCanvas");
            var pauseCanvas = pauseCanvasGo.AddComponent<Canvas>();
            pauseCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pauseCanvas.sortingOrder = 1000;
            var pauseScaler = pauseCanvasGo.AddComponent<CanvasScaler>();
            pauseScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            pauseScaler.referenceResolution = new Vector2(1920f, 1080f);
            pauseCanvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var pausePanelGo = new GameObject("PausePanel");
            pausePanelGo.transform.SetParent(pauseCanvasGo.transform, false);
            var pauseRt = pausePanelGo.AddComponent<RectTransform>();
            pauseRt.anchorMin = Vector2.zero; pauseRt.anchorMax = Vector2.one;
            pauseRt.offsetMin = Vector2.zero; pauseRt.offsetMax = Vector2.zero;
            var pauseDim = pausePanelGo.AddComponent<Image>();
            pauseDim.color = new Color(0.02f, 0.02f, 0.03f, 0.78f);
            var pauseCg = pausePanelGo.AddComponent<CanvasGroup>();

            var pauseFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var pTitleGo = new GameObject("PauseTitle");
            pTitleGo.transform.SetParent(pausePanelGo.transform, false);
            var pTitleRt = pTitleGo.AddComponent<RectTransform>();
            pTitleRt.anchorMin = new Vector2(0.5f, 0.72f); pTitleRt.anchorMax = new Vector2(0.5f, 0.72f);
            pTitleRt.sizeDelta = new Vector2(800f, 120f);
            var pTitle = pTitleGo.AddComponent<Text>();
            pTitle.font = pauseFont; pTitle.fontSize = 76; pTitle.fontStyle = FontStyle.Bold;
            pTitle.alignment = TextAnchor.MiddleCenter;
            pTitle.color = new Color(0.96f, 0.92f, 0.84f, 1f);
            pTitle.text = "暂 停";
            pTitle.raycastTarget = false;

            Button MakePauseBtn(string nm, string label, float y)
            {
                var g = new GameObject(nm);
                g.transform.SetParent(pausePanelGo.transform, false);
                var rt = g.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, y); rt.anchorMax = new Vector2(0.5f, y);
                rt.sizeDelta = new Vector2(400f, 84f);
                var im = g.AddComponent<Image>();
                var wSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/panel_wood.png");
                if (wSp != null) { im.sprite = wSp; im.type = Image.Type.Sliced; im.color = new Color(0.42f,0.40f,0.38f,0.96f); }
                else im.color = new Color(0.12f,0.11f,0.12f,0.95f);
                var bt = g.AddComponent<Button>();
                var labGo = new GameObject("Label");
                labGo.transform.SetParent(g.transform, false);
                var lrt = labGo.AddComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero; lrt.offsetMax = Vector2.zero;
                var lt = labGo.AddComponent<Text>();
                lt.font = pauseFont; lt.fontSize = 38; lt.fontStyle = FontStyle.Bold;
                lt.alignment = TextAnchor.MiddleCenter;
                lt.color = new Color(0.99f, 0.95f, 0.86f, 1f);
                lt.text = label; lt.raycastTarget = false;
                var shd = labGo.AddComponent<Shadow>();
                shd.effectColor = new Color(0f,0f,0f,0.9f); shd.effectDistance = new Vector2(2f,-2f);
                return bt;
            }

            var btnResume  = MakePauseBtn("BtnResume",  "继续演出", 0.50f);
            var btnRestart = MakePauseBtn("BtnRestart", "重新开始", 0.40f);
            var btnMenu    = MakePauseBtn("BtnToMenu",  "返回主菜单", 0.30f);

            var pauseCtrl = pauseCanvasGo.AddComponent<PauseMenu>();
            pauseCtrl.panel = pauseCg;
            pauseCtrl.resumeButton = btnResume;
            pauseCtrl.restartButton = btnRestart;
            pauseCtrl.menuButton = btnMenu;
            pauseCtrl.levelScene = "Act1_Level";

            // ---------- 开场章节卡 ----------
            var ctCanvasGo = new GameObject("ChapterCanvas");
            var ctCanvas = ctCanvasGo.AddComponent<Canvas>();
            ctCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            ctCanvas.sortingOrder = 999;
            ctCanvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            ctCanvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1920f, 1080f);
            var ctFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Image MakeCtImage(string nm, Vector2 aMin, Vector2 aMax, Color col)
            {
                var g = new GameObject(nm);
                g.transform.SetParent(ctCanvasGo.transform, false);
                var r = g.AddComponent<RectTransform>();
                r.anchorMin = aMin; r.anchorMax = aMax;
                r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
                var im = g.AddComponent<Image>();
                im.color = col; im.raycastTarget = false;
                return im;
            }

            var ctArt = MakeCtImage("CtArt", Vector2.zero, Vector2.one, new Color(1f,1f,1f,0f));
            var ctSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Act1/Backdrop/bg_act1_mirrorstage.png");
            if (ctSprite != null) { ctArt.sprite = ctSprite; ctArt.preserveAspect = false; }

            var ctBlack = MakeCtImage("CtBlack", Vector2.zero, Vector2.one, new Color(0f,0f,0f,1f));

            var actGo = new GameObject("CtAct");
            actGo.transform.SetParent(ctCanvasGo.transform, false);
            var actRt = actGo.AddComponent<RectTransform>();
            actRt.anchorMin = new Vector2(0.5f, 0.40f); actRt.anchorMax = new Vector2(0.5f, 0.40f);
            actRt.sizeDelta = new Vector2(900f, 70f);
            var actTxt = actGo.AddComponent<Text>();
            actTxt.font = ctFont; actTxt.fontSize = 34;
            actTxt.alignment = TextAnchor.MiddleCenter;
            actTxt.color = new Color(0.86f, 0.76f, 0.60f, 0f);
            actTxt.text = "第一幕　序曲";
            actTxt.raycastTarget = false;

            var nmGo = new GameObject("CtName");
            nmGo.transform.SetParent(ctCanvasGo.transform, false);
            var nmRt = nmGo.AddComponent<RectTransform>();
            nmRt.anchorMin = new Vector2(0.5f, 0.335f); nmRt.anchorMax = new Vector2(0.5f, 0.335f);
            nmRt.sizeDelta = new Vector2(1100f, 110f);
            var nmTxt = nmGo.AddComponent<Text>();
            nmTxt.font = ctFont; nmTxt.fontSize = 62; nmTxt.fontStyle = FontStyle.Bold;
            nmTxt.alignment = TextAnchor.MiddleCenter;
            nmTxt.color = new Color(0.97f, 0.93f, 0.85f, 0f);
            nmTxt.text = "Overture";
            nmTxt.raycastTarget = false;
            var nmSh = nmGo.AddComponent<Shadow>();
            nmSh.effectColor = new Color(0f,0f,0f,0.9f); nmSh.effectDistance = new Vector2(2f,-2f);

            var ct = ctCanvasGo.AddComponent<ChapterTitle>();
            ct.art = ctArt; ct.black = ctBlack; ct.actText = actTxt; ct.nameText = nmTxt;
            // 开场：章节卡播完后，主角躺地苏醒 → 站起 → 独白 → 解锁操作
            var iw = player.AddComponent<IntroWake>();
            iw.chapter = ct;
            iw.sw = player.GetComponent<VisualSwitcher>();
            iw.pc = player.GetComponent<PlayerController>();
            iw.atk = player.GetComponent<PlayerAttack>();
            iw.hurt = player.GetComponent<PlayerHurt>();
            iw.lines = new[] {
                "醒来时，我的手里攥着一截断弦，掌心已经留下了一道细长的红印。",
                "我想不起自己是怎么来到这里的，却清楚地记得，出门时要跨过第三块木地板。",
                "那块地板已经松动很久了，倘若不小心踩上去，连台上的乐师都会听见。"
            };
            iw.hold = 5.5f;

            // ---------- 音效 ----------
            var sfxGo = new GameObject("Sfx");
            var sfx = sfxGo.AddComponent<Sfx>();
            sfx.whip   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_whip.wav");
            sfx.hit    = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hit.wav");
            sfx.hurt   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hurt.wav");
            sfx.pickup = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_pickup.wav");
            sfx.jump   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_jump.wav");
            sfx.land   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_land.wav");
            sfx.note   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_note.wav");
            sfx.step   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_step.wav");
            sfx.eshot  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_eshot.wav");
            sfx.edie   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_edie.wav");
            sfx.clap       = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_clap.wav");
            sfx.eswing     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_eswing.wav");
            sfx.epaper     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_epaper.wav");
            sfx.estomp     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_estomp.wav");
            sfx.ebolt      = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_ebolt.wav");
            sfx.bossphase  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_bossphase.wav");
            sfx.duelslash  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelslash.wav");
            sfx.duellunge  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duellunge.wav");
            sfx.duelspin   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelspin.wav");
            sfx.duelslam   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelslam.wav");
            sfx.duelblock  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelblock.wav");
            Debug.Log($"[Level] 音效已挂载");

            // ---------- 血量 UI ----------
            var hpCanvasGo = new GameObject("HealthCanvas");
            var hpCanvas = hpCanvasGo.AddComponent<Canvas>();
            hpCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hpCanvas.sortingOrder = 997;
            hpCanvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            var hpFull = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/lamp_lit.png");
            var hpEmpty = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/lamp_off.png");
            var hurt = player.GetComponent<PlayerHurt>();

            // 血量 UI：血条（底 + Filled 填充 + 数值）
            var whiteHpSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/white_px.png");
            // 血条金边
            var barFrameGo = new GameObject("HPBarFrame");
            barFrameGo.transform.SetParent(hpCanvasGo.transform, false);
            var frRt = barFrameGo.AddComponent<RectTransform>();
            frRt.anchorMin = new Vector2(0f, 1f); frRt.anchorMax = new Vector2(0f, 1f);
            frRt.pivot = new Vector2(0f, 1f);
            frRt.sizeDelta = new Vector2(328f, 34f);
            frRt.anchoredPosition = new Vector2(20f, -18f);
            var frImg = barFrameGo.AddComponent<Image>();
            frImg.sprite = whiteHpSp; frImg.color = new Color(0.84f, 0.68f, 0.34f, 1f);
            frImg.raycastTarget = false;

            var barBgGo = new GameObject("HPBarBg");
            barBgGo.transform.SetParent(hpCanvasGo.transform, false);
            var bRt = barBgGo.AddComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0f, 1f); bRt.anchorMax = new Vector2(0f, 1f);
            bRt.pivot = new Vector2(0f, 1f);
            bRt.sizeDelta = new Vector2(320f, 26f);
            bRt.anchoredPosition = new Vector2(24f, -22f);
            var bImg = barBgGo.AddComponent<Image>();
            bImg.sprite = whiteHpSp; bImg.color = new Color(0.10f, 0.09f, 0.09f, 0.88f);
            bImg.raycastTarget = false;

            var barFillGo = new GameObject("HPBarFill");
            barFillGo.transform.SetParent(barBgGo.transform, false);
            var fRt = barFillGo.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero; fRt.anchorMax = Vector2.one;
            fRt.offsetMin = new Vector2(2f, 2f); fRt.offsetMax = new Vector2(-2f, -2f);
            var fImg = barFillGo.AddComponent<Image>();
            fImg.sprite = whiteHpSp; fImg.color = new Color(0.82f, 0.30f, 0.26f, 1f);
            fImg.type = Image.Type.Filled; fImg.fillMethod = Image.FillMethod.Horizontal; fImg.fillAmount = 1f;
            fImg.raycastTarget = false;

            var hpTxtGo = new GameObject("HPText");
            hpTxtGo.transform.SetParent(barBgGo.transform, false);
            var tRt = hpTxtGo.AddComponent<RectTransform>();
            tRt.anchorMin = Vector2.zero; tRt.anchorMax = Vector2.one;
            tRt.offsetMin = Vector2.zero; tRt.offsetMax = Vector2.zero;
            var hpTxt = hpTxtGo.AddComponent<Text>();
            hpTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hpTxt.fontSize = 16; hpTxt.alignment = TextAnchor.MiddleCenter;
            hpTxt.color = new Color(0.96f, 0.92f, 0.84f, 1f);
            hpTxt.text = "5 / 5"; hpTxt.raycastTarget = false;

            var hui = hpCanvasGo.AddComponent<HealthUI>();
            hui.player = hurt;
            hui.barBg = bImg;
            hui.barFill = fImg;
            hui.hpText = hpTxt;
            hui.fullSprite = hpFull;
            hui.emptySprite = hpEmpty;
            Debug.Log("[Level] 血量 UI：血条");

            // ---------- 叙事文字 UI ----------
            var loreCanvasGo = new GameObject("LoreCanvas");
            var loreCanvas = loreCanvasGo.AddComponent<Canvas>();
            loreCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            loreCanvas.sortingOrder = 998;
            loreCanvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            var panelGo = new GameObject("LorePanel");
            panelGo.transform.SetParent(loreCanvasGo.transform, false);
            var panelRt = panelGo.AddComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.08f, 0.10f);
            panelRt.anchorMax = new Vector2(0.92f, 0.38f);
            panelRt.offsetMin = Vector2.zero;
            panelRt.offsetMax = Vector2.zero;
            var panelImg = panelGo.AddComponent<Image>();
            var woodSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/panel_wood.png");
            if (woodSp != null)
            {
                panelImg.sprite = woodSp;
                panelImg.type = Image.Type.Sliced;
                panelImg.color = new Color(0.85f, 0.85f, 0.85f, 0.96f);
            }
            else panelImg.color = new Color(0.04f, 0.05f, 0.07f, 0.88f);
            var cg = panelGo.AddComponent<CanvasGroup>();
            cg.alpha = 0f;

            var titleGo = new GameObject("LoreTitle");
            titleGo.transform.SetParent(panelGo.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.03f, 0.68f);
            titleRt.anchorMax = new Vector2(0.97f, 0.95f);
            titleRt.offsetMin = Vector2.zero; titleRt.offsetMax = Vector2.zero;
            var titleTxt = titleGo.AddComponent<Text>();
            titleTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            titleTxt.fontSize = 36;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = new Color(1.00f, 0.90f, 0.66f);
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.text = "";

            var bodyGo = new GameObject("LoreBody");
            bodyGo.transform.SetParent(panelGo.transform, false);
            var bodyRt = bodyGo.AddComponent<RectTransform>();
            bodyRt.anchorMin = new Vector2(0.03f, 0.08f);
            bodyRt.anchorMax = new Vector2(0.97f, 0.66f);
            bodyRt.offsetMin = Vector2.zero; bodyRt.offsetMax = Vector2.zero;
            var bodyTxt = bodyGo.AddComponent<Text>();
            bodyTxt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyTxt.fontSize = 30;
            bodyTxt.color = new Color(0.98f, 0.95f, 0.90f);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.text = "";

            var lore = loreCanvasGo.AddComponent<LorePopup>();
            lore.group = cg;
            lore.titleText = titleTxt;
            lore.bodyText = bodyTxt;

            // ---------- 隐藏区里的可拾取物品 ----------
            var itemGo = new GameObject("Item_Neck");
            itemGo.transform.SetParent(hiddenRoot, false);
            itemGo.transform.position = new Vector3(HiddenX + 9.0f, GROUND_Y + 1.1f, 0f);
            var itemCol = itemGo.AddComponent<BoxCollider2D>();
            itemCol.isTrigger = true;
            itemCol.size = new Vector2(1.6f, 2.4f);

            var itemVis = new GameObject("Visual");
            itemVis.transform.SetParent(itemGo.transform, false);
            var itemSr = itemVis.AddComponent<SpriteRenderer>();
            var itemSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/item_neck.png");
            if (itemSp == null) itemSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/prop_string.png");
            if (itemSp != null) itemSr.sprite = itemSp;
            itemSr.color = Color.white;
            itemSr.sortingOrder = 8;
            itemVis.transform.localScale = Vector3.one * 0.82f;

            var pickup = itemGo.AddComponent<ItemPickup>();
            pickup.itemId = "neck";
            pickup.itemName = "琴头";
            pickup.popup = lore;
            pickup.visual = itemVis.transform;
            pickup.lore = new[] {
                    "枫木雕成的琴头上，一截断弦仍紧紧地绕在乌木弦轴上。",
                    "背面依稀刻着一个名字，其中几个字母已经被磨得难以辨认。",
                    "与略微发暗的漆面相比，断口处的木色浅得出奇，仿佛不久前才从琴上折断。"
                };
            Debug.Log("[Level] 隐藏区物品已放置 x=" + (HiddenX + 9.0f));

            // ---------- 掉坑判定 ----------
            var frGo = new GameObject("FallRespawn");
            var fr = frGo.AddComponent<FallRespawn>();
            fr.player = player.transform;
            fr.pc = player.GetComponent<PlayerController>();
            fr.deathY = GROUND_Y - 3.5f;
            fr.respawnY = GROUND_Y;
            fr.areaTr = at;
            fr.hiddenX = HiddenX;
            fr.useHiddenArea = true;
            if (hurt != null) hurt.respawn = fr;

            var he = exitGo.AddComponent<HiddenExit>();
            he.player = player.transform;
            he.pc = player.GetComponent<PlayerController>();
            he.areaTr = at;
            he.targetArea = 4;        // 隐藏区出口回下一间（不跳过房间 4）
            he.standY = GROUND_Y;

// ---------- BGM ----------
            var ___bgmGo = new GameObject("Bgm");
            var ___bgm = ___bgmGo.AddComponent<BgmPlayer>();
            ___bgm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_act1.wav");
                        var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(sc, ScenePath);
            SceneListFix.Ensure(ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Level] 关卡生成完成：{ScenePath}");
            Debug.Log($"[Level] 分区 {data.zones.Length} 个，平台 {n} 个，关卡宽 {levelW:F1} 单位，共 {Mathf.CeilToInt(levelW / RoomW)} 房间");
        }

        // ---------------- 辅助 ----------------

        static Sprite _crate, _beam, _cable, _rope;

        static void BuildEnemy(Transform parent, float x, float y, int facing)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Characters/PaperAudience/paper_audience_220.png");
            if (sp == null) { Debug.LogWarning("[Level] 纸人贴图缺失"); return; }

            var go = new GameObject($"PaperAudience_{x:F0}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 6;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.0f, 3.0f);
            col.offset = new Vector2(0f, 1.5f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            var ai = go.AddComponent<PaperAudience>();
            ai.facing = facing;
            ai.debugKeys = false;
            ai.debugLog = false;
            ai.noteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/PaperAudience/paper_note.png");
            if (ai.noteSprite == null) Debug.LogWarning("[Level] paper_note.png 缺失");
        }

        static void BuildDuelist(Transform parent, float x, float y)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BossDuelist.prefab");
            if (prefab == null) { Debug.LogWarning("[Level] BossDuelist 预制体缺失"); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = "BossDuelist";
            go.transform.position = new Vector3(x, y, 0f);
        }

        static void BuildFlyer(Transform parent, float x, float y)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/Flyer/flyer_moth.png");
            if (sp == null) { Debug.LogWarning("[Level] 纸蛾贴图缺失"); return; }

            var go = new GameObject($"Flyer_{x:F0}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, y, 0f);

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 7;
            float k = 1.1f / Mathf.Max(0.01f, sp.bounds.size.x);
            vis.transform.localScale = new Vector3(k, k, 1f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.9f, 0.55f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            var fe = go.AddComponent<FlyerEnemy>();
            fe.bulletSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/fx_note.png");
            fe.hp = 4;
        }

        static void BuildMarionette(Transform parent, float x, float y)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Marionette.prefab");
            if (prefab == null) { Debug.LogWarning("[Level] Marionette 预制体缺失"); return; }

            var go = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(prefab, parent);
            go.name = $"Marionette_{x:F0}";
            go.transform.position = Vector3.zero;

            // 预制体原点不一定在脚底 —— 量出所有 SpriteRenderer 的最低点，
            // 把它抬到 y=0，这样脚底就落在给定的地面高度上
            float minY = float.MaxValue;
            foreach (var sr0 in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr0.sprite == null) continue;
                minY = Mathf.Min(minY, sr0.bounds.min.y);
            }
            float lift = (minY == float.MaxValue) ? 0f : -minY;
            go.transform.position = new Vector3(x, y + lift + MarionetteFootLift, 0f);
            Debug.Log($"[Level] 木偶 x={x:F1} 自动校正 {lift:+0.000;-0.000;0}，手动 {MarionetteFootLift:+0.000;-0.000;0}，最终 y={y + lift + MarionetteFootLift:F3}");

            // 预制体本身没有碰撞体，补一个，玩家才打得到
            if (go.GetComponent<Collider2D>() == null)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(0.6f, 1.6f);
                bc.offset = new Vector2(0f, 0.8f);
            }
        }

        static void MakeGround(Transform parent, float x1, float x2)
        {
            if (x2 - x1 < 0.1f) return;
            var go = new GameObject($"Ground_{x1:F1}_{x2:F1}");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((x1 + x2) * 0.5f, GROUND_Y - 0.5f, 0f);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(x2 - x1, 1f);
        }

        static float BuildBackdrop(Transform parent, float centerX, string path, float floorFrac, string tag, float width = 19.2f)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) { Debug.LogWarning("[Level] 背幕缺失: " + path); return 8.1f; }

            var go = new GameObject(tag);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = -100;

            float spW = sp.rect.width / sp.pixelsPerUnit;
            float spH = sp.rect.height / sp.pixelsPerUnit;
            float k = width / spW;                        // 统一到指定宽度（21:9 图 → 宽 25.2、高 10.8）
            go.transform.localScale = new Vector3(k, k, 1f);

            float bgH = spH * k;
            float bottom = GROUND_Y - bgH * floorFrac;
            float centerY = bottom + bgH * 0.5f;
            go.transform.position = new Vector3(centerX, centerY, 0f);
            go.AddComponent<BackdropAlign>();     // 可在 Inspector 拖 yOffset 微调，不重建就不会丢
            return centerY;
        }

        // 前景幕布（第一幕第 0 间右侧大红幕）：画在玩家上面，角色走过去就藏在幕布后面
        static void AddCurtainForeground(Transform parent, float centerX, float centerY)
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Act1/Backdrop/room1_corridor_fg.png");
            if (sp == null) { Debug.LogWarning("[Level] 幕布前景缺失"); return; }
            const float SrcW = 3024f, SrcH = 1296f, W = 25.2f, H = 10.8f;
            const float X0 = 2050f, X1 = 2920f, Y0 = 0f, Y1 = 1160f;   // 源图像素（Y 从顶）
            var go = new GameObject("CurtainForeground");
            go.transform.SetParent(parent, false);
            float w = (X1 - X0) / SrcW * W;
            float h = (Y1 - Y0) / SrcH * H;
            go.transform.position = new Vector3(
                centerX + (((X0 + X1) * 0.5f) / SrcW - 0.5f) * W,
                centerY + (0.5f - ((Y0 + Y1) * 0.5f) / SrcH) * H, 0f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = 35;     // 玩家图像 24~29、武器/攻击 28 → 都在幕布后面
            go.transform.localScale = new Vector3(w / (sp.rect.width / sp.pixelsPerUnit), h / (sp.rect.height / sp.pixelsPerUnit), 1f);
        }

        /// <summary>Cinemachine 接入：Brain + VirtualCamera 跟随 CameraRig</summary>
        public static void SetupCinemachine(Camera cam, Transform rig)
        {
            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain == null) brain = cam.gameObject.AddComponent<CinemachineBrain>();
            brain.m_UpdateMethod = CinemachineBrain.UpdateMethod.ManualUpdate;
            var drv = cam.GetComponent<CinemachineDriver>();
            if (drv == null) drv = cam.gameObject.AddComponent<CinemachineDriver>();
            drv.brain = brain;
            brain.m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 1.2f);

            var oldV = GameObject.Find("CM vcam");
            if (oldV != null) UnityEngine.Object.DestroyImmediate(oldV);

            var vGo = new GameObject("CM vcam");
            var vcam = vGo.AddComponent<CinemachineVirtualCamera>();
            vcam.Follow = rig;
            vcam.Priority = 10;
            var body = vcam.AddCinemachineComponent<CinemachineTransposer>();
            body.m_BindingMode = CinemachineTransposer.BindingMode.WorldSpace;
            body.m_FollowOffset = new Vector3(0f, 0f, -10f);
            body.m_XDamping = 0f; body.m_YDamping = 0f; body.m_ZDamping = 0f;
            vcam.m_Lens.Orthographic = true;
            vcam.m_Lens.OrthographicSize = cam.orthographicSize;
            Debug.Log($"[Cam] Cinemachine 已接入，正交 {cam.orthographicSize}");
        }

        static void BuildPlatform(Transform parent, Plat p)
        {
            float topY   = p.y / PPU;
            float width  = p.w / PPU;
            float centerX = (p.x + p.w * 0.5f) / PPU;
            const float wireThick = 0.10f;

            var root = new GameObject($"{p.type}_{p.x}");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(centerX, topY - wireThick * 0.5f, 0f);

            // 薄条单向碰撞：从下往上可穿，站在上面，按 ↓ 可掉下去
            var bc = root.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(width, wireThick);
            bc.usedByEffector = true;
            var eff = root.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
            eff.surfaceArc = 170f;
            eff.useColliderMask = false;
            root.AddComponent<OneWayPlatform>();

            // 钢索
            if (_cable != null)
            {
                float cw = _cable.rect.width / _cable.pixelsPerUnit;
                float ch = _cable.rect.height / _cable.pixelsPerUnit;
                var go = new GameObject("cable");
                go.transform.SetParent(root.transform, false);
                go.transform.localScale = new Vector3(width / cw, (wireThick + 0.05f) / ch, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _cable;
                sr.sortingOrder = 10;
            }

            // 两端吊绳：往上拉到画面上方
            if (_rope != null)
            {
                float rw = _rope.rect.width / _rope.pixelsPerUnit;
                float rh = _rope.rect.height / _rope.pixelsPerUnit;
                const float ropeTop = 14.0f;
                float ropeLen = Mathf.Max(0.6f, ropeTop - topY);
                float halfW = Mathf.Max(0.15f, width * 0.5f - 0.14f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    var rgo = new GameObject("rope");
                    rgo.transform.SetParent(root.transform, false);
                    rgo.transform.localPosition = new Vector3(sx * halfW, wireThick * 0.5f + ropeLen * 0.5f, 0f);
                    rgo.transform.localScale = new Vector3(0.09f / rw, ropeLen / rh, 1f);
                    var rsr = rgo.AddComponent<SpriteRenderer>();
                    rsr.sprite = _rope;
                    rsr.sortingOrder = 9;
                }
            }
        }

        public static GameObject BuildPlayer(Vector3 pos)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.layer = 9;                  // 独立层，避免地面检测探到自己
            player.transform.position = pos;

            var rb = player.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            rb.gravityScale = 3f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = player.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.5f, 1.75f);
            col.offset = new Vector2(0f, 0.875f);

            var gc = new GameObject("GroundCheck");
            gc.transform.SetParent(player.transform, false);
            gc.transform.localPosition = new Vector3(0f, 0.03f, 0f);

            // 视觉：复用待机立绘 + 走路 / 跑步序列帧
            var rig = new GameObject("Actor_Rig");
            rig.transform.SetParent(player.transform, false);
            var idle = BuildFrameVisual(rig.transform, "Assets/Art/Characters", "character_idle", null, 0f, 25, true);
            var walk = BuildFrameVisual(rig.transform, "Assets/Art/Characters/WalkFrames", "walk_", "walk_info.json", 12f, 26, false);
            var run  = BuildFrameVisual(rig.transform, "Assets/Art/Characters/RunFrames",  "run_",  "run_info.json",  20f, 27, false);
            var jump = BuildFrameVisual(rig.transform, "Assets/Art/Characters/JumpFrames", "jump_", null, 20f, 26, false);
            var fall = BuildFrameVisual(rig.transform, "Assets/Art/Characters/FallFrames", "fall_", null, 12f, 26, false);
            var land = BuildFrameVisual(rig.transform, "Assets/Art/Characters/LandFrames", "land_", null, 18f, 26, false);
            var attackVis = BuildFrameVisual(rig.transform, "Assets/Art/Characters/AttackFrames", "attack_", null, 24f, 28, false);
            var dashVis = BuildFrameVisual(rig.transform, "Assets/Art/Characters/DashFrames", "dash_", null, 24f, 29, false);
            var deathVis = BuildFrameVisual(rig.transform, "Assets/Art/Characters/DeathFrames", "death_", null, 12f, 25, false);
            var wakeVis = BuildFrameVisual(rig.transform, "Assets/Art/Characters/WakeFrames", "wake_", null, 10f, 24, false);

            var pc = player.AddComponent<PlayerController>();
            pc.groundCheck = gc.transform;
            pc.groundMask = ~((1 << 8) | (1 << 9));

            if (player.GetComponent<PlayerHurt>() == null)
                player.AddComponent<PlayerHurt>();
            if (player.GetComponent<PlayerUpgrades>() == null)
                player.AddComponent<PlayerUpgrades>();
            if (player.GetComponent<DashAfterimage>() == null)
                player.AddComponent<DashAfterimage>();
            if (player.GetComponent<ControlsHint>() == null)
                player.AddComponent<ControlsHint>();

            var atk = player.AddComponent<PlayerAttack>();
            atk.pc = pc;
            atk.whipSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/fx_whip.png");
            atk.slashSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/whip_slash.png");
            atk.useCodeSlash = true;      // 动画帧已无弧线，用代码画的鞭影
            atk.noteSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/fx_note.png");
            if (atk.whipSprite == null) Debug.LogWarning("[Level] fx_whip.png 缺失");
            if (atk.noteSprite == null) Debug.LogWarning("[Level] fx_note.png 缺失");

            var sw = player.AddComponent<VisualSwitcher>();
            sw.pc = pc;
            sw.flipRoot = rig.transform;
            sw.idleVisual = idle;
            sw.walkAnim = walk != null ? walk.GetComponent<SpriteFrameAnimator>() : null;
            sw.runAnim  = run  != null ? run.GetComponent<SpriteFrameAnimator>()  : null;
            sw.jumpAnim = jump != null ? jump.GetComponent<SpriteFrameAnimator>() : null;
            sw.fallAnim = fall != null ? fall.GetComponent<SpriteFrameAnimator>() : null;
            sw.landAnim = land != null ? land.GetComponent<SpriteFrameAnimator>() : null;
            sw.attackAnim = attackVis != null ? attackVis.GetComponent<SpriteFrameAnimator>() : null;
            sw.dashAnim = dashVis != null ? dashVis.GetComponent<SpriteFrameAnimator>() : null;
            sw.deathAnim = deathVis != null ? deathVis.GetComponent<SpriteFrameAnimator>() : null;
            if (sw.deathAnim != null) { sw.deathAnim.loop = false; sw.deathAnim.gameObject.SetActive(false); }
            sw.wakeAnim = wakeVis != null ? wakeVis.GetComponent<SpriteFrameAnimator>() : null;
            if (sw.wakeAnim != null) { sw.wakeAnim.loop = false; sw.wakeAnim.fps = 10f; sw.wakeAnim.gameObject.SetActive(false); }
            if (sw.attackAnim != null) { sw.attackAnim.loop = false; sw.attackAnim.gameObject.SetActive(false); }

            return player;
        }

        static Material _unlit;
        public static Material Unlit()
        {
            if (_unlit != null) return _unlit;
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _unlit = new Material(sh) { name = "CharacterUnlit" };
            return _unlit;
        }

        public static GameObject BuildFrameVisual(Transform parent, string folder, string prefix,
                                           string infoFile, float fps, int order, bool single)
        {
            if (!AssetDatabase.IsValidFolder(folder) && !folder.Contains("Characters")) return null;
            var list = new List<Sprite>();
            if (single)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{prefix}.png");
                if (sp == null) return null;
                list.Add(sp);
            }
            else
            {
                for (int i = 0; i < 60; i++)
                {
                    var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{prefix}{i:00}.png");
                    if (sp == null) break;
                    list.Add(sp);
                }
            }
            if (list.Count == 0) return null;

            float footPad = 0f;
            if (infoFile != null)
            {
                var ip = $"{folder}/{infoFile}";
                if (File.Exists(ip))
                {
                    var w = JsonUtility.FromJson<WalkInfo>(File.ReadAllText(ip));
                    footPad = w.footPad;
                }
            }

            string nm = single ? "IdleVisual"
                      : folder.Contains("Run")  ? "RunVisual"
                      : folder.Contains("Jump") ? "JumpVisual"
                      : folder.Contains("Fall") ? "FallVisual"
                      : folder.Contains("Land") ? "LandVisual"
                      : folder.Contains("Attack") ? "AttackVisual"
                      : folder.Contains("Dash") ? "DashVisual"
                      : folder.Contains("Wake") ? "WakeVisual"
                      : "WalkVisual";
            var go = new GameObject(nm);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = list[0];
            sr.sortingOrder = order;
            sr.sharedMaterial = Unlit();
            float spH = list[0].rect.height / list[0].pixelsPerUnit;
            float k = single ? 1.8f / spH : 1f;     // 序列帧已归一化（站立=1.8单位）
            go.transform.localScale = Vector3.one * k;
            go.transform.localPosition = new Vector3(0f, 0.9f - footPad * k, 0f);

            if (!single)
            {
                var fa = go.AddComponent<SpriteFrameAnimator>();
                fa.sr = sr;
                fa.frames = list.ToArray();
                fa.fps = fps;
            }
            return go;
        }

        [Serializable] public class WalkInfo { public int frames, w, h; public float ppu, footPad; }
    }
}
