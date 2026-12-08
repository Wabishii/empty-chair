// ============================================================
//  MarionettePrefabBuilder.cs —— 把绑好的木偶存成预制体，并一键放进当前场景
//  用法：
//    Theater → 16. Save Marionette Prefab      （从 MarionetteRig 存预制体）
//    Theater → 17. Add Marionette (demo)       （在当前场景玩家右边生成一只）
// ============================================================
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    public static class MarionettePrefabBuilder
    {
        const string RigScene = "Assets/Scenes/MarionetteRig.unity";
        const string PrefabPath = "Assets/Prefabs/Marionette.prefab";

        [MenuItem("Theater/16. Save Marionette Prefab", false, 16)]
        public static void SavePrefab()
        {
            var sc = EditorSceneManager.OpenScene(RigScene, OpenSceneMode.Additive);
            GameObject root = null;
            foreach (var go in sc.GetRootGameObjects())
                if (go.name == "Marionette") { root = go; break; }

            if (root == null) { Debug.LogError("[Marionette] 场景里找不到 Marionette 根节点"); return; }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            EditorSceneManager.CloseScene(sc, true);
            AssetDatabase.Refresh();
            Debug.Log("[Marionette] 预制体已保存：" + PrefabPath);
        }

        [MenuItem("Theater/19. Add PlayerHurt to Player Prefab", false, 19)]
        public static void AddPlayerHurt()
        {
            const string path = "Assets/Prefabs/ActorRig.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            if (root == null) { Debug.LogError("[Marionette] 载入不到 " + path); return; }
            if (root.GetComponent<PlayerHurt>() == null)
            {
                root.AddComponent<PlayerHurt>();
                Debug.Log("[Marionette] 已给玩家预制体加上 PlayerHurt");
            }
            else Debug.Log("[Marionette] 玩家预制体已经有 PlayerHurt");
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.Refresh();
        }

        [MenuItem("Theater/18. Add Marionette to Act1 (demo)", false, 18)]
        public static void AddToAct1()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Act1_EmptyChair.unity", OpenSceneMode.Single);
            AddDemo();
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[Marionette] 已加入第一幕并保存");
        }

        [MenuItem("Theater/17. Add Marionette (demo)", false, 17)]
        public static void AddDemo()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogError("[Marionette] 先跑 Theater → 16 存预制体"); return; }

            var pc = Object.FindObjectOfType<PlayerController>();
            if (pc == null) { Debug.LogError("[Marionette] 场景里没有 PlayerController"); return; }

            var old = GameObject.Find("Marionette_Demo");
            if (old != null) Object.DestroyImmediate(old);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = "Marionette_Demo";

            // 放在玩家右边 6 个单位，脚下贴地
            float x = pc.transform.position.x + 6f;
            float y = pc.transform.position.y;
            var hits = Physics2D.RaycastAll(new Vector2(x, y + 3f), Vector2.down, 12f);
            foreach (var h in hits)
            {
                if (h.collider == null || h.collider.isTrigger) continue;
                y = h.point.y;
                break;
            }
            go.transform.position = new Vector3(x, y, 0f);

            // 给个碰撞体，方便以后被玩家打
            if (go.GetComponent<Collider2D>() == null)
            {
                var bc = go.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(0.6f, 1.6f);
                bc.offset = new Vector2(0f, 0.8f);
            }

            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"[Marionette] 演示木偶已生成：{go.transform.position}");
        }
    }
}
