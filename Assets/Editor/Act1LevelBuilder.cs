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

        // 两张背幕各自的光斑距底比例（实测）
        const float Bg1FloorFrac = 0.1906f;
        const float Bg2FloorFrac = 0.2078f;

        const float PPU = 100f;
        const float GROUND_Y = 2.70f;      // 地面顶面（270px）

        [Serializable] public class Zone  { public string id, label; public int x1, x2; }
        [Serializable] public class Plat  { public int x, y, w, h; public string type; }
        [Serializable] public class Layout{ public string name; public int levelWidth, levelHeight, groundY;
                                            public Zone[] zones; public Plat[] platforms; }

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

            // ---------- 背幕：按屏(19.2 单位)铺，宽分区自动补多张 ----------
            var roots = new GameObject("Backdrops").transform;
            float bgCenterY = 2.7f + 5.4f;
            int bgIdx = 0;
            foreach (var z in data.zones)
            {
                int screens = Mathf.Max(1, Mathf.CeilToInt((z.x2 - z.x1) / 1920f));
                for (int sIdx = 0; sIdx < screens; sIdx++)
                {
                    float cx = (z.x1 + (sIdx + 0.5f) * 1920f) / PPU;
                    bool useBg2 = (bgIdx % 2 == 1);
                    bgCenterY = BuildBackdrop(roots, cx, useBg2 ? Bg2 : Bg1,
                                              useBg2 ? Bg2FloorFrac : Bg1FloorFrac,
                                              useBg2 ? "BG2" : "BG1");
                    bgIdx++;
                }
            }
            Debug.Log($"[Level] 背幕共 {bgIdx} 张");

            // ---------- 地面：一条长碰撞体 ----------
            var ground = new GameObject("Ground");
            ground.transform.position = new Vector3(levelW * 0.5f, GROUND_Y - 0.5f, 0f);
            var gc = ground.AddComponent<BoxCollider2D>();
            gc.size = new Vector2(levelW, 1f);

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

            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.offset = new Vector2(0f, bgCenterY - GROUND_Y);
            follow.minX = 9.6f;                     // 第一屏左边界
            follow.maxX = levelW - 9.6f;            // 最后一屏右边界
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
            int areaCount = Mathf.CeilToInt(levelW / 19.2f);
            var atGo = new GameObject("AreaTransition");
            var at = atGo.AddComponent<AreaTransition>();
            at.player = player.transform;
            at.camFollow = follow;
            at.pc = player.GetComponent<PlayerController>();
            at.areaWidth = 19.2f;
            at.areaCount = areaCount;
            at.groundY = GROUND_Y;

            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(sc, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Level] 关卡生成完成：{ScenePath}");
            Debug.Log($"[Level] 分区 {data.zones.Length} 个，平台 {n} 个，关卡宽 {levelW:F1} 单位，共 {Mathf.CeilToInt(levelW / 19.2f)} 屏");
        }

        // ---------------- 辅助 ----------------

        static Sprite _crate, _beam;

        static float BuildBackdrop(Transform parent, float centerX, string path, float floorFrac, string tag)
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
            float k = 19.2f / spW;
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
