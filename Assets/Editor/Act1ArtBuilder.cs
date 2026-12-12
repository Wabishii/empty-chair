// ============================================================
//  Act1ArtBuilder.cs —— 把「背幕 + 角色」放到第一幕灰盒上
//  放置：Assets/Editor/Act1ArtBuilder.cs
//  用法：
//    Theater → 7. Add Backdrop + Actor to Act1   在当前场景补美术层
//    Theater → 8. Rebuild ActorRig Prefab        从 CharacterRigSide 重建角色预制体
//    Theater → 9. Build All (Greybox + Art)      整场景重建并保存（推荐）
//  命令行：
//    Unity.exe -projectPath <工程> -batchmode -quit ^
//      -executeMethod EmptyChair.EditorTools.Act1ArtBuilder.BuildAllFromJson
//
//  说明：
//   * 角色不是重新拼的，而是把 CharacterRigSide.unity 里的 Player 存成
//     Assets/Prefabs/ActorRig.prefab 再实例化 —— 骨骼/控制器/动画只有一份，改 rig 场景后
//     点「8. Rebuild ActorRig Prefab」即可同步。
//   * 背幕按一屏（19.2 单位宽）横向平铺 7 块，每块带 BackdropAlign 可微调；
//     每块画面底部 19.06% 处的光斑中心对齐到 JSON 的 groundY，保证脚踩在画出来的地板上。
//   * 灰盒里 Floors 的 SpriteRenderer 会被关掉（碰撞体保留），让背幕画的地板露出来。
// ============================================================
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EmptyChair.EditorTools
{
    public static class Act1ArtBuilder
    {
        public const float PX = 0.01f;                       // 1 像素 = 0.01 世界单位（PPU 100）

        const string RigScenePath = "Assets/Scenes/CharacterRigSide.unity";
        const string PrefabDir    = "Assets/Prefabs";
        const string PrefabPath   = "Assets/Prefabs/ActorRig.prefab";
        const string BgPath       = "Assets/Art/Act1/Backdrop/bg_act1_backstage.png";
        const string CurtainPath  = "Assets/Art/Act1/Backdrop/bg_act1_curtain.png";
        const string PostPath     = "Assets/Settings/Act1Post.asset";
        const string RootName     = "Art_Act1";

        const float ScreenW   = 19.2f;    // 1920 px / 100
        const float ScreenH   = 10.8f;    // 1080 px / 100
        const float FloorFrac = 0.1906f;         // 后台墙：底部到光斑中心的比例（实测）
        const float CurtainFloorFrac = 0.2078f;  // 幕布：同上（实测）
        // F 区（布景正面 / 终幕）用幕布，A–E 区用后台墙；单位是世界坐标
        const float StageFromX = 115.2f;
        const float StageToX   = 134.4f;

        // ---------------- 菜单 ----------------
        [MenuItem("Theater/7. Add Backdrop + Actor to Act1", false, 7)]
        public static void AddArtMenu()
        {
            if (AddArt())
                EditorSceneManager.SaveOpenScenes();
        }

        [MenuItem("Theater/8. Rebuild ActorRig Prefab", false, 8)]
        public static void RebuildPrefabMenu()
        {
            var p = BuildRigPrefab(force: true);
            if (p != null) EditorUtility.DisplayDialog("角色预制体", "已重建：" + PrefabPath, "好");
        }

        [MenuItem("Theater/9. Build All (Greybox + Art)", false, 9)]
        public static void BuildAllMenu() { BuildAllFromJson(); }

        /// <summary>整场景重建：灰盒（米制）→ 美术层 → 存盘。命令行也走这里。</summary>
        public static void BuildAllFromJson()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Act1SceneBuilder.Build();
            if (!AddArt())
            {
                Debug.LogError("[Art] 美术层失败，已放弃保存。");
                return;
            }
            var sc = SceneManager.GetActiveScene();
            bool ok = EditorSceneManager.SaveScene(sc, Act1SceneBuilder.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Art] 全量重建{(ok ? "完成" : "保存失败")}：{Act1SceneBuilder.ScenePath}");
        }

        /// <summary>命令行打开第一幕场景（编辑器留在打开状态，不退出）。</summary>
        public static void OpenAct1Scene()
        {
            var cur = SceneManager.GetActiveScene();
            if (cur.path == Act1SceneBuilder.ScenePath) return;
            if (cur.isDirty && !Application.isBatchMode)
                EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
            EditorSceneManager.OpenScene(Act1SceneBuilder.ScenePath, OpenSceneMode.Single);
        }

        // ---------------- 主体 ----------------
        public static bool AddArt()
        {
            var grey = GameObject.Find("Act1_Greybox");
            if (grey == null)
            {
                Debug.LogError("[Art] 场景里没有 Act1_Greybox，先跑 Theater → 3 生成灰盒。");
                return false;
            }

            var data = ReadLayout();
            if (data == null) return false;

            // 幂等：重复执行先清掉上一版
            foreach (var n in new[] { RootName, "Player_Greybox", "Player" })
            {
                var old = GameObject.Find(n);
                if (old != null) Object.DestroyImmediate(old);
            }

            // 灰盒是按像素坐标搭的（1920×270 这样的数），这里整体缩到世界单位，
            // 否则平台会大 100 倍——角色一出生就被包在地板碰撞体里，被弹飞。
            grey.transform.localScale = Vector3.one * PX;

            float groundY = data.groundY * PX;                 // 2.7
            float levelW  = data.levelWidth * PX;              // 134.4
            float levelH  = data.levelHeight * PX;             // 10.8

            var root = new GameObject(RootName);

            // ---------- 背幕 ----------
            float centerY = AddBackdrops(root.transform, groundY, levelW);

            // ---------- 角色 ----------
            var player = AddActor(root.transform, groundY);

            // ---------- 地面只留碰撞 ----------
            int hidden = HideFloorRenderers(grey);

            // ---------- 相机 ----------
            SetupCamera(centerY, levelW, player);

            // ---------- 灯光 + 后处理 ----------
            AddLights(root.transform);
            AddPostVolume(root.transform);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[Art] 背幕 {(int)Mathf.Ceil(levelW / ScreenW)} 块（底边 y={centerY - ScreenH * 0.5f:F2}，" +
                      $"光斑对齐 groundY={groundY:F2}）/ 角色预制体已实例化 / 隐藏地面方块渲染 {hidden} 个 / " +
                      $"相机 orthoSize={ScreenH * 0.5f:F1}");
            return true;
        }

        // 后台墙（A–E 区）+ 幕布（F 区，布景正面）两层
        static float AddBackdrops(Transform parent, float groundY, float levelW)
        {
            float y1 = AddBackdropLayer(parent, BgPath, groundY, levelW, FloorFrac, -100, "Backdrops",
                                        StageFromX, StageToX, false);
            AddBackdropLayer(parent, CurtainPath, groundY, levelW, CurtainFloorFrac, -90, "Curtains",
                             StageFromX, StageToX, true);
            return y1;
        }

        static float AddBackdropLayer(Transform parent, string path, float groundY, float levelW, float floorFrac,
                                      int order, string groupName, float rangeFrom, float rangeTo, bool onlyInRange)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                Debug.LogWarning("[Art] 载入不到 " + path);
                return groundY + ScreenH * 0.5f;
            }

            float bgW = sprite.rect.width / sprite.pixelsPerUnit;    // 25.6
            float bgH = sprite.rect.height / sprite.pixelsPerUnit;   // 14.4
            float k = ScreenW / bgW;                                 // 0.75 → 19.2 × 10.8
            float scaledH = bgH * k;

            // 光斑中心落在 groundY 上，背幕底边 = groundY - 画面底部到光斑的距离
            float bottom = groundY - scaledH * floorFrac;
            float centerY = bottom + scaledH * 0.5f;

            var g = new GameObject(groupName);
            g.transform.SetParent(parent, false);

            int tiles = Mathf.CeilToInt(levelW / ScreenW);
            for (int i = 0; i < tiles; i++)
            {
                float cx = i * ScreenW + ScreenW * 0.5f;
                bool inStage = cx >= rangeFrom && cx < rangeTo;
                if (inStage != onlyInRange) continue;          // 后台墙跳过 F 区，幕布只铺 F 区

                var go = new GameObject("tile");
                go.transform.SetParent(g.transform, false);
                go.transform.localScale = new Vector3(k, k, 1f);
                go.transform.position = new Vector3(cx, centerY, 0f);
                go.name = $"{groupName}_{i:D2}";

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = order;
                go.AddComponent<BackdropAlign>();
            }
            return centerY;
        }

        static GameObject AddActor(Transform parent, float groundY)
        {
            var prefab = BuildRigPrefab(force: false);
            if (prefab == null) return null;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            player.name = "Player";
            player.transform.position = new Vector3(360f * PX, groundY + 0.02f, 0f);   // 第一幕起点
            return player;
        }

        /// <summary>把 CharacterRigSide.unity 里的 Player 存成预制体（只存一份骨骼/控制器）。</summary>
        static GameObject BuildRigPrefab(bool force)
        {
            if (!force)
            {
                var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
                if (existing != null) return existing;
            }
            if (!File.Exists(RigScenePath))
            {
                Debug.LogError("[Art] 缺少 " + RigScenePath + "，先跑 Theater → 6 生成侧面骨架场景。");
                return null;
            }

            var rigScene = EditorSceneManager.OpenScene(RigScenePath, OpenSceneMode.Additive);
            GameObject player = null;
            foreach (var go in rigScene.GetRootGameObjects())
                if (go.name == "Player") { player = go; break; }

            if (player == null)
            {
                Debug.LogError("[Art] " + RigScenePath + " 里找不到 Player。");
                EditorSceneManager.CloseScene(rigScene, true);
                return null;
            }

            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets", "Prefabs");

            // 场景里的材质是「场景内嵌对象」，存成预制体会丢引用（运行时一片洋红），
            // 所以这里先换成真正的材质资源再存。
            var mat = EnsureUnlitMaterial();
            foreach (var sr in player.GetComponentsInChildren<SpriteRenderer>(true))
                sr.sharedMaterial = mat;

            var prefab = PrefabUtility.SaveAsPrefabAsset(player, PrefabPath);
            EditorSceneManager.CloseScene(rigScene, true);
            AssetDatabase.SaveAssets();
            Debug.Log("[Art] 角色预制体已生成/更新：" + PrefabPath);
            return prefab;
        }

        /// <summary>角色专用材质（URP 2D 无光照）。做成资源，预制体才能正确引用。</summary>
        static Material EnsureUnlitMaterial()
        {
            const string dir  = "Assets/Art/Materials";
            const string path = "Assets/Art/Materials/CharacterUnlit.mat";

            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder("Assets/Art", "Materials");
            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            mat = new Material(sh) { name = "CharacterUnlit" };
            AssetDatabase.CreateAsset(mat, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Art] 新建材质：" + path + "（shader=" + (sh != null ? sh.name : "null") + "）");
            return mat;
        }

        static int HideFloorRenderers(GameObject grey)
        {
            var floors = grey.transform.Find("Floors");
            if (floors == null) return 0;
            int n = 0;
            foreach (Transform t in floors)
            {
                var sr = t.GetComponent<SpriteRenderer>();
                if (sr != null && sr.enabled) { sr.enabled = false; n++; }
            }
            return n;
        }

        static void SetupCamera(float centerY, float levelW, GameObject player)
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
                Debug.Log("[Art] 场景没有主相机，已自动创建。");
            }

            cam.orthographic = true;
            cam.orthographicSize = ScreenH * 0.5f;                 // 5.4
            cam.backgroundColor = new Color(0.04f, 0.045f, 0.06f);
            float startX = ScreenW * 0.5f;
            cam.transform.position = new Vector3(startX, centerY, -10f);

            var follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            follow.target = player != null ? player.transform : null;
            follow.offset = Vector2.zero;
            follow.smooth = 6f;
            follow.minX = startX;
            follow.maxX = Mathf.Max(startX, levelW - startX);
            follow.minY = centerY;                                 // 垂直锁定
            follow.maxY = centerY;
        }

        static void AddLights(Transform parent)
        {
            var g = new GameObject("Lights");
            g.transform.SetParent(parent, false);

            if (Object.FindObjectOfType<Light2D>() == null)
            {
                var go = new GameObject("Global Light 2D");
                go.transform.SetParent(g.transform, false);
                var l = go.AddComponent<Light2D>();
                l.lightType = Light2D.LightType.Global;
                l.intensity = 0.92f;
                l.color = new Color(1f, 0.97f, 0.92f);
            }
        }

        static void AddPostVolume(Transform parent)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostPath);
            }
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.70f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.82f));
            EditorUtility.SetDirty(profile);

            var go = new GameObject("Post Volume");
            go.transform.SetParent(parent, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 1f;
            vol.profile = profile;
        }

        // ---------------- JSON ----------------
        static LevelData ReadLayout()
        {
            const string path = "Assets/Design/act1_layout.json";
            if (!File.Exists(path)) { Debug.LogError("[Art] 找不到 " + path); return null; }
            var data = JsonUtility.FromJson<LevelData>(File.ReadAllText(path));
            if (data == null) { Debug.LogError("[Art] act1_layout.json 解析失败。"); return null; }
            return data;
        }
    }
}




