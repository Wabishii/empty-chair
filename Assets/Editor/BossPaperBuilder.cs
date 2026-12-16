// ============================================================
//  BossPaperBuilder.cs —— Boss 纸偶：导入设置 + 预制体 + 放进场景
//  Theater → 20. Save Boss Prefab
//  Theater → 21. Add Boss to Act1 (demo)
// ============================================================
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    public static class BossPaperBuilder
    {
        const string Dir = "Assets/Art/Characters/Boss";
        const string PrefabPath = "Assets/Prefabs/BossPaper.prefab";
        const float Ppu = 150f;      // 1200px / 150 = 8 单位高

        [MenuItem("Theater/20. Save Boss Prefab", false, 20)]
        public static void SavePrefab()
        {
            Prepare("boss_p1"); Prepare("boss_p2"); Prepare("boss_p3"); PrepareArm("boss_p1_arm", new Vector2(0.4717f, 0.75f), 530f);
            PrepareArm("boss_p3_arm", new Vector2(0.3115f, 0.6875f), 305f);

            var p1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/boss_p1.png");
            var p2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/boss_p2.png");
            var p3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/boss_p3.png");
            if (p1 == null) { Debug.LogError("[Boss] 载入不到 boss_p1.png"); return; }

            var root = new GameObject("BossPaper");
            var vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = p1;
            sr.sortingOrder = 40;
            sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/CharacterUnlit.mat");

            var bc = root.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(2.4f, 7.6f);
            bc.offset = new Vector2(0f, 3.8f);

            var armSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/boss_p1_arm.png");
            SpriteRenderer armSr = null;
            if (armSprite != null)
            {
                var arm = new GameObject("Arm");
                arm.transform.SetParent(vis.transform, false);
                armSr = arm.AddComponent<SpriteRenderer>();
                armSr.sprite = armSprite;
                armSr.sortingOrder = 41;
                armSr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/CharacterUnlit.mat");
                // 画布 530×1200、PPU 150 → 3.533×8 单位；pivot 在肩 (0.4717, 0.75)
                float wu = 530f / Ppu, hu = 1200f / Ppu;
                arm.transform.localPosition = new Vector3((0.5f - 0.4717f) * wu, 0.75f * hu, 0f);
            }

            var boss = root.AddComponent<BossPaper>();
            boss.visual = sr;
            boss.spriteP1 = p1;
            boss.spriteP2 = p2;
            boss.spriteP3 = p3;
            boss.armVisual = armSr;
            boss.armP1 = armSprite;
            var armSprite3 = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/boss_p3_arm.png");
            boss.armP3 = armSprite3;
            boss.armP2 = armSprite;          // 二阶段的手臂和第一阶段完全相同，直接复用
            boss.armOffsetP2 = new Vector3((0.5f - 0.4717f) * (530f / Ppu), 0.75f * (1200f / Ppu), 0f);
            boss.armOffsetP1 = new Vector3((0.5f - 0.4717f) * (530f / Ppu), 0.75f * (1200f / Ppu), 0f);
            boss.armOffsetP3 = new Vector3((0.5f - 0.3115f) * (305f / Ppu), 0.6875f * (1200f / Ppu), 0f);

            // 踩踏帧动画（视频抽的 12 帧）
            var kickDir = "Assets/Art/Characters/Boss/Kick";
            var kickAssets = AssetDatabase.FindAssets("t:Texture2D", new[] { kickDir });
            var kickList = new System.Collections.Generic.List<Sprite>();
            foreach (var g in kickAssets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) kickList.Add(sp);
            }
            kickList.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.scrapSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Characters/PaperAudience/paper_note.png");
            boss.scrapCount = 6;
            boss.scrapSpeed = 6f;
            boss.paperBurst = true;
            boss.lampBlink = true;

            boss.kickFrames = kickList.ToArray();
            boss.kickFps = 16f;
            boss.kickHitFrame = 5;
            Debug.Log($"[Boss] 踩踏帧：{kickList.Count} 张");

            var swingDir = "Assets/Art/Characters/Boss/Swing";
            var swingAssets = AssetDatabase.FindAssets("t:Texture2D", new[] { swingDir });
            var swingList = new System.Collections.Generic.List<Sprite>();
            foreach (var g in swingAssets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) swingList.Add(sp);
            }
            swingList.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.swingFrames = swingList.ToArray();
            boss.swingFps = 16f;
            boss.swingHitFrame = Mathf.Min(5, Mathf.Max(1, swingList.Count - 1));
            if (swingList.Count > 0) Debug.Log($"[Boss] 挥臂帧：{swingList.Count} 张");

            // 二阶段：提线（双臂上举）
            var p2Dir = "Assets/Art/Characters/Boss/SwingP2";
            var p2Assets = AssetDatabase.FindAssets("t:Texture2D", new[] { p2Dir });
            var p2List = new System.Collections.Generic.List<Sprite>();
            foreach (var g in p2Assets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) p2List.Add(sp);
            }
            p2List.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.tetherFrames = p2List.ToArray();       // SwingP2/ = 提线（每 3 次一次）
            if (p2List.Count > 0) Debug.Log($"[Boss] 二阶段提线帧：{p2List.Count} 张");

            // 二阶段普通攻击（新视频帧）
            var p2nDir = "Assets/Art/Characters/Boss/SwingP2Normal";
            var p2nAssets = AssetDatabase.FindAssets("t:Texture2D", new[] { p2nDir });
            var p2nList = new System.Collections.Generic.List<Sprite>();
            foreach (var g in p2nAssets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) p2nList.Add(sp);
            }
            p2nList.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.swingFramesP2 = p2nList.ToArray();
            if (p2nList.Count > 0) Debug.Log($"[Boss] 二阶段普攻帧：{p2nList.Count} 张");

            // 三阶段：骨架手臂挥击
            var p3Dir = "Assets/Art/Characters/Boss/SwingP3";
            var p3Assets = AssetDatabase.FindAssets("t:Texture2D", new[] { p3Dir });
            var p3List = new System.Collections.Generic.List<Sprite>();
            foreach (var g in p3Assets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) p3List.Add(sp);
            }
            p3List.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.swingFramesP3 = p3List.ToArray();
            if (p3List.Count > 0) Debug.Log($"[Boss] 三阶段挥击帧：{p3List.Count} 张");

            // 三阶段：熄灯时的蓄力动作
            var lpDir = "Assets/Art/Characters/Boss/LampP3";
            var lpAssets = AssetDatabase.FindAssets("t:Texture2D", new[] { lpDir });
            var lpList = new System.Collections.Generic.List<Sprite>();
            foreach (var g in lpAssets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) lpList.Add(sp);
            }
            lpList.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.lampFramesP3 = lpList.ToArray();
            if (lpList.Count > 0) Debug.Log($"[Boss] 三阶段蓄力帧：{lpList.Count} 张");

            // 走路帧（一阶段）
            var wkDir = "Assets/Art/Characters/Boss/WalkP1";
            var wkAssets = AssetDatabase.FindAssets("t:Texture2D", new[] { wkDir });
            var wkList = new System.Collections.Generic.List<Sprite>();
            foreach (var g in wkAssets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) wkList.Add(sp);
            }
            wkList.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.walkFrames = wkList.ToArray();
            boss.walkFps = 12f;
            Debug.Log($"[Boss] 一阶段走路帧：{wkList.Count} 张");

            var wk2Dir = "Assets/Art/Characters/Boss/WalkP2";
            var wk2Assets = AssetDatabase.FindAssets("t:Texture2D", new[] { wk2Dir });
            var wk2List = new System.Collections.Generic.List<Sprite>();
            foreach (var g in wk2Assets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) wk2List.Add(sp);
            }
            wk2List.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.walkFramesP2 = wk2List.ToArray();
            if (wk2List.Count > 0) Debug.Log($"[Boss] 二阶段走路帧：{wk2List.Count} 张");

            var wk3Dir = "Assets/Art/Characters/Boss/WalkP3";
            var wk3Assets = AssetDatabase.FindAssets("t:Texture2D", new[] { wk3Dir });
            var wk3List = new System.Collections.Generic.List<Sprite>();
            foreach (var g in wk3Assets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                PrepareFrame(path);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) wk3List.Add(sp);
            }
            wk3List.Sort((a, b2) => string.Compare(a.name, b2.name));
            boss.walkFramesP3 = wk3List.ToArray();
            if (wk3List.Count > 0) Debug.Log($"[Boss] 三阶段走路帧：{wk3List.Count} 张");

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.Refresh();
            Debug.Log("[Boss] 预制体已保存：" + PrefabPath);
        }

        [MenuItem("Theater/21. Add Boss to Act1 (demo)", false, 21)]
        public static void AddToAct1()
        {
            SavePrefab();
            EditorSceneManager.OpenScene("Assets/Scenes/Act1_EmptyChair.unity", OpenSceneMode.Single);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogError("[Boss] 预制体不存在"); return; }

            var old = GameObject.Find("BossPaper_Demo");
            if (old != null) Object.DestroyImmediate(old);

            var pc = Object.FindObjectOfType<PlayerController>();
            float x = pc != null ? pc.transform.position.x + 12f : 12f;
            float y = pc != null ? pc.transform.position.y : 2.7f;   // 和玩家站在同一层地面

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "BossPaper_Demo";
            go.transform.position = new Vector3(x, y, 0f);

            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            bool ok = EditorSceneManager.SaveScene(scene, "Assets/Scenes/Act1_EmptyChair.unity");
            Debug.Log("[Boss] 场景保存 " + (ok ? "成功" : "失败"));
            Debug.Log($"[Boss] 已放进第一幕：{go.transform.position}");
        }

        static void PrepareArm(string name, Vector2 pivot, float canvasW)
        {
            string path = $"{Dir}/{name}.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = Ppu;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = true;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;   // 肩关节在画布里的位置
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }

        static void PrepareFrame(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f;          // 800px 画布 = 8 单位
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = true;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteAlignment = (int)SpriteAlignment.Custom;
            s.spritePivot = new Vector2(0.5f, 0.029f);   // 脚底对齐
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }

        static void Prepare(string name)
        {
            string path = $"{Dir}/{name}.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (ti.textureType != TextureImporterType.Sprite) { ti.textureType = TextureImporterType.Sprite; dirty = true; }
            if (ti.spriteImportMode != SpriteImportMode.Single) { ti.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (Mathf.Abs(ti.spritePixelsPerUnit - Ppu) > 0.5f) { ti.spritePixelsPerUnit = Ppu; dirty = true; }
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }

            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            if (s.spriteMeshType != SpriteMeshType.FullRect) { s.spriteMeshType = SpriteMeshType.FullRect; dirty = true; }
            if (s.spriteAlignment != (int)SpriteAlignment.BottomCenter) { s.spriteAlignment = (int)SpriteAlignment.BottomCenter; dirty = true; }
            ti.SetTextureSettings(s);
            if (dirty) ti.SaveAndReimport();
        }
    }
}















