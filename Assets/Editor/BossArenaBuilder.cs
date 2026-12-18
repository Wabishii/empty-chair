using UnityEngine;
using UnityEngine.Timeline;
using UnityEngine.Playables;
using Cinemachine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Collections.Generic;

namespace EmptyChair.EditorTools
{
    /// <summary>生成 Boss 场地场景 Assets/Scenes/BossArena.unity</summary>
    public static class BossArenaBuilder
    {
        const string ScenePath = "Assets/Scenes/BossArena.unity";
        const string FinalScenePath = "Assets/Scenes/BossArena_Final.unity";
        static bool _final;
        static string _scenePath = ScenePath;
        const float GROUND_Y = 2.70f;
        const float ViewH = 14.4f;                   // 相机视野高度（比关卡大 33%）
        const float ViewW = ViewH * 16f / 9f;        // 25.6
        const float HalfViewW = ViewW * 0.5f;        // 12.8
        // ---- 单张 21:9 模式（优先）：高 25.2 → 宽 58.8，无接缝 ----
        // 中 Boss 场用旧图；最终 Boss 场(第二幕)用新图
        static string FullPath => _final ? "Assets/Art/Boss/boss_arena2_full.png" : "Assets/Art/Boss/boss_arena_full.png";
        const float BgH = 25.2f;                     // 背景高度
        static float FullWCalc()
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(FullPath);
            if (sp == null) return BgH * 21f / 9f;
            return BgH * (sp.rect.width / sp.rect.height);
        }
        // 中 Boss 旧图 0.20；最终 Boss 新图（乐池·排练厅）地板线实测在距底 0.14（原 0.20 会让角色浮在地板上方）
        static float FullFloorFrac => _final ? 0.14f : 0.20f;
        static bool UseFull => AssetDatabase.LoadAssetAtPath<Sprite>(FullPath) != null;
        // ---- 三张 4:3 拼接的备用模式 ----
        const float BgW = 33.6f;                     // 单张 4:3 宽 → 高 25.2
        const float ArenaRooms = 3f;
        static float ArenaW => UseFull ? FullWCalc() : (BgW * ArenaRooms);
        const float PPU = 100f;
        // 默认机位：让地面落在屏幕下方约 78% 处，上方留出垂绳与黑暗
        const float DefaultCamY = 2.70f + (0.78f - 0.5f) * ViewH;   // 6.73

        [MenuItem("Theater/15. Build Boss Arena", false, 15)]
        public static void BuildAndSave()
        {
            _final = false;
            _scenePath = ScenePath;
            BuildInternal();
        }

        [MenuItem("Theater/19. Build Final Boss Arena", false, 19)]
        public static void BuildFinal()
        {
            _final = true;
            _scenePath = FinalScenePath;
            BuildInternal();
        }

        static void BuildInternal()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            float bgCenterY = BuildBackdrops();
            BuildGround();
            BuildWirePlatforms();
            if (!UseFull) BuildSeamPillars();
            BuildWalls();
            var player = BuildPlayer();
            var cam = BuildCamera(bgCenterY, player);
            BossPaper boss = null;
            BossDuelist duelist = null;
            if (_final) duelist = BuildFinalDuelist();
            else boss = BuildBoss();
            BuildUI(cam, player, boss, duelist);
            BuildPauseMenu();
            BuildSfx();

// ---------- BGM ----------
            var ___bgmGo = new GameObject("Bgm");
            var ___bgm = ___bgmGo.AddComponent<BgmPlayer>();
            ___bgm.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_boss.wav");
                        System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, _scenePath);
            AddToBuildSettings();
            Debug.Log($"[Boss] 场地已生成：{_scenePath}  {ArenaW:F1}×{BgH:F1} 单位，视野 {ViewW:F1}×{ViewH:F1}，可上下移动 {BgH-ViewH:F1}");
        }

        // ---------------- 背景：3 张 21:9 并排 ----------------
        static float BuildBackdrops()
        {
            // 单张 21:9 优先
            if (UseFull)
            {
                var rootF = new GameObject("Backdrops").transform;
                var spF = AssetDatabase.LoadAssetAtPath<Sprite>(FullPath);
                var goF = new GameObject("BG_Full");
                goF.transform.SetParent(rootF, false);
                var srF = goF.AddComponent<SpriteRenderer>();
                srF.sprite = spF;
                srF.sortingOrder = -100;
                float spWF = spF.rect.width / spF.pixelsPerUnit;
                float spHF = spF.rect.height / spF.pixelsPerUnit;
                float kF = BgH / spHF;
                goF.transform.localScale = new Vector3(kF, kF, 1f);
                float bgHF = spHF * kF;
                float bottomF = GROUND_Y - bgHF * FullFloorFrac;
                float centerYF = bottomF + bgHF * 0.5f;
                goF.transform.position = new Vector3(FullWCalc() * 0.5f, centerYF, 0f);
                Debug.Log($"[Boss] 单图模式：{FullWCalc():F1}×{BgH:F1} 单位，无接缝");
                return centerYF;
            }

            var root = new GameObject("Backdrops").transform;
            string[] paths = {
                "Assets/Art/Boss/boss_arena_left.png",
                "Assets/Art/Boss/boss_arena_mid.png",
                "Assets/Art/Boss/boss_arena_right.png",
            };
            // 美术图还没到时用主舞台图占位
            string fallback = "Assets/Art/Act1/Backdrop/room3_stage.png";
            float[] floorFrac = { 0.200f, 0.205f, 0.200f };   // 三张统一在 20% 附近（实测）

            float centerY = 0f;
            for (int i = 0; i < 3; i++)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                bool isFallback = sp == null;
                if (isFallback) sp = AssetDatabase.LoadAssetAtPath<Sprite>(fallback);
                if (sp == null) { Debug.LogWarning("[Boss] 背景缺失: " + paths[i]); continue; }

                var go = new GameObject(isFallback ? $"BG_{i}_placeholder" : $"BG_{i}");
                go.transform.SetParent(root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = -100;

                float spW = sp.rect.width / sp.pixelsPerUnit;
                float spH = sp.rect.height / sp.pixelsPerUnit;
                float k = BgW / spW;
                go.transform.localScale = new Vector3(k, k, 1f);

                float bgH = spH * k;
                float bottom = GROUND_Y - bgH * floorFrac[i];
                float centerYI = bottom + bgH * 0.5f;
                go.transform.position = new Vector3(i * BgW + BgW * 0.5f, centerYI, 0f);
                if (i == 0) centerY = centerYI;
            }
            if (centerY == 0f) centerY = GROUND_Y + ViewH * 0.5f;
            return centerY;
        }

        // ---------------- 接缝遮挡柱 ----------------
        static void BuildSeamPillars()
        {
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/prop_pillar.png");
            if (sp == null) { Debug.LogWarning("[Boss] prop_pillar.png 缺失，接缝会露出来"); return; }

            var root = new GameObject("SeamPillars").transform;
            float spH = sp.rect.height / sp.pixelsPerUnit;
            float spW = sp.rect.width / sp.pixelsPerUnit;
            const float PillarH = 20f;                       // 顶部超出视野上限
            float k = PillarH / spH;
            float pw = spW * k;

            for (int i = 1; i < 3; i++)                          // 两条接缝：x = 33.6 / 67.2
            {
                float x = i * BgW;
                var go = new GameObject($"SeamPillar_{i}");
                go.transform.SetParent(root, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = 5;                             // 在背景(-100)之前，角色(18+)之后
                go.transform.localScale = new Vector3(k, k, 1f);
                go.transform.position = new Vector3(x, GROUND_Y + PillarH * 0.5f, 0f);
                Debug.Log($"[Boss] 接缝柱 x={x:F1}  宽 {pw:F2} 高 {PillarH}");
            }
        }

        static void BuildGround()
        {
            var go = new GameObject("Ground");
            go.transform.position = new Vector3(ArenaW * 0.5f, GROUND_Y - 0.5f, 0f);
            var bc = go.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(ArenaW + 2f, 1f);
        }

        // ---------------- 钢丝平台（躲弹幕用，和 Act1 同款：单向、按↓可下穿）----------------
        static void BuildWirePlatforms()
        {
            var parent = new GameObject("WirePlatforms").transform;
            var cable = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/wire_cable.png");
            var rope = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/wire_rope.png");
            if (cable == null || rope == null) { Debug.LogWarning("[Boss] 钢丝素材缺失，跳过"); return; }

            // (中心 x, 顶面 y, 宽度)：5 条，中间最高、向两边递减；中间那条高于 Boss 头顶（Boss 顶 ≈ 10.7）
            float wc = ArenaW * 0.5f;
            float[,] specs =
            {
                { wc - 16.05f, 5.8f, 4.0f },
                { wc - 8.0f,  8.8f, 4.0f },
                { wc,        11.6f, 4.4f },
                { wc + 8.0f,  8.8f, 4.0f },
                { wc + 16.05f, 5.8f, 4.0f },
            };

            const float wireThick = 0.10f;
            int n = 0;
            for (int i = 0; i < specs.GetLength(0); i++)
            {
                float cx = specs[i, 0], topY = specs[i, 1], width = specs[i, 2];
                var root = new GameObject("WirePlatform_" + i);
                root.transform.SetParent(parent, false);
                root.transform.position = new Vector3(cx, topY - wireThick * 0.5f, 0f);

                var bc = root.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(width, wireThick);
                bc.usedByEffector = true;
                var eff = root.AddComponent<PlatformEffector2D>();
                eff.useOneWay = true;
                eff.surfaceArc = 170f;
                eff.useColliderMask = false;
                root.AddComponent<OneWayPlatform>();

                float cw = cable.rect.width / cable.pixelsPerUnit;
                float ch = cable.rect.height / cable.pixelsPerUnit;
                var cgo = new GameObject("cable");
                cgo.transform.SetParent(root.transform, false);
                cgo.transform.localScale = new Vector3(width / cw, (wireThick + 0.05f) / ch, 1f);
                var sr = cgo.AddComponent<SpriteRenderer>();
                sr.sprite = cable; sr.sortingOrder = 10;

                float rw = rope.rect.width / rope.pixelsPerUnit;
                float rh = rope.rect.height / rope.pixelsPerUnit;
                const float ropeTop = 22.0f;
                float ropeLen = Mathf.Max(0.6f, ropeTop - topY);
                float halfW = Mathf.Max(0.15f, width * 0.5f - 0.14f);
                foreach (float sx in new[] { -1f, 1f })
                {
                    var rgo = new GameObject("rope");
                    rgo.transform.SetParent(root.transform, false);
                    rgo.transform.localPosition = new Vector3(sx * halfW, wireThick * 0.5f + ropeLen * 0.5f, 0f);
                    rgo.transform.localScale = new Vector3(0.09f / rw, ropeLen / rh, 1f);
                    var rsr = rgo.AddComponent<SpriteRenderer>();
                    rsr.sprite = rope; rsr.sortingOrder = 9;
                }
                n++;
            }
            Debug.Log($"[Boss] 钢丝平台 {n} 个（躲弹幕用）");
        }

        static void BuildWalls()
        {
            // 左右两道看不见的墙（战斗开始时启用）
            var root = new GameObject("Doors").transform;

            var l = new GameObject("LeftDoor");
            l.transform.SetParent(root, false);
            l.transform.position = new Vector3(0.4f, GROUND_Y + 3f, 0f);
            var lc = l.AddComponent<BoxCollider2D>();
            lc.size = new Vector2(0.8f, 8f);
            lc.enabled = false;

            var r = new GameObject("RightDoor");
            r.transform.SetParent(root, false);
            r.transform.position = new Vector3(ArenaW - 0.4f, GROUND_Y + 3f, 0f);
            var rc = r.AddComponent<BoxCollider2D>();
            rc.size = new Vector2(0.8f, 8f);
            rc.enabled = false;

            // 场地两端常驻边界墙：防止走到两边掉出地面（门只在战斗中启用）
            var bl = new GameObject("BoundaryWallL");
            bl.transform.SetParent(root, false);
            bl.transform.position = new Vector3(0f, GROUND_Y + 5f, 0f);
            var blc = bl.AddComponent<BoxCollider2D>();
            blc.size = new Vector2(0.5f, 20f);

            var br = new GameObject("BoundaryWallR");
            br.transform.SetParent(root, false);
            br.transform.position = new Vector3(ArenaW, GROUND_Y + 5f, 0f);
            var brc = br.AddComponent<BoxCollider2D>();
            brc.size = new Vector2(0.5f, 20f);
        }

        // ---------------- 玩家（复用关卡构建逻辑，含全部视觉层级）----------------
        static PlayerController BuildPlayer()
        {
            var go = Act1LevelBuilder.BuildPlayer(new Vector3(10f, GROUND_Y, 0f));
            Debug.Log("[Boss] 玩家已生成（复用 Act1 的 BuildPlayer）");
            return go.GetComponent<PlayerController>();
        }

        static Camera BuildCamera(float bgCenterY, PlayerController pc)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = ViewH * 0.5f;
            cam.transform.position = new Vector3(18f, DefaultCamY, -10f);
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.07f);

            var rigGo = new GameObject("CameraRig");
            rigGo.transform.position = new Vector3(18f, DefaultCamY, 0f);
            rigGo.AddComponent<CameraShake>();
            var follow = rigGo.AddComponent<CameraFollow>();
            follow.target = pc.transform;
            follow.offset = new Vector2(0f, DefaultCamY - GROUND_Y);
            follow.minX = HalfViewW;
            follow.maxX = ArenaW - HalfViewW;
            // 垂直：背景高 25.2，视野 14.4，可上下移动 10.8 单位
            float bgBottom = GROUND_Y - BgH * (UseFull ? FullFloorFrac : 0.20f);
            float bgTop = bgBottom + BgH;
            follow.minY = bgBottom + ViewH * 0.5f;
            follow.maxY = bgTop - ViewH * 0.5f;
            Act1LevelBuilder.SetupCinemachine(cam, rigGo.transform);
            return cam;
        }

        // ---------------- Boss（先用放大的木偶占位）----------------
        static BossPaper BuildBoss()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BossPaper.prefab");
            if (prefab == null)
            {
                Debug.LogError("[Boss] BossPaper.prefab 缺失，先跑 Theater/20 保存 Boss 预制体");
                return null;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Boss";
            go.transform.position = new Vector3(ArenaW * 0.74f, GROUND_Y, 0f);

            var bp = go.GetComponent<BossPaper>();
            if (bp == null) bp = go.AddComponent<BossPaper>();
            bp.debugKeys = false;

            // Boss 的碰撞体改成 Trigger：玩家可以穿过 Boss（不再像一堵墙），
            // 玩家的近战/音符弹用的是 OverlapCircleAll（默认会命中 Trigger），照样能打中。
            foreach (var c in go.GetComponentsInChildren<Collider2D>(true))
                c.isTrigger = true;

            Debug.Log($"[Boss] BossPaper 已放置 x={ArenaW * 0.74f:F1}（高 8 单位，占屏 55%）");
            return bp;
        }

        // ---------------- UI ----------------
        static BossDuelist BuildFinalDuelist()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BossDuelist.prefab");
            if (prefab == null) { Debug.LogError("[Boss] BossDuelist.prefab 缺失"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "BossDuelist";
            go.transform.position = new Vector3(ArenaW * 0.74f, GROUND_Y, 0f);
            var d = go.GetComponent<BossDuelist>();
            if (d != null) d.debugKeys = false;
            Debug.Log($"[Boss] 最终 Boss 刀剑「首席」已放置 x={ArenaW * 0.74f:F1}");
            return d;
        }

        static void BuildUI(Camera cam, PlayerController pc, BossPaper boss, BossDuelist duelist)
        {
            // EventSystem
            if (UnityEngine.Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // ---------- 玩家血量 UI（和 Act1 同一套脚灯）----------
            var hpCanvasGo = new GameObject("HealthCanvas");
            var hpCanvas = hpCanvasGo.AddComponent<Canvas>();
            hpCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hpCanvas.sortingOrder = 997;
            hpCanvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;

            var hpFull = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/lamp_lit.png");
            var hpEmpty = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/lamp_off.png");
            var hurt = pc.GetComponent<PlayerHurt>();
            if (hurt != null) { hurt.useRespawnPos = true; hurt.respawnPos = new Vector2(8f, GROUND_Y); }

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
            Debug.Log("[Boss] 血量 UI：血条");

            var canvasGo = new GameObject("BossCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 900;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<GraphicRaycaster>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // ---------- Boss 登场名卡（Timeline ActivationTrack 控制显隐）----------
            var introCard = new GameObject("BossIntroCard");
            introCard.transform.SetParent(canvasGo.transform, false);
            var icRt = introCard.AddComponent<RectTransform>();
            icRt.anchorMin = new Vector2(0.5f, 0.62f); icRt.anchorMax = new Vector2(0.5f, 0.62f);
            icRt.sizeDelta = new Vector2(900f, 200f);
            var icBg = introCard.AddComponent<Image>();
            icBg.color = new Color(0.02f, 0.015f, 0.02f, 0.72f);
            icBg.raycastTarget = false;

            var icNameGo = new GameObject("Name");
            icNameGo.transform.SetParent(introCard.transform, false);
            var icNameRt = icNameGo.AddComponent<RectTransform>();
            icNameRt.anchorMin = new Vector2(0.5f, 0.66f); icNameRt.anchorMax = new Vector2(0.5f, 0.66f);
            icNameRt.sizeDelta = new Vector2(900f, 110f);
            var icName = icNameGo.AddComponent<Text>();
            icName.font = font; icName.fontSize = 76; icName.fontStyle = FontStyle.Bold;
            icName.alignment = TextAnchor.MiddleCenter;
            icName.color = new Color(0.96f, 0.92f, 0.84f);
            icName.text = duelist != null ? "首 席" : "提线纸偶";
            icName.raycastTarget = false;

            var icSubGo = new GameObject("Sub");
            icSubGo.transform.SetParent(introCard.transform, false);
            var icSubRt = icSubGo.AddComponent<RectTransform>();
            icSubRt.anchorMin = new Vector2(0.5f, 0.26f); icSubRt.anchorMax = new Vector2(0.5f, 0.26f);
            icSubRt.sizeDelta = new Vector2(900f, 60f);
            var icSub = icSubGo.AddComponent<Text>();
            icSub.font = font; icSub.fontSize = 26; icSub.alignment = TextAnchor.MiddleCenter;
            icSub.color = new Color(0.80f, 0.70f, 0.56f);
            icSub.text = duelist != null ? "The Concertmaster" : "The Paper Marionette";
            icSub.raycastTarget = false;

            introCard.SetActive(false);

            PlayableDirector introDirector;
            BuildBossIntroTimeline(introCard, out introDirector);

            // 血条容器
            var barRoot = new GameObject("BossBar");
            barRoot.transform.SetParent(canvasGo.transform, false);
            var barRt = barRoot.AddComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 1f);
            barRt.anchorMax = new Vector2(0.5f, 1f);
            barRt.pivot = new Vector2(0.5f, 1f);
            barRt.sizeDelta = new Vector2(1100f, 90f);
            barRt.anchoredPosition = new Vector2(0f, -60f);
            var barCg = barRoot.AddComponent<CanvasGroup>();

            // 名字
            var nameGo = new GameObject("BossName");
            nameGo.transform.SetParent(barRoot.transform, false);
            var nameRt = nameGo.AddComponent<RectTransform>();
            nameRt.anchorMin = new Vector2(0f, 1f);
            nameRt.anchorMax = new Vector2(1f, 1f);
            nameRt.pivot = new Vector2(0.5f, 1f);
            nameRt.sizeDelta = new Vector2(0f, 40f);
            nameRt.anchoredPosition = Vector2.zero;
            var nameTxt = nameGo.AddComponent<Text>();
            nameTxt.font = font; nameTxt.fontSize = 34; nameTxt.fontStyle = FontStyle.Bold;
            nameTxt.alignment = TextAnchor.MiddleCenter;
            nameTxt.color = new Color(0.96f, 0.90f, 0.78f);
            nameTxt.text = duelist != null ? "首 席" : "提线纸偶";
            nameTxt.raycastTarget = false;
            var nsh = nameGo.AddComponent<Shadow>();
            nsh.effectColor = new Color(0f, 0f, 0f, 0.9f); nsh.effectDistance = new Vector2(2f, -2f);

            // 底槽
            var bgGo = new GameObject("BarBG");
            bgGo.transform.SetParent(barRoot.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0f, 0f);
            bgRt.anchorMax = new Vector2(1f, 0f);
            bgRt.pivot = new Vector2(0.5f, 0f);
            bgRt.sizeDelta = new Vector2(0f, 26f);
            bgRt.anchoredPosition = new Vector2(0f, 8f);
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.03f, 0.04f, 0.92f);

            // 填充
            var fillGo = new GameObject("BarFill");
            fillGo.transform.SetParent(bgGo.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero; fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(3f, 3f);
            fillRt.offsetMax = new Vector2(-3f, -3f);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = new Color(0.66f, 0.16f, 0.18f, 1f);
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 1f;
            // Image 没有 sprite 时 fillAmount 会被忽略（只画整块）
            var whiteSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/white_px.png");
            if (whiteSp != null) fillImg.sprite = whiteSp;
            else Debug.LogWarning("[Boss] white_px.png 缺失，血条不会缩短");

            // 控制器
            var ctrl = canvasGo.AddComponent<BossFight>();
            ctrl.camFollow = UnityEngine.Object.FindObjectOfType<CameraFollow>();
            ctrl.player = pc;
            ctrl.barGroup = barCg;
            ctrl.barFill = fillImg;
            ctrl.bossName = nameTxt;
            ctrl.boss = boss;
            ctrl.duelist = duelist;
            ctrl.arenaLeft = 0f;
            ctrl.arenaRight = ArenaW;
            ctrl.cameraHalfWidth = HalfViewW;
            ctrl.bossTriggerX = ArenaW * 0.56f;   // 提前触发，别被 Boss 碰撞体挡住

            var leftDoor = GameObject.Find("LeftDoor");
            var rightDoor = GameObject.Find("RightDoor");
            if (leftDoor != null) ctrl.leftDoor = leftDoor.GetComponent<Collider2D>();
            if (rightDoor != null) ctrl.rightDoor = rightDoor.GetComponent<Collider2D>();

            // ---------- 结算面板（Boss 击败后）----------
            var endGo = new GameObject("BossEndPanel");
            endGo.transform.SetParent(canvasGo.transform, false);
            var endRt = endGo.AddComponent<RectTransform>();
            endRt.anchorMin = Vector2.zero; endRt.anchorMax = Vector2.one;
            endRt.offsetMin = Vector2.zero; endRt.offsetMax = Vector2.zero;
            var endImg = endGo.AddComponent<Image>();
            endImg.color = new Color(0.02f, 0.015f, 0.02f, 1f);
            endImg.raycastTarget = false;
            var endCg = endGo.AddComponent<CanvasGroup>();

            Text MakeEndTxt(string nm, string txt, float y, int size, bool bold, Color col)
            {
                var g = new GameObject(nm);
                g.transform.SetParent(endGo.transform, false);
                var r = g.AddComponent<RectTransform>();
                r.anchorMin = new Vector2(0.5f, y); r.anchorMax = new Vector2(0.5f, y);
                r.sizeDelta = new Vector2(1400f, 120f);
                var t = g.AddComponent<Text>();
                t.font = font; t.fontSize = size;
                t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = col; t.text = txt; t.raycastTarget = false;
                return t;
            }

            var endTitle = MakeEndTxt("BossEndTitle", "剧  终", 0.58f, 110, true, new Color(0.96f, 0.92f, 0.84f));
            var endSub = MakeEndTxt("BossEndSub", "END OF ACT ONE", 0.50f, 34, false, new Color(0.80f, 0.70f, 0.56f));
            var endHint = MakeEndTxt("BossEndHint", "感谢游玩　·　《空剧场》", 0.30f, 26, false, new Color(0.72f, 0.68f, 0.62f));

            ctrl.endGroup = endCg;
            ctrl.endTitle = endTitle;
            ctrl.endHint = endHint;
            ctrl.mainMenuScene = "MainMenu";
            ctrl.introDirector = introDirector;
            ctrl.endBgm = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/bgm_end.wav");
            ctrl.endingScene = "EndingA";
            if (_final)
            {
                // 最终 Boss：掉「缺琴头的小提琴」→ 有琴头自动合成小提琴 → 右端进 EndingA
                ctrl.isFinalBoss = true;
                ctrl.dropItemId = "violin_broken";
                ctrl.dropItemName = "缺琴头的小提琴";
                ctrl.requireItemId = "neck";
                ctrl.synthItemId = "violin";
                ctrl.synthName = "小提琴";
                ctrl.dropLore = new[] {
                    "一把上了些年头的小提琴，琴颈的上端已经折断，暗红色的漆面上留有几道细小的划痕。",
                    "轻轻倾斜琴身，便能听见里面传来纸张摩擦的声音。",
                    "透过音孔，可以看见一张折叠起来的歌剧票根，背面似乎还写着些什么。"
                };
                ctrl.synthLore = new[] {
                    "把琴头接回去的时候，我终于想起自己为什么要把那张票根藏进琴里了。",
                    "小时候，我常在开演前躲在侧幕旁练习，每当拉错一个音，就得从第一个小节重新开始。",
                    "有一晚台下已经坐满了人，衣帽间那个穿红制服的小男孩，替坐在第一排的一位先生送来了这张票根。",
                    "「亲爱的小提琴家，前半段我已经会哼了，今晚我有幸听到后半段吗？」"
                };
                ctrl.dropSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/item_violin_broken.png");
                if (ctrl.dropSprite == null) ctrl.dropSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/prop_string.png");
                if (ctrl.dropSprite == null) ctrl.dropSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/prop_crate.png");
                ctrl.introCam = BuildBossIntroCam(duelist != null ? duelist.transform : boss.transform);
            }
            else
            {
            ctrl.isFinalBoss = false;
            ctrl.nextScene = "Act2_Level";
            ctrl.dropItemId = "roster";
            ctrl.dropItemName = "已故人员身份信息";
            ctrl.requireItemId = "";
            ctrl.synthItemId = "";
            ctrl.synthName = "";
            ctrl.dropLore = new[] {
                "一本由市政厅印发的《市立歌剧院空袭遇难者名册》，纸页已经泛黄，第七页的边角尤其破旧。",
                "「塞西莉亚·霍洛韦，十四岁，歌剧院乐团见习小提琴手。」",
                "我的拇指还遮着后面的几个字母，却已经不由自主地念出了自己的姓。"
            };
            ctrl.introCam = BuildBossIntroCam(duelist != null ? duelist.transform : boss.transform);
            ctrl.dropSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/item_roster.png");
            if (ctrl.dropSprite == null) ctrl.dropSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/prop_string.png");
            if (ctrl.dropSprite == null) ctrl.dropSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/prop_crate.png");
            }
        }


        // ---------------- Timeline：Boss 登场名卡 ----------------
        static void BuildBossIntroTimeline(GameObject card, out PlayableDirector pd)
        {
            const string dir = "Assets/Timelines";
            const string path = "Assets/Timelines/BossIntro.playable";
            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets", "Timelines");

            var timeline = AssetDatabase.LoadAssetAtPath<TimelineAsset>(path);
            TrackAsset track;
            if (timeline == null)
            {
                timeline = ScriptableObject.CreateInstance<TimelineAsset>();
                AssetDatabase.CreateAsset(timeline, path);
                track = timeline.CreateTrack<ActivationTrack>(null, "BossIntroCard");
                var clip = track.CreateDefaultClip();
                clip.start = 0f;
                clip.duration = 2.6;
                timeline.durationMode = TimelineAsset.DurationMode.FixedLength;
                timeline.fixedDuration = 2.8;
                EditorUtility.SetDirty(timeline);
                AssetDatabase.SaveAssets();
            }
            else
            {
                track = timeline.GetRootTrack(0);   // 复用，两个 Boss 场景绑同一份 Timeline
            }

            var dgo = new GameObject("BossIntroDirector");
            pd = dgo.AddComponent<PlayableDirector>();
            pd.playableAsset = timeline;
            pd.playOnAwake = false;
            pd.extrapolationMode = DirectorWrapMode.Hold;
            pd.SetGenericBinding(track, card);
            Debug.Log("[Boss] Timeline 已绑定：BossIntro.playable（ActivationTrack）");
        }

        static CinemachineVirtualCamera BuildBossIntroCam(Transform follow)
        {
            var vGo = new GameObject("CM vcam Boss");
            var vcam = vGo.AddComponent<CinemachineVirtualCamera>();
            vcam.Follow = follow;
            vcam.Priority = 0;                      // 平时不生效，战斗开始临时切过去
            var body = vcam.AddCinemachineComponent<CinemachineTransposer>();
            body.m_BindingMode = CinemachineTransposer.BindingMode.WorldSpace;
            body.m_FollowOffset = new Vector3(0f, 2.5f, -10f);
            body.m_XDamping = 0f; body.m_YDamping = 0f; body.m_ZDamping = 0f;
            vcam.m_Lens.Orthographic = true;
            vcam.m_Lens.OrthographicSize = 4.4f;    // Boss 近景
            return vcam;
        }

        // ---------------- 暂停菜单（和关卡同一套样式）----------------
        static void BuildPauseMenu()
        {
            var canvasGo = new GameObject("PauseCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            canvasGo.AddComponent<UnityEngine.UI.GraphicRaycaster>();

            var panelGo = new GameObject("PausePanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            var rt = panelGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            var dim = panelGo.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.03f, 0.78f);
            var cg = panelGo.AddComponent<CanvasGroup>();

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var titleGo = new GameObject("PauseTitle");
            titleGo.transform.SetParent(panelGo.transform, false);
            var titleRt = titleGo.AddComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 0.72f); titleRt.anchorMax = new Vector2(0.5f, 0.72f);
            titleRt.sizeDelta = new Vector2(800f, 120f);
            var title = titleGo.AddComponent<Text>();
            title.font = font; title.fontSize = 76; title.fontStyle = FontStyle.Bold;
            title.alignment = TextAnchor.MiddleCenter;
            title.color = new Color(0.96f, 0.92f, 0.84f, 1f);
            title.text = "暂 停";
            title.raycastTarget = false;

            Button MakeBtn(string nm, string label, float y)
            {
                var g = new GameObject(nm);
                g.transform.SetParent(panelGo.transform, false);
                var r = g.AddComponent<RectTransform>();
                r.anchorMin = new Vector2(0.5f, y); r.anchorMax = new Vector2(0.5f, y);
                r.sizeDelta = new Vector2(400f, 84f);
                var im = g.AddComponent<Image>();
                var wSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/panel_wood.png");
                if (wSp != null) { im.sprite = wSp; im.type = Image.Type.Sliced; im.color = new Color(0.42f, 0.40f, 0.38f, 0.96f); }
                else im.color = new Color(0.12f, 0.11f, 0.12f, 0.95f);
                var bt = g.AddComponent<Button>();
                var labGo = new GameObject("Label");
                labGo.transform.SetParent(g.transform, false);
                var lr = labGo.AddComponent<RectTransform>();
                lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
                lr.offsetMin = Vector2.zero; lr.offsetMax = Vector2.zero;
                var lt = labGo.AddComponent<Text>();
                lt.font = font; lt.fontSize = 38; lt.fontStyle = FontStyle.Bold;
                lt.alignment = TextAnchor.MiddleCenter;
                lt.color = new Color(0.99f, 0.95f, 0.86f, 1f);
                lt.text = label; lt.raycastTarget = false;
                var shd = labGo.AddComponent<Shadow>();
                shd.effectColor = new Color(0f, 0f, 0f, 0.9f); shd.effectDistance = new Vector2(2f, -2f);
                return bt;
            }

            var btnResume  = MakeBtn("BtnResume",  "继续演出", 0.50f);
            var btnRestart = MakeBtn("BtnRestart", "重新开始", 0.40f);
            var btnMenu    = MakeBtn("BtnToMenu",  "返回主菜单", 0.30f);

            var ctrl = canvasGo.AddComponent<PauseMenu>();
            ctrl.panel = cg;
            ctrl.resumeButton = btnResume;
            ctrl.restartButton = btnRestart;
            ctrl.menuButton = btnMenu;
            ctrl.mainMenuScene = "MainMenu";
            ctrl.levelScene = _final ? "BossArena_Final" : "BossArena";
        }

        static void BuildSfx()
        {
            var go = new GameObject("Sfx");
            var s = go.AddComponent<Sfx>();
            s.whip  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_whip.wav");
            s.hit   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hit.wav");
            s.hurt  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_hurt.wav");
            s.pickup= AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_pickup.wav");
            s.jump  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_jump.wav");
            s.land  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_land.wav");
            s.note  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_note.wav");
            s.step  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_step.wav");
            s.eshot = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_eshot.wav");
            s.edie  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_edie.wav");
            s.clap       = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_clap.wav");
            s.eswing     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_eswing.wav");
            s.epaper     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_epaper.wav");
            s.estomp     = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_estomp.wav");
            s.ebolt      = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_ebolt.wav");
            s.bossphase  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_bossphase.wav");
            s.duelslash  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelslash.wav");
            s.duellunge  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duellunge.wav");
            s.duelspin   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelspin.wav");
            s.duelslam   = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelslam.wav");
            s.duelblock  = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/sfx_duelblock.wav");
        }

        static void AddToBuildSettings()

        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!list.Exists(s => s.path == _scenePath))
            {
                list.Add(new EditorBuildSettingsScene(_scenePath, true));
                EditorBuildSettings.scenes = list.ToArray();
            }
        }
    }
}
