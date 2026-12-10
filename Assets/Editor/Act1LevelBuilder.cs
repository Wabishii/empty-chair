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
        const string Bg1        = "Assets/Art/Act1/Backdrop/bg_act1_backstage.png";
        const string Bg2        = "Assets/Art/Act1/Backdrop/bg_act1_curtain.png";
        const string Bg3        = "Assets/Art/Act1/Backdrop/bg_act1_corridor.png";
        const string Bg4        = "Assets/Art/Act1/Backdrop/bg_act1_collapse.png";
        const string Bg5        = "Assets/Art/Act1/Backdrop/bg_act1_rigging.png";
        const string Bg6        = "Assets/Art/Act1/Backdrop/bg_act1_proproom.png";

        // 一个「房间」= 一张 21:9 背景 = 25.2 单位宽（相机 19.2，可在房间内平移 6 单位）
        public const float RoomW = 25.2f;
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

            // ---------- 平台：按类型用木箱拼 ----------
            var proots = new GameObject("Platforms").transform;
            int n = 0;
            foreach (var p in data.platforms)
            {
                if (p.type == "floor") continue;      // 地板已用长碰撞体
                BuildPlatform(proots, p);
                n++;
            }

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

            if (cam.GetComponent<CameraShake>() == null) cam.gameObject.AddComponent<CameraShake>();

            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.offset = new Vector2(0f, bgCenterY - GROUND_Y);
            follow.minX = RoomW * 0.5f - 3f;        // 房间内可平移 ±3
            follow.maxX = RoomW * 0.5f + 3f;
            follow.minY = bgCenterY; follow.maxY = bgCenterY;   // 垂直锁定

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

            // ---------- 敌人：按布局放置（只放有素材的纸人观众） ----------
            var enemyRoot = new GameObject("Enemies").transform;
            int enemyCount = 0;
            if (data.enemies != null)
            {
                foreach (var e in data.enemies)
                {
                    if (e.type != "paper_audience") continue;   // marionette 暂无素材
                    float ex = e.x / PPU;
                    float ey = e.y / PPU;
                    // 贴近地面的吸附到地面，高处的保持原高度
                    ey = (ey > GROUND_Y + 1f) ? ey - 0.2f : GROUND_Y;
                    BuildEnemy(enemyRoot, ex, ey, -1);
                    enemyCount++;
                }
            }
            Debug.Log($"[Level] 敌人 {enemyCount} 个（布局里共 {(data.enemies == null ? 0 : data.enemies.Length)}）");

            // ---------- 隐藏区域：舞台下方（独立一屏，x=200） ----------
            const float HiddenX = 200f;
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
            var exitVis = new GameObject("ExitGlow");
            exitVis.transform.SetParent(exitGo.transform, false);
            var exitSr = exitVis.AddComponent<SpriteRenderer>();
            var sq = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Platforms/Placeholder/plat_beam_mid.png");
            if (sq != null) { exitSr.sprite = sq; exitSr.drawMode = SpriteDrawMode.Sliced; exitSr.size = new Vector2(0.5f, 3f); }
            exitSr.sortingOrder = 5;
            Debug.Log($"[Level] 隐藏区域 x {HiddenX}~{HiddenX + 19.2f}，出口在 x={HiddenX + 18.4f}");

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
            int heartCount = hurt != null ? hurt.maxHp : 5;

            var hearts = new Image[heartCount];
            for (int i = 0; i < heartCount; i++)
            {
                var hGo = new GameObject("Heart" + i);
                hGo.transform.SetParent(hpCanvasGo.transform, false);
                var hRt = hGo.AddComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0f, 1f);
                hRt.anchorMax = new Vector2(0f, 1f);
                hRt.pivot = new Vector2(0f, 1f);
                hRt.sizeDelta = new Vector2(44f, 53f);
                hRt.anchoredPosition = new Vector2(24f + i * 50f, -22f);
                var hImg = hGo.AddComponent<Image>();
                hImg.sprite = hpFull;
                hImg.color = Color.white;
                hImg.raycastTarget = false;
                hearts[i] = hImg;
            }

            var hui = hpCanvasGo.AddComponent<HealthUI>();
            hui.player = hurt;
            hui.hearts = hearts;
            hui.fullSprite = hpFull;
            hui.emptySprite = hpEmpty;
            Debug.Log($"[Level] 血量 UI：{heartCount} 颗心");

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
            panelRt.anchorMax = new Vector2(0.92f, 0.30f);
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
            titleTxt.fontSize = 30;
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
            bodyTxt.fontSize = 22;
            bodyTxt.color = new Color(0.98f, 0.95f, 0.90f);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.text = "";

            var lore = loreCanvasGo.AddComponent<LorePopup>();
            lore.group = cg;
            lore.titleText = titleTxt;
            lore.bodyText = bodyTxt;

            // ---------- 隐藏区里的可拾取物品 ----------
            var itemGo = new GameObject("Item_BrokenString");
            itemGo.transform.SetParent(hiddenRoot, false);
            itemGo.transform.position = new Vector3(HiddenX + 9.0f, GROUND_Y + 1.1f, 0f);
            var itemCol = itemGo.AddComponent<BoxCollider2D>();
            itemCol.isTrigger = true;
            itemCol.size = new Vector2(1.6f, 2.4f);

            var itemVis = new GameObject("Visual");
            itemVis.transform.SetParent(itemGo.transform, false);
            var itemSr = itemVis.AddComponent<SpriteRenderer>();
            var itemSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/prop_string.png");
            if (itemSp != null) itemSr.sprite = itemSp;
            itemSr.color = Color.white;
            itemSr.sortingOrder = 8;
            itemVis.transform.localScale = Vector3.one * 0.82f;

            var pickup = itemGo.AddComponent<ItemPickup>();
            pickup.itemId = "broken_string";
            pickup.itemName = "断裂的琴弦";
            pickup.popup = lore;
            pickup.visual = itemVis.transform;
            pickup.lore = new string[] {
                "一截断掉的琴弦，缠在生锈的弦轴上，还连着半张烧焦的节目单。",
                "节目单上印着：「第八十七场 · 主角：空」",
                "后面的名字被人用指甲刮掉了，刮痕很深。"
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
            he.targetArea = 5;
            he.standY = GROUND_Y;

            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(sc, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Level] 关卡生成完成：{ScenePath}");
            Debug.Log($"[Level] 分区 {data.zones.Length} 个，平台 {n} 个，关卡宽 {levelW:F1} 单位，共 {Mathf.CeilToInt(levelW / RoomW)} 房间");
        }

        // ---------------- 辅助 ----------------

        static Sprite _crate, _beam;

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

        static void BuildPlatform(Transform parent, Plat p)
        {
            float topY   = p.y / PPU;
            float width  = p.w / PPU;
            float height = Mathf.Max(0.25f, p.h / PPU);
            float centerX = (p.x + p.w * 0.5f) / PPU;

            var root = new GameObject($"{p.type}_{p.x}");
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(centerX, topY - height * 0.5f, 0f);

            var bc = root.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(width, height);

            // 长条类平台用横梁，其余用木箱平铺
            bool longType = p.type == "beam" || p.type == "board" || p.type == "porch";

            if (longType && _beam != null)
            {
                var go = new GameObject("beam");
                go.transform.SetParent(root.transform, false);
                float bw = _beam.rect.width / _beam.pixelsPerUnit;
                float bh = _beam.rect.height / _beam.pixelsPerUnit;
                go.transform.localScale = new Vector3(width / bw, height / bh, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _beam;
                sr.sortingOrder = 10;
                return;
            }

            float crW = _crate.rect.width / _crate.pixelsPerUnit;
            int count = Mathf.Max(1, Mathf.RoundToInt(width / crW));
            float tileW = width / count;
            float sx = tileW / crW;
            float sy = height / (_crate.rect.height / _crate.pixelsPerUnit);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("c" + i);
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(-width * 0.5f + tileW * (i + 0.5f), 0f, 0f);
                go.transform.localScale = new Vector3(sx, sy, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _crate;
                sr.sortingOrder = 10;
            }
        }

        static GameObject BuildPlayer(Vector3 pos)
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

            var pc = player.AddComponent<PlayerController>();
            pc.groundCheck = gc.transform;
            pc.groundMask = ~((1 << 8) | (1 << 9));

            if (player.GetComponent<PlayerHurt>() == null)
                player.AddComponent<PlayerHurt>();

            var atk = player.AddComponent<PlayerAttack>();
            atk.pc = pc;
            atk.whipSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Props/fx_whip.png");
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

            return player;
        }

        static Material _unlit;
        static Material Unlit()
        {
            if (_unlit != null) return _unlit;
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _unlit = new Material(sh) { name = "CharacterUnlit" };
            return _unlit;
        }

        static GameObject BuildFrameVisual(Transform parent, string folder, string prefix,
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
