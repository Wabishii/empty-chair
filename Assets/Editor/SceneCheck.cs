using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>诊断用：在批处理里打开主场景，报告物体数量和缺失脚本。</summary>
    public static class SceneCheck
    {
        const string MainScene = "Assets/Scenes/CharacterRigSide.unity";

        [MenuItem("Theater/9. Check Main Scene")]
        public static void Run()
        {
            if (!File.Exists(MainScene))
            {
                Debug.LogError("[Check] 场景不存在: " + MainScene);
                return;
            }

            var sc = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            Debug.Log($"[Check] 打开成功: {sc.path}  根物体数={sc.rootCount}");

            int total = 0, missing = 0;
            foreach (var go in sc.GetRootGameObjects())
            {
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                {
                    total++;
                    foreach (var c in t.GetComponents<Component>())
                    {
                        if (c == null)
                        {
                            missing++;
                            Debug.LogWarning("[Check] 缺失脚本: " + t.name);
                        }
                    }
                }
            }
            Debug.Log($"[Check] 场景物体总数={total}  缺失组件={missing}");

            // 关键对象检查
            string[] keys = { "Player", "Actor", "IdleVisual", "WalkVisual", "Hip", "Backdrop", "Global Light 2D", "Post Volume" };
            foreach (var k in keys)
            {
                var go = GameObject.Find(k);
                Debug.Log($"[Check] {k}: {(go != null ? "存在" : "缺失")}");
            }

            // 逐帧动画帧数
            var fa = Object.FindObjectOfType<SpriteFrameAnimator>();
            if (fa != null)
                Debug.Log($"[Check] SpriteFrameAnimator: frames={fa.frames?.Length ?? 0}  fps={fa.fps}");
            else
                Debug.LogWarning("[Check] 未找到 SpriteFrameAnimator");
        }
    }
}
