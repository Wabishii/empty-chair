using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>
    /// 启动时如果停在空白 Untitled 场景，自动打开主场景。
    /// 用轮询而不是一次性 delayCall —— 启动初期场景系统还没就绪。
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenMainScene
    {
        const string MainScene = "Assets/Scenes/MainMenu.unity";   // 入口改成主菜单
        const double Deadline = 15.0;      // 最多等 15 秒
        static double startTime;
        static bool done;

        static AutoOpenMainScene()
        {
            if (Application.isBatchMode) { done = true; return; }
            startTime = EditorApplication.timeSinceStartup;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (done) { EditorApplication.update -= Tick; return; }

            if (EditorApplication.timeSinceStartup - startTime > Deadline)
            {
                done = true;
                EditorApplication.update -= Tick;
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!File.Exists(MainScene)) { done = true; EditorApplication.update -= Tick; return; }

            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            // 已经打开了有路径的场景 → 不打扰
            if (!string.IsNullOrEmpty(sc.path)) { done = true; EditorApplication.update -= Tick; return; }
            // 空白场景有改动 → 不覆盖
            if (sc.isDirty) { done = true; EditorApplication.update -= Tick; return; }

            EditorSceneManager.OpenScene(MainScene);
            Debug.Log("[AutoOpen] 已打开主场景：" + MainScene);
            done = true;
            EditorApplication.update -= Tick;
        }
    }
}
