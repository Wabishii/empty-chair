// ============================================================
//  Act1SceneBuilder.cs —— 《空椅子》第一幕灰盒一键生成器
//  放置位置：Assets/Editor/Act1SceneBuilder.cs
//  JSON 路径：Assets/Design/act1_layout.json
//  使用：顶部菜单 Theater -> 1. Build Act1 Greybox
//        Theater -> 3. Build + Save   直接存成 Assets/Scenes/Act1_EmptyChair.unity
//  说明：只生成灰盒（方块 + 碰撞），不依赖任何美术资源。
//        参数（角度 / 范围 / 类型）写进物体名，方便后续替换成正式脚本。
// ============================================================
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    [System.Serializable] public class ZoneData     { public string id; public string label; public int x1; public int x2; public string color; }
    [System.Serializable] public class PlatformData { public int x; public int y; public int w; public int h; public string type; }
    [System.Serializable] public class EnemyData    { public int x; public int y; public string type; }
    [System.Serializable] public class ItemData     { public int x; public int y; public string id; }
    [System.Serializable] public class TriggerData  { public int x; public int y; public int w; public int h; public string id; public string kind; }
    [System.Serializable] public class LightData    { public int x; public int y; public float angle; public float range; public string id; }

    [System.Serializable]
    public class LevelData
    {
        public string name;
        public int levelWidth;
        public int levelHeight;
        public int groundY;
        public ZoneData[] zones;
        public PlatformData[] platforms;
        public EnemyData[] enemies;
        public ItemData[] items;
        public TriggerData[] triggers;
        public LightData[] lights;
    }

    public static class Act1SceneBuilder
    {
        public  const string JsonAssetPath = "Assets/Design/act1_layout.json";
        public  const string ScenePath     = "Assets/Scenes/Act1_EmptyChair.unity";
        const string RootName      = "Act1_Greybox";

        static readonly Color C_Floor    = new Color(0.20f, 0.25f, 0.30f);
        static readonly Color C_FloorTop = new Color(0.42f, 0.50f, 0.58f);
        static readonly Color C_Wood     = new Color(0.54f, 0.42f, 0.27f);
        static readonly Color C_WoodTop  = new Color(0.76f, 0.62f, 0.43f);
        static readonly Color C_Enemy    = new Color(0.85f, 0.29f, 0.29f);
        static readonly Color C_Item     = new Color(0.91f, 0.76f, 0.35f);
        static readonly Color C_Trigger  = new Color(0.31f, 0.82f, 0.77f, 0.18f);
        static readonly Color C_Player   = new Color(0.93f, 0.95f, 1.00f);

        static Sprite   _square;
        static Material _unlitMat;

        static Sprite Square()
        {
            if (_square != null) return _square;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            _square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            _square.hideFlags = HideFlags.HideAndDontSave;
            return _square;
        }

        // 灰盒强制使用不受光照影响的材质，避免 URP 2D 下没有光源时一片全黑
        static Material UnlitMat()
        {
            if (_unlitMat != null) return _unlitMat;
            _unlitMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            return _unlitMat;
        }

        // ---------------- 菜单 ----------------
        [MenuItem("Theater/1. Build Act1 Greybox", false, 1)]
        public static void BuildMenu() { Build(); }

        [MenuItem("Theater/2. Clear Act1 Greybox", false, 2)]
        public static void ClearMenu()
        {
            if (Application.isBatchMode || EditorUtility.DisplayDialog("清除灰盒", "删除场景中的 " + RootName + " ？", "删除", "取消"))
                ClearSilent();
        }

        [MenuItem("Theater/3. Build + Save Act1 Scene", false, 3)]
        public static void BuildAndSaveDefault() { BuildAndSave(true); }

        // 供命令行调用：Unity.exe -executeMethod EmptyChair.EditorTools.Act1SceneBuilder.BuildAndSaveDefault
        static void BuildAndSave(bool newScene)
        {
            if (newScene)
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Build();

            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool ok = EditorSceneManager.SaveScene(sc, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"[Act1] 场景保存 {(ok ? "成功" : "失败")}：{ScenePath}");
        }

        // ---------------- 主体 ----------------
        public static void Build()
        {
            if (!File.Exists(JsonAssetPath))
            {
                const string msg = "找不到 Assets/Design/act1_layout.json";
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("找不到关卡数据", msg, "好");
                Debug.LogError("[Act1] " + msg);
                return;
            }

            LevelData data = JsonUtility.FromJson<LevelData>(File.ReadAllText(JsonAssetPath));
            if (data == null || data.platforms == null)
            {
                Debug.LogError("[Act1] JSON 解析失败，请检查 act1_layout.json 格式。");
                return;
            }

            ClearSilent();

            var root = new GameObject(RootName);
            var gFloors   = NewGroup(root, "Floors");
            var gPlatform = NewGroup(root, "Platforms");
            var gEnemies  = NewGroup(root, "Enemies");
            var gItems    = NewGroup(root, "Items");
            var gTriggers = NewGroup(root, "Triggers");
            var gLights   = NewGroup(root, "Lights");
            var gActors   = NewGroup(root, "Actors");

            // ---------- 平台 ----------
            foreach (var p in data.platforms)
            {
                bool isFloor = p.type == "floor";
                var parent = isFloor ? gFloors.transform : gPlatform.transform;

                MakeBlock(parent, $"{p.type}_{p.x}_{p.y}", p.x, p.y, p.w, p.h,
                          isFloor ? C_Floor : C_Wood, isFloor ? 0 : 1, true);

                float edgeH = Mathf.Max(4f, p.h * 0.10f);
                MakeBlock(parent, $"{p.type}_{p.x}_{p.y}_top", p.x, p.y + p.h - edgeH, p.w, edgeH,
                          isFloor ? C_FloorTop : C_WoodTop, 2, false);
            }

            // ---------- 敌人占位 ----------
            if (data.enemies != null)
                foreach (var e in data.enemies)
                    MakeBlock(gEnemies.transform, $"ENEMY_{e.type}_{e.x}", e.x - 30f, e.y, 60f, 130f,
                              C_Enemy, 5, false);

            // ---------- 饰品占位 ----------
            if (data.items != null)
                foreach (var it in data.items)
                    MakeBlock(gItems.transform, $"ITEM_{it.id}", it.x - 26f, it.y - 26f, 52f, 52f,
                              C_Item, 6, false);

            // ---------- 触发器 ----------
            if (data.triggers != null)
                foreach (var t in data.triggers)
                {
                    var go = MakeBlock(gTriggers.transform, $"TRIG_{t.id}[{t.kind}]",
                                       t.x, t.y, t.w, t.h, C_Trigger, 4, false);
                    var box = go.AddComponent<BoxCollider2D>();
                    box.isTrigger = true;
                    box.size = Vector2.one;
                }

            // ---------- 追光占位（正式版换成 URP Light2D） ----------
            if (data.lights != null)
                foreach (var L in data.lights)
                {
                    var go = new GameObject($"LIGHT_{L.id}[angle={L.angle},range={L.range}]");
                    go.transform.SetParent(gLights.transform, false);
                    go.transform.position = new Vector3(L.x, L.y, 0f);
                }

            // ---------- 玩家占位 ----------
            var player = new GameObject("Player_Greybox");
            player.transform.SetParent(gActors.transform, false);
            player.transform.position = new Vector3(360f, data.groundY + 90f, 0f);
            player.transform.localScale = new Vector3(72f, 180f, 1f);   // 主角 72×180 px
            player.tag = "Player";

            var pSr = player.AddComponent<SpriteRenderer>();
            pSr.sprite = Square();
            pSr.color = C_Player;
            pSr.sortingOrder = 10;
            if (UnlitMat() != null) pSr.sharedMaterial = UnlitMat();

            var pRb = player.AddComponent<Rigidbody2D>();
            pRb.gravityScale = 3f;
            pRb.freezeRotation = true;

            var pCol = player.AddComponent<BoxCollider2D>();
            pCol.size = Vector2.one;

            // ---------- 相机 ----------
            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
                Debug.Log("[Act1] 场景没有主相机，已自动创建。");
            }
            cam.orthographic = true;
            cam.orthographicSize = data.levelHeight * 0.5f + 60f;
            cam.transform.position = new Vector3(960f, data.levelHeight * 0.5f, -10f);
            cam.backgroundColor = new Color(0.05f, 0.06f, 0.08f);

            Selection.activeGameObject = root;
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!string.IsNullOrEmpty(active.path)) EditorSceneManager.MarkSceneDirty(active);

            Debug.Log($"[Act1] 灰盒生成完毕：平台 {data.platforms.Length} / 敌人 {(data.enemies?.Length ?? 0)} / " +
                      $"饰品 {(data.items?.Length ?? 0)} / 触发器 {(data.triggers?.Length ?? 0)} / " +
                      $"灯光 {(data.lights?.Length ?? 0)}。");
        }

        static void ClearSilent()
        {
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
        }

        static Transform NewGroup(GameObject root, string name)
        {
            var g = new GameObject(name);
            g.transform.SetParent(root.transform, false);
            return g.transform;
        }

        static GameObject MakeBlock(Transform parent, string name, float x, float y, float w, float h,
                                    Color color, int order, bool withCollider)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x + w * 0.5f, y + h * 0.5f, 0f);
            go.transform.localScale = new Vector3(w, h, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Square();
            sr.color = color;
            sr.sortingOrder = order;
            if (UnlitMat() != null) sr.sharedMaterial = UnlitMat();

            if (withCollider)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = Vector2.one;
            }
            return go;
        }
    }
}
