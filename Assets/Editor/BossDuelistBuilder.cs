// ============================================================
//  BossDuelistBuilder.cs —— 刀剑 Boss「首席」（两阶段）
//  Theater → 23. Save Duelist Prefab
//  Theater → 24. Add Duelist to Act1 Level (demo)
// ============================================================
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    public static class BossDuelistBuilder
    {
        const string Dir = "Assets/Art/Characters/Duelist";
        const string PrefabPath = "Assets/Prefabs/BossDuelist.prefab";
        const string ScenePath = "Assets/Scenes/Act1_Level.unity";
        const float Ppu = 220f;      // 1000px / 220 ≈ 4.55 单位高（约玩家 2.5 倍）

        [MenuItem("Theater/23. Save Duelist Prefab", false, 23)]
        public static void SavePrefab()
        {
            Prepare("duelist_p1");
            Prepare("duelist_p2");

            var p1 = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/duelist_p1.png");
            var p2 = AssetDatabase.LoadAssetAtPath<Sprite>($"{Dir}/duelist_p2.png");
            if (p1 == null) { Debug.LogError("[Duelist] 载入不到 duelist_p1.png"); return; }

            var root = new GameObject("BossDuelist");
            var vis = new GameObject("Visual");
            vis.transform.SetParent(root.transform, false);
            var sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = p1;
            sr.sortingOrder = 38;
            sr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/CharacterUnlit.mat");

            var bc = root.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(1.7f, 4.0f);
            bc.offset = new Vector2(0f, 2.0f);

            var rb = root.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            // 一阶段走路帧（视频抽的 10 帧）
            var walkDir = Dir + "/WalkP1";
            var walkAssets = AssetDatabase.FindAssets("t:Texture2D", new[] { walkDir });
            var walkList = new System.Collections.Generic.List<Sprite>();
            foreach (var g in walkAssets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var rel = path.Substring(Dir.Length + 1);
                if (rel.EndsWith(".png")) rel = rel.Substring(0, rel.Length - 4);
                Prepare(rel);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) walkList.Add(sp);
            }
            walkList.Sort((a, b2) => string.Compare(a.name, b2.name));

            // 二阶段走路帧
            var walk2Dir = Dir + "/WalkP2";
            var walk2Assets = AssetDatabase.FindAssets("t:Texture2D", new[] { walk2Dir });
            var walk2List = new System.Collections.Generic.List<Sprite>();
            foreach (var g in walk2Assets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var rel = path.Substring(Dir.Length + 1);
                if (rel.EndsWith(".png")) rel = rel.Substring(0, rel.Length - 4);
                Prepare(rel);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) walk2List.Add(sp);
            }
            walk2List.Sort((a, b2) => string.Compare(a.name, b2.name));

            // 招式帧：突刺 14 帧、格挡 8 帧
            var lungeList = LoadFrames("Attack/Lunge");
            var blockList = LoadFrames("Attack/Block");
            var spinList = LoadFrames("Attack/Spin");
            var slamList = LoadFrames("Attack/Slam");
            var phaseList = LoadFrames("Attack/PhaseTransition");
            var deathList = LoadFrames("Death");
            var p2slashList = LoadFrames("Attack/P2Slash");

            var boss = root.AddComponent<BossDuelist>();
            boss.visual = sr;
            boss.spriteP1 = p1;
            boss.spriteP2 = p2;
            boss.maxHp = 140;
            boss.phase2At = 50;
            boss.walkFramesP1 = walkList.ToArray();
            boss.walkFramesP2 = walk2List.ToArray();
            boss.walkFps = 12f;
            boss.lungeFrames = lungeList.ToArray();
            boss.blockFrames = blockList.ToArray();
            boss.spinFrames = spinList.ToArray();
            boss.spinFps = 12f;
            boss.slamFrames = slamList.ToArray();
            boss.slamFps = 11f;
            boss.phaseFrames = phaseList.ToArray();
            boss.phaseFps = 12f;
            boss.phaseBlendTime = 0.3f;
            boss.deathFrames = deathList.ToArray();
            boss.deathFps = 8f;
            boss.deathHoldTime = 2f;
            boss.p2SlashFrames = p2slashList.ToArray();
            boss.p2SlashFps = 12f;
            boss.p2SlashHitTime = 0.58f;
            boss.p2SlashRecover = 0.35f;
            if (lungeList.Count > 1)
            {
                var combo = new System.Collections.Generic.List<Sprite>();
                for (int r = 0; r < 3; r++) combo.AddRange(lungeList);
                boss.comboFrames = combo.ToArray();
                boss.comboRepLen = lungeList.Count;
                boss.comboHitIdx = Mathf.Min(lungeList.Count - 1, 10);
            }
            boss.atkFps = 16f;
            Debug.Log($"[Duelist] 走路帧 {walkList.Count}/{walk2List.Count}，突刺 {lungeList.Count}，格挡 {blockList.Count}，三连刺 {boss.comboFrames?.Length ?? 0}，旋风斩 {spinList.Count}，插剑 {slamList.Count}，转阶段 {phaseList.Count}，死亡 {deathList.Count}，二阶段斜劈 {p2slashList.Count}");

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[Duelist] 预制体已保存：" + PrefabPath);
        }

        static System.Collections.Generic.List<Sprite> LoadFrames(string relDir)
        {
            var dir = Dir + "/" + relDir;
            var assets = AssetDatabase.FindAssets("t:Texture2D", new[] { dir });
            var list = new System.Collections.Generic.List<Sprite>();
            foreach (var g in assets)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var rel = path.Substring(Dir.Length + 1);
                if (rel.EndsWith(".png")) rel = rel.Substring(0, rel.Length - 4);
                Prepare(rel);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sp != null) list.Add(sp);
            }
            list.Sort((a, b) => string.Compare(a.name, b.name));
            return list;
        }

        static void Prepare(string name)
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
            s.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            ti.SetTextureSettings(s);
            ti.SaveAndReimport();
        }

        [MenuItem("Theater/24. Add Duelist to Act1 Level (demo)", false, 24)]
        public static void AddToLevel()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogError("[Duelist] 预制体缺失"); return; }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            // 先清掉旧的演示实例
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == "BossDuelist_Demo") Object.DestroyImmediate(go);

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = "BossDuelist_Demo";
            inst.transform.position = new Vector3(140f, 2.7f, 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            bool ok = EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Duelist] 场景保存 " + (ok ? "成功" : "失败") + "；(140, 2.7)");
        }
    }
}
