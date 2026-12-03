// ============================================================
//  CharacterRigBuilder.cs —— 主角绑定 + 控制系统一键生成
//  放置：Assets/Editor/CharacterRigBuilder.cs
//  用法：菜单 Theater -> 4. Build Character Rig
//
//  生成内容：
//    Player（Rigidbody2D + BoxCollider2D + PlayerController + RigAnimator）
//      ├ GroundCheck
//      └ Actor_Rig（缩放，翻转用）
//          └ Actor（起伏用）
//              └ Hip → Chest / Skirt / 腿
//    Ground（地面碰撞）
//    Main Camera（跟随）
// ============================================================
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace EmptyChair.EditorTools
{
    public static class CharacterRigBuilder
    {
        static string LayoutPath = "Assets/Art/Characters/Parts/parts_layout.json";
        static string PartDir    = "Assets/Art/Characters/Parts";
        static string SpritePrefix = "character_s0_";
        static string ScenePath  = "Assets/Scenes/CharacterRig.unity";
        const float  PPU        = 100f;
        const float  TargetHeight = 1.8f;

        [Serializable] public class PartRec { public string name; public int x0, y0, x1, y1; }
        [Serializable] public class LayoutRec { public int[] canvas; public PartRec[] parts; }

        [System.Serializable] public class WalkInfo { public int frames; public int w; public int h; public float ppu; public float footPad; }

        static LayoutRec _data;
        static readonly Dictionary<Transform, Vector3> _abs = new Dictionary<Transform, Vector3>();
        static float _cx, _bot;

        static float _ppu = PPU;
        static Vector3 P(float x, float y) => new Vector3((x - _cx) / _ppu, (_bot - y) / _ppu, 0f);
        static Vector2 Center(PartRec p) => new Vector2((p.x0 + p.x1) * 0.5f, (p.y0 + p.y1) * 0.5f);
        static Vector3 TopAnchor(PartRec p)    => P((p.x0 + p.x1) * 0.5f, p.y0);
        static Vector3 BottomAnchor(PartRec p) => P((p.x0 + p.x1) * 0.5f, p.y1);

        static PartRec Get(string n)
        {
            foreach (var p in _data.parts) if (p.name == n) return p;
            Debug.LogWarning("[Rig] 该套件无此部件（纯侧面单臂属正常）: " + n);
            return null;
        }

        [MenuItem("Theater/4. Build FRONT Rig", false, 4)]
        public static void BuildFront()
        {
            LayoutPath = "Assets/Art/Characters/Parts/parts_layout.json";
            PartDir    = "Assets/Art/Characters/Parts";
            SpritePrefix = "character_s0_";
            ScenePath  = "Assets/Scenes/CharacterRig.unity";
            BuildAndSave();
        }

        [MenuItem("Theater/6. Build SIDE Rig", false, 6)]
        public static void BuildSide()
        {
            LayoutPath = "Assets/Art/Characters/SideParts/parts_layout.json";
            PartDir    = "Assets/Art/Characters/SideParts";
            SpritePrefix = "character_side_";
            ScenePath  = "Assets/Scenes/CharacterRigSide.unity";
            BuildAndSave();
        }

        public static void BuildAndSave()
        {
            if (!File.Exists(LayoutPath)) { Debug.LogError("[Rig] 缺少 " + LayoutPath); return; }
            _data = JsonUtility.FromJson<LayoutRec>(File.ReadAllText(LayoutPath));

            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var p in _data.parts)
            {
                minX = Mathf.Min(minX, p.x0); maxX = Mathf.Max(maxX, p.x1);
                minY = Mathf.Min(minY, p.y0); maxY = Mathf.Max(maxY, p.y1);
            }
            _cx = (minX + maxX) * 0.5f;
            _bot = maxY;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------- Player 根 ----------
            var player = new GameObject("Player");
            player.transform.position = new Vector3(960f, 270f, 0f);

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

            // ---------- 视觉根 ----------
            var rig = new GameObject("Actor_Rig");
            rig.transform.SetParent(player.transform, false);
            _ppu = (maxY - minY) / TargetHeight;     // 让 scale=1 时天然就是目标高度
            float s = 1f;
            rig.transform.localScale = Vector3.one;

            var actor = new GameObject("Actor");
            actor.transform.SetParent(rig.transform, false);
            _abs.Clear();
            _abs[actor.transform] = Vector3.zero;

            // ---------- 骨骼 ----------
            var torsoRec = Get("torso");
            var hip = NewBone(actor.transform, "Hip", BottomAnchor(torsoRec));
            AddSprite(hip, torsoRec, 30);

            var headRec = Get("head");
            var chest = NewBone(hip, "Chest", BottomAnchor(headRec));
            AddSprite(chest, headRec, 50);

            Transform shoL = BuildArm(chest, "L");
            Transform shoR = BuildArm(chest, "R");

            var skirtRec = Get("skirt");
            var skirt = NewBone(hip, "Skirt", TopAnchor(skirtRec));
            AddSprite(skirt, skirtRec, 20);

            Transform hipL = BuildLeg(hip, "L");
            Transform hipR = BuildLeg(hip, "R");

            // ---------- 待机整张立绘（A 图，3/4 角度） ----------
            var idleGo = new GameObject("IdleVisual");
            idleGo.transform.SetParent(actor.transform, false);
            var idleSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/character_idle.png");
            if (idleSp != null)
            {
                var isr = idleGo.AddComponent<SpriteRenderer>();
                isr.sprite = idleSp;
                isr.sortingOrder = 25;
                isr.sharedMaterial = UnlitMat();
                float spH = idleSp.rect.height / idleSp.pixelsPerUnit;
                float kk = 1.8f / spH;                       // 统一到 1.8 单位高
                idleGo.transform.localScale = Vector3.one * kk;
                idleGo.transform.localPosition = new Vector3(0f, 0.9f, 0f);  // 脚底对齐原点
            }
            else Debug.LogWarning("[Rig] 未找到 character_idle.png，待机将直接显示骨骼");

            // ---------- 逐帧动画（绿幕视频转出来的序列帧） ----------
            GameObject walkGo = BuildFrameVisual(actor.transform, "Assets/Art/Characters/WalkFrames", "walk_", "walk_info.json", 12f, 25);
            GameObject runGo  = BuildFrameVisual(actor.transform, "Assets/Art/Characters/RunFrames",  "run_",  "run_info.json",  20f, 26);
            if (walkGo == null && runGo == null) Debug.LogWarning("[Rig] 未找到逐帧动画素材");

            // ---------- 控制脚本 ----------
            var pctrl = player.AddComponent<PlayerController>();
            pctrl.groundCheck = gc.transform;
            pctrl.groundMask = ~(1 << 8);

            var anim = player.AddComponent<RigAnimator>();
            anim.pc = pctrl;
            anim.flipRoot = rig.transform;
            anim.bobRoot = actor.transform;
            anim.hip = hip;
            anim.chest = chest;
            anim.head = chest.Find("head");
            anim.skirt = skirt;
            // 两条手臂都接上（纯侧面只有近侧，远侧为空）
            anim.shoulderR = shoR != null ? shoR : shoL;
            anim.shoulderL = shoR != null ? shoL : null;
            anim.elbowR = shoR != null ? shoR.Find("ElbowR") : (shoL != null ? shoL.Find("ElbowL") : null);
            anim.elbowL = (shoR != null && shoL != null) ? shoL.Find("ElbowL") : null;
            anim.hipL = hipL;
            anim.hipR = hipR;
            anim.kneeL = hipL.Find("KneeL");
            anim.kneeR = hipR.Find("KneeR");
            anim.ankleL = anim.kneeL != null ? anim.kneeL.Find("AnkleL") : null;
            anim.ankleR = anim.kneeR != null ? anim.kneeR.Find("AnkleR") : null;

            // ---------- 背幕 ----------
            var bgGo = new GameObject("Backdrop");
            float bgCenter = 272.7f;   // 相机居中高度，下面按实际算
            var bgSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Act1/Backdrop/bg_act1_backstage.png");
            if (bgSp != null)
            {
                var bsr = bgGo.AddComponent<SpriteRenderer>();
                bsr.sprite = bgSp;
                bsr.sortingOrder = -100;

                // 等比缩放到 1920×1080 对应的 19.2×10.8 单位
                float spW = bgSp.rect.width / bgSp.pixelsPerUnit;
                float spH = bgSp.rect.height / bgSp.pixelsPerUnit;
                float k = 19.2f / spW;
                bgGo.transform.localScale = new Vector3(k, k, 1f);

                // 实测：追光在地面的光斑中心，距背幕底 20.9%
                float bgH = spH * k;                       // 10.8
                const float floorFrac = 0.1906f;
                float floorFromBottom = bgH * floorFrac;
                float bottom = 270f - floorFromBottom;
                bgCenter = bottom + bgH * 0.5f;
                bgGo.transform.position = new Vector3(960f, bgCenter, 0f);
                bgGo.AddComponent<BackdropAlign>();
                Debug.Log($"[Rig] 背幕对齐：光斑中心 y=270（距底 {floorFrac:P1}）" +
                          $"，背幕底 {bottom:F2}，中心 {bgCenter:F2}，高 {bgH:F2}");
            }
            else Debug.LogWarning("[Rig] 背幕载入失败");

            // ---------- 地面（只留碰撞，不显示） ----------
            var ground = new GameObject("Ground");
            ground.transform.position = new Vector3(960f, 269.5f, 0f);
            var gbox = ground.AddComponent<BoxCollider2D>();
            gbox.size = new Vector2(60f, 1f);

            // 地面不显示（用背幕画出来的地板），只保留碰撞

            // ---------- 可攀爬的墙 ----------
            var wall = new GameObject("Wall_ClimbTest");
            wall.layer = 8;
            wall.transform.position = new Vector3(968f, 272.5f, 0f);
            var wcol = wall.AddComponent<BoxCollider2D>();
            wcol.size = new Vector2(0.7f, 6f);
            var wsr = wall.AddComponent<SpriteRenderer>();
            var wSp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Platforms/Placeholder/plat_floor_mid.png");
            if (wSp != null)
            {
                wsr.sprite = wSp;
                wsr.drawMode = SpriteDrawMode.Tiled;
                wsr.size = new Vector2(0.7f, 6f);
            }
            wsr.sortingOrder = -5;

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
            cam.transform.position = new Vector3(960f, bgCenter, -10f);
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);

            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player.transform;
            follow.offset = new Vector2(0f, bgCenter - 270f);
            follow.minX = 940f; follow.maxX = 980f;
            follow.minY = bgCenter; follow.maxY = bgCenter;   // 垂直锁定

            // ---------- URP 2D 全局光源（没有它精灵会全黑） ----------
            var lightGo = new GameObject("Global Light 2D");
            var l2d = lightGo.AddComponent<Light2D>();
            l2d.lightType = Light2D.LightType.Global;
            l2d.intensity = 0.9f;
            l2d.color = new Color(1f, 0.97f, 0.92f);

            // ---------- 光斑处的暖光 ----------
            var poolGo = new GameObject("Spot Pool Light");
            var pool = poolGo.AddComponent<Light2D>();
            pool.lightType = Light2D.LightType.Point;
            pool.pointLightInnerRadius = 0.4f;
            pool.pointLightOuterRadius = 3.4f;
            pool.intensity = 0.55f;
            pool.color = new Color(1f, 0.86f, 0.66f);
            poolGo.transform.position = new Vector3(964.58f, 270.4f, 0f);

            // ---------- 后处理：Bloom ----------
            const string profPath = "Assets/Settings/Act1Post.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, profPath);
            }
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.72f);
            bloom.tint.Override(new Color(1f, 0.92f, 0.80f));

            var volGo = new GameObject("Post Volume");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.profile = profile;

            var sw = player.AddComponent<VisualSwitcher>();
            sw.pc = pctrl;
            sw.idleVisual = idleSp != null ? idleGo : null;
            sw.walkAnim = walkGo != null ? walkGo.GetComponent<SpriteFrameAnimator>() : null;
            sw.runAnim  = runGo  != null ? runGo.GetComponent<SpriteFrameAnimator>()  : null;

            // 已有逐帧动画 → 删除废弃的分件骨骼，避免任何情况下露出旧形象
            if ((walkGo != null || runGo != null) && hip != null)
            {
                UnityEngine.Object.DestroyImmediate(hip.gameObject);
                Debug.Log("[Rig] 已有逐帧动画，已移除废弃的分件骨骼");
            }

            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(sc, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Rig] 完成：{ScenePath}  PPU={_ppu:F2}  缩放=1  角色高={TargetHeight} 单位  " +
                      $"（方向键移动 / 空格跳 / Shift 冲刺）");
        }

        static Transform BuildArm(Transform chest, string side)
        {
            var up = Get($"arm_{side}_upper");
            if (up == null) return null;
            var lo = Get($"arm_{side}_lower");
            var sho = NewBone(chest, "Shoulder" + side, TopAnchor(up));
            AddSprite(sho, up, side == "L" ? 3 : 5);
            if (lo != null)
            {
                var elb = NewBone(sho, "Elbow" + side, TopAnchor(lo));
                AddSprite(elb, lo, side == "L" ? 4 : 6);
            }
            return sho;
        }

        static Transform BuildLeg(Transform hip, string side)
        {
            var th = Get($"leg_{side}_thigh");
            var sh = Get($"leg_{side}_shin");
            var ft = Get($"leg_{side}_foot");
            var h = NewBone(hip, "Hip" + side, TopAnchor(th));
            int baseOrder = side == "L" ? 10 : 14;
            AddSprite(h, th, baseOrder);
            var k = NewBone(h, "Knee" + side, TopAnchor(sh));
            AddSprite(k, sh, baseOrder + 1);
            var a = NewBone(k, "Ankle" + side, TopAnchor(ft));
            AddSprite(a, ft, baseOrder + 2);
            return h;
        }

        static Transform NewBone(Transform parent, string name, Vector3 absPos)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            Vector3 pAbs = _abs.TryGetValue(parent, out var pa) ? pa : Vector3.zero;
            g.transform.localPosition = absPos - pAbs;
            _abs[g.transform] = absPos;
            return g.transform;
        }

        static void AddSprite(Transform bone, PartRec rec, int order)
        {
            if (rec == null) return;
            var path = $"{PartDir}/{SpritePrefix}{rec.name}.png";
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) { Debug.LogWarning("[Rig] 载入失败: " + path); return; }

            var go = new GameObject(rec.name);
            go.transform.SetParent(bone, false);
            var c = Center(rec);
            Vector3 bAbs = _abs.TryGetValue(bone, out var ba) ? ba : Vector3.zero;
            go.transform.localPosition = P(c.x, c.y) - bAbs;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            sr.sharedMaterial = UnlitMat();
        }

        static Material _unlit;
        static Material UnlitMat()
        {
            if (_unlit != null) return _unlit;
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _unlit = new Material(sh) { name = "CharacterUnlit" };
            return _unlit;
        }

        /// <summary>加载某个目录下的 frame_XX.png 序列，生成一个逐帧动画对象</summary>
        static GameObject BuildFrameVisual(Transform parent, string folder, string prefix,
                                           string infoFile, float fps, int order)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; i < 60; i++)
            {
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{prefix}{i:00}.png");
                if (sp == null) break;
                list.Add(sp);
            }
            if (list.Count < 2) return null;

            float footPad = 0f;
            var infoPath = $"{folder}/{infoFile}";
            if (File.Exists(infoPath))
            {
                var wi = JsonUtility.FromJson<WalkInfo>(File.ReadAllText(infoPath));
                footPad = wi.footPad;
            }

            var go = new GameObject(folder.Contains("Run") ? "RunVisual" : "WalkVisual");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = list[0];
            sr.sortingOrder = order;
            sr.sharedMaterial = UnlitMat();
            float spH = list[0].rect.height / list[0].pixelsPerUnit;
            float k = 1.8f / spH;
            go.transform.localScale = Vector3.one * k;
            go.transform.localPosition = new Vector3(0f, 0.9f - footPad * k, 0f);
            var fa = go.AddComponent<SpriteFrameAnimator>();
            fa.sr = sr;
            fa.frames = list.ToArray();
            fa.fps = fps;
            Debug.Log($"[Rig] {go.name}: {list.Count} 帧");
            return go;
        }

        static Sprite _sq;
        static Sprite MakeSquare()
        {
            if (_sq != null) return _sq;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            _sq = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            _sq.hideFlags = HideFlags.HideAndDontSave;
            return _sq;
        }
    }
}
