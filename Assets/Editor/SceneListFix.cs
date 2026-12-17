using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>修正 EditorBuildSettings 的场景列表（保证 Act2_Level 等所有场景都在）。</summary>
    public static class SceneListFix
    {
        static readonly string[] Ordered =
        {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Act1_Level.unity",
            "Assets/Scenes/BossArena.unity",
            "Assets/Scenes/Act2_Level.unity",
            "Assets/Scenes/BossArena_Final.unity",
            "Assets/Scenes/EndingA.unity",
            "Assets/Scenes/EndingB.unity",
        };

        [MenuItem("Theater/18b. Fix Build Scene List", false, 19)]
        public static void Apply()
        {
            var list = new List<EditorBuildSettingsScene>();
            foreach (var p in Ordered)
            {
                if (System.IO.File.Exists(p)) list.Add(new EditorBuildSettingsScene(p, true));
                else Debug.LogWarning("[Scenes] 缺场景: " + p);
            }
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Scenes] 场景列表已修正：" + list.Count + " 个");
        }

        public static void Ensure(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Exists(s => s.path == path)) return;
            list.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
