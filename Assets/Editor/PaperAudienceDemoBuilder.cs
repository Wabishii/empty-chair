// ============================================================
//  PaperAudienceDemoBuilder.cs —— 把纸人观众放进当前场景，直接看效果
//  放置：Assets/Editor/PaperAudienceDemoBuilder.cs
//  用法：Theater → 10. Add Paper Audience (demo)
//        Theater → 11. Remove Paper Audience (demo)
//  说明：
//   * 找玩家分三级：按标签 → 遍历已加载场景（含未激活）→ 按 PlayerController 组件。
//     GameObject.FindWithTag 不搜未激活物体，也不一定覆盖多场景，所以不能只用它。
// ============================================================
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace EmptyChair.EditorTools
{
    public static class PaperAudienceDemoBuilder
    {
        const string SpritePath = "Assets/Art/Characters/PaperAudience/paper_audience_220.png";
        const string EnemyName = "PaperAudience_Demo";

        [MenuItem("Theater/10. Add Paper Audience (demo)", false, 10)]
        public static void AddDemo()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (sprite == null)
            {
                EditorUtility.DisplayDialog("找不到贴图",
                    "没有找到：\n" + SpritePath + "\n\n请确认 PNG 已经导入工程。", "好");
                return;
            }

            var importer = AssetImporter.GetAtPath(SpritePath) as TextureImporter;
            if (importer != null && importer.spritePivot != new Vector2(0.5f, 0f))
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePivot = new Vector2(0.5f, 0f);
                importer.SaveAndReimport();
            }

            var player = FindPlayer(out string how);
            if (player == null)
            {
                DumpSceneRoots();
                EditorUtility.DisplayDialog("没找到玩家",
                    "三级查找都没找到玩家：\n\n" +
                    "1) 带 Player 标签的物体\n" +
                    "2) 已加载场景里的（含未激活）\n" +
                    "3) 挂了 PlayerController 的物体\n\n" +
                    "控制台里已经列出当前场景的根物体，把那条日志发我看看。", "好");
                return;
            }
            Debug.Log("[Demo] 玩家 = " + GetPath(player.transform) + "（通过：" + how + "）");

            if (player.GetComponent<PlayerHurt>() == null)
                Undo.AddComponent<PlayerHurt>(player);

            float groundY = player.transform.position.y;
            var hit = Physics2D.Raycast(player.transform.position + Vector3.up * 2f, Vector2.down, 40f);
            if (hit.collider != null && !hit.collider.CompareTag("Player"))
                groundY = hit.point.y;

            // 已有旧的先删掉，避免叠一堆
            var old = GameObject.Find(EnemyName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            var go = new GameObject(EnemyName);
            Undo.RegisterCreatedObjectUndo(go, "Add Paper Audience");
            go.transform.position = new Vector3(player.transform.position.x + 9f, groundY, 0f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            var sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.0f, 3.0f);
            col.offset = new Vector2(0f, 1.5f);

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            var ai = go.AddComponent<PaperAudience>();
            ai.facing = -1;
            ai.debugKeys = true;

            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Debug.Log("[Demo] 纸人已生成在 (" + go.transform.position.x.ToString("F1") + ", " +
                      groundY.ToString("F1") + ")，按 Play 往右走；J/K 可以打它。");
        }

        [MenuItem("Theater/11. Remove Paper Audience (demo)", false, 11)]
        public static void RemoveDemo()
        {
            var go = GameObject.Find(EnemyName);
            if (go == null)
            {
                EditorUtility.DisplayDialog("没有演示用的纸人", "当前场景里没有 " + EnemyName + "。", "好");
                return;
            }
            Undo.DestroyObjectImmediate(go);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        // ---------------- 找玩家（三级） ----------------
        static GameObject FindPlayer(out string how)
        {
            how = "";

            var byTag = GameObject.FindWithTag("Player");
            if (byTag != null) { how = "标签 Player"; return byTag; }

            // 二级：遍历所有已加载场景，包括未激活的物体
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.CompareTag("Player")) { how = "场景遍历（含未激活）"; return t.gameObject; }
                    }
                }
            }

            // 三级：按 PlayerController 组件
            foreach (var mb in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (mb == null) continue;
                if (mb.GetType().Name != "PlayerController") continue;
                if (!mb.gameObject.scene.IsValid()) continue;
                how = "PlayerController 组件";
                return mb.gameObject;
            }

            return null;
        }

        static void DumpSceneRoots()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("[Demo] 当前场景根物体：");
            for (int s = 0; s < SceneManager.sceneCount; s++)
            {
                var scene = SceneManager.GetSceneAt(s);
                sb.Append("\n场景 ").Append(scene.name).Append(" (loaded=").Append(scene.isLoaded).Append(")");
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                {
                    sb.Append("\n  - ").Append(root.name)
                      .Append(root.activeSelf ? "" : "  [未激活]")
                      .Append("  tag=").Append(root.tag);
                }
            }
            Debug.Log(sb.ToString());
        }

        static string GetPath(Transform t)
        {
            var path = t.name;
            while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
            return path;
        }
    }
}


