// ============================================================
//  MarionetteRigBuilder.cs —— 提线木偶绑定一键生成
//  放置：Assets/Editor/MarionetteRigBuilder.cs
//  用法：Theater → 13. Build Marionette Rig
//
//  生成内容（新场景 Assets/Scenes/MarionetteRig.unity）：
//    Marionette
//      └ Actor（起伏用）
//          └ Hip  ← 腰（躯干底部）
//              ├ torso（精灵）
//              ├ Chest ← 脖子
//              │   ├ head（精灵）
//              │   ├ ShoulderL → arm_L_upper → ElbowL → arm_L_lower
//              │   └ ShoulderR → arm_R_upper → ElbowR → arm_R_lower
//              ├ HipL → leg_L_thigh → KneeL → leg_L_shin
//              └ HipR → leg_R_thigh → KneeR → leg_R_shin
//
//  和主角那套（CharacterRigBuilder）同一思路：部件坐标来自 parts_layout.json，
//  整只木偶在场景里默认 1.8 单位高，和主角一致。
// ============================================================
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace EmptyChair.EditorTools
{
    public static class MarionetteRigBuilder
    {
        const string PartDir = "Assets/Art/Characters/Marionette/Parts";
        const string LayoutPath = PartDir + "/parts_layout.json";
        const string ScenePath = "Assets/Scenes/MarionetteRig.unity";
        const float TargetHeight = 1.8f;

        [Serializable] public class PartRec { public string name; public int x0, y0, x1, y1; public int[] pivot; }
        [Serializable] public class LayoutRec { public int[] canvas; public PartRec[] parts; }

        static LayoutRec _data;
        static readonly Dictionary<Transform, Vector3> _abs = new Dictionary<Transform, Vector3>();
        static float _cx, _bot, _ppu = 100f;
        static Material _unlit;

        static Vector3 P(float x, float y) => new Vector3((x - _cx) / _ppu, (_bot - y) / _ppu, 0f);
        static Vector2 Center(PartRec p) => new Vector2((p.x0 + p.x1) * 0.5f, (p.y0 + p.y1) * 0.5f);
        static Vector3 TopAnchor(PartRec p) => P((p.x0 + p.x1) * 0.5f, p.y0);
        static Vector3 BottomAnchor(PartRec p) => P((p.x0 + p.x1) * 0.5f, p.y1);

        static PartRec Get(string n)
        {
            foreach (var p in _data.parts) if (p.name == n) return p;
            Debug.LogWarning("[MarionetteRig] 缺部件: " + n);
            return null;
        }

        [MenuItem("Theater/13. Build Marionette Rig", false, 13)]
        public static void Build()
        {
            if (!File.Exists(LayoutPath)) { Debug.LogError("[MarionetteRig] 缺少 " + LayoutPath); return; }
            _data = JsonUtility.FromJson<LayoutRec>(File.ReadAllText(LayoutPath));

            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
            foreach (var p in _data.parts)
            {
                minX = Mathf.Min(minX, p.x0); maxX = Mathf.Max(maxX, p.x1);
                minY = Mathf.Min(minY, p.y0); maxY = Mathf.Max(maxY, p.y1);
            }
            _cx = (minX + maxX) * 0.5f;
            _bot = maxY;
            _ppu = (maxY - minY) / TargetHeight;

            // 先确认当前场景的改动不会被丢掉
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            // ---------- 先把 10 张图的 PPU 设成和坐标系一致 ----------
            foreach (var p in _data.parts) PrepareSprite(p.name);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Marionette");
            root.transform.position = Vector3.zero;

            var actor = new GameObject("Actor");
            actor.transform.SetParent(root.transform, false);
            _abs.Clear();
            _abs[actor.transform] = Vector3.zero;

            // ---------- 骨骼 ----------
            var torsoRec = Get("torso");
            var hip = NewBone(actor.transform, "Hip", PivotAbs(torsoRec));
            AddSpriteAtPivot(hip, torsoRec, 30);

            var headRec = Get("head");
            var chest = NewBone(hip, "Chest", PivotAbs(headRec));
            AddSpriteAtPivot(chest, headRec, 50);

            if (Get("arm_F") != null)
            {
                // ---------- 侧身版：6 块（整条手臂 / 整条小腿各一块） ----------
                var armF = Get("arm_F"); var armB = Get("arm_B");
                var legF = Get("leg_F"); var legB = Get("leg_B");

                if (armB != null) AddSpriteAtPivot(NewBone(chest, "ShoulderR", PivotAbs(armB)), armB, 20); // 远侧，画在身后
                if (armF != null) AddSpriteAtPivot(NewBone(chest, "ShoulderL", PivotAbs(armF)), armF, 34); // 近侧

                if (legB != null) AddSpriteAtPivot(NewBone(hip, "HipR", PivotAbs(legB)), legB, 18);        // 远侧腿
                if (legF != null) AddSpriteAtPivot(NewBone(hip, "HipL", PivotAbs(legF)), legF, 32);        // 近侧腿

                Debug.Log("[MarionetteRig] 侧身版：6 块（头/躯干/两臂/两腿），远近侧已按排序分层");
            }
            else
            {
                BuildArm(chest, "L");
                BuildArm(chest, "R");
                BuildLeg(hip, "L");
                BuildLeg(hip, "R");
            }

            // ---------- 相机 ----------
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.2f;
            cam.transform.position = new Vector3(0f, 0.9f, -10f);
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);

            // ---------- URP 2D 全局光（没有它精灵会全黑） ----------
            var lightGo = new GameObject("Global Light 2D");
            var l2d = lightGo.AddComponent<Light2D>();
            l2d.lightType = Light2D.LightType.Global;
            l2d.intensity = 0.95f;
            l2d.color = new Color(1f, 0.97f, 0.92f);

            // ---------- 动画脚本 ----------
            var anim = root.AddComponent<MarionetteAnimator>();
            var ai = root.AddComponent<MarionetteAI>();
            ai.anim = anim;
            anim.debugKeys = false;   // 曾经是 true：编辑器里按 K(远程)/J(近战) 会把木偶打成瘫倒/挥臂

            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[MarionetteRig] 完成：{ScenePath}  高 {TargetHeight} 单位（与主角一致）PPU={_ppu:F1}\n" +
                      "层级：Hip → Chest → head / ShoulderL,R / HipL,R；" +
                      "选中任意关节在 Scene 里转一下，就能看到关节是否对得上。");
        }

        static void BuildArm(Transform chest, string side)
        {
            var up = Get($"arm_{side}_upper");
            if (up == null) return;
            var lo = Get($"arm_{side}_lower");

            var sho = NewBone(chest, "Shoulder" + side, TopAnchor(up));
            AddSprite(sho, up, side == "L" ? 4 : 6);

            if (lo != null)
            {
                var elb = NewBone(sho, "Elbow" + side, TopAnchor(lo));
                AddSprite(elb, lo, side == "L" ? 5 : 7);
            }
        }

        static void BuildLeg(Transform hip, string side)
        {
            var th = Get($"leg_{side}_thigh");
            var sh = Get($"leg_{side}_shin");
            if (th == null || sh == null) return;

            int order = side == "L" ? 12 : 16;
            var h = NewBone(hip, "Hip" + side, TopAnchor(th));
            AddSprite(h, th, order);

            var k = NewBone(h, "Knee" + side, TopAnchor(sh));
            AddSprite(k, sh, order + 1);
        }

        /// <summary>部件的关节位置（画布坐标）——布局文件里量好的 pivot。</summary>
        static Vector3 PivotAbs(PartRec p)
        {
            if (p.pivot == null || p.pivot.Length < 2) return TopAnchor(p);
            return P(p.x0 + p.pivot[0], p.y0 + p.pivot[1]);
        }

        /// <summary>把精灵按 pivot 对齐到骨骼原点（精灵自身轴心是中心）。</summary>
        static void AddSpriteAtPivot(Transform bone, PartRec rec, int order)
        {
            if (rec == null) return;
            var path = $"{PartDir}/marionette_{rec.name}.png";
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) { Debug.LogWarning("[MarionetteRig] 载入失败: " + path); return; }

            var go = new GameObject(rec.name);
            go.transform.SetParent(bone, false);
            float w = rec.x1 - rec.x0 + 1, h = rec.y1 - rec.y0 + 1;
            int px = (rec.pivot != null && rec.pivot.Length >= 2) ? rec.pivot[0] : (int)(w / 2);
            int py = (rec.pivot != null && rec.pivot.Length >= 2) ? rec.pivot[1] : (int)(h / 2);
            go.transform.localPosition = new Vector3((w * 0.5f - px) / _ppu, (py - h * 0.5f) / _ppu, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.sortingOrder = order;
            sr.sharedMaterial = UnlitMat();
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
            var path = $"{PartDir}/marionette_{rec.name}.png";
            var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sp == null) { Debug.LogWarning("[MarionetteRig] 载入失败: " + path); return; }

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

        static void PrepareSprite(string name)
        {
            string path = $"{PartDir}/marionette_{name}.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;

            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (Mathf.Abs(ti.spritePixelsPerUnit - _ppu) > 0.5f) { ti.spritePixelsPerUnit = _ppu; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }    // 400px 源缩到 200px：开 mipmap 反而更稳
            if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            if (settings.spriteMeshType != SpriteMeshType.FullRect) { settings.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(settings); dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }

        const string MatPath = "Assets/Art/Materials/CharacterUnlit.mat";

        static Material UnlitMat()
        {
            if (_unlit != null) return _unlit;
            // 必须用「工程里的材质资源」。运行时 new 出来的 Material 不会被保存，
            // 存成预制体后引用就丢了，渲染成洋红色。
            _unlit = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (_unlit != null) return _unlit;

            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _unlit = new Material(sh) { name = "CharacterUnlit" };
            AssetDatabase.CreateAsset(_unlit, MatPath);
            AssetDatabase.SaveAssets();
            return _unlit;
        }
    }
}









