using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>打包 Windows 版。菜单：Theater/90. Build Windows Player</summary>
    public static class BuildGame
    {
        static readonly string[] Scenes = {
            "Assets/Scenes/MainMenu.unity",
            "Assets/Scenes/Act1_Level.unity",
            "Assets/Scenes/BossArena.unity",
            "Assets/Scenes/BossArena_Final.unity",
            "Assets/Scenes/Act2_Level.unity",
            "Assets/Scenes/EndingA.unity",
            "Assets/Scenes/EndingB.unity",
        };
        const string OutDir = "Build/Windows";
        const string ExeName = "EmptyTheater.exe";

        [MenuItem("Theater/90. Build Windows Player", false, 90)]
        public static void BuildWindows()
        {
            if (!System.IO.Directory.Exists(OutDir))
                System.IO.Directory.CreateDirectory(OutDir);

            var opts = new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = OutDir + "/" + ExeName,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            var report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            Debug.Log($"[Build] 结果={s.result}  包体={s.totalSize / 1024f / 1024f:F1}MB  " +
                      $"耗时={s.totalTime.TotalSeconds:F0}s  错误={s.totalErrors}  警告={s.totalWarnings}");
            if (s.result != BuildResult.Succeeded)
                Debug.LogError("[Build] 构建失败，看上面的日志");
        }
    }
}
