using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>
    /// 只在「Unity 打开了一个空白 Untitled 场景」时，自动打开主场景。
    /// 不会干扰你主动打开其它场景。
    /// </summary>
    [InitializeOnLoad]
    public static class AutoOpenMainScene
    {
        const string MainScene = "Assets/Scenes/CharacterRigSide.unity";

        static AutoOpenMainScene()
        {
            EditorApplication.delayCall += TryOpen;
        }

        static void TryOpen()
        {
            if (Application.isBatchMode) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            // 本次会话只尝试一次，避免干扰你主动新建场景
            if (SessionState.GetBool("AutoOpenMainScene.Done", false)) return;
            SessionState.SetBool("AutoOpenMainScene.Done", true);

            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            // 只处理「未保存的空场景」：path 为空且没有改动
            if (!string.IsNullOrEmpty(sc.path) || sc.isDirty) return;
            if (UnityEngine.SceneManagement.SceneManager.sceneCount != 1) return;
            if (!File.Exists(MainScene)) return;

            EditorSceneManager.OpenScene(MainScene);
            Debug.Log($"[AutoOpen] 打开主场景：{MainScene}");
        }
    }
}
