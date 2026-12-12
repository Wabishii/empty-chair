using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>
    /// 一键：重建测试场景 + 把纸人观众放进去，并保存。
    /// 用法：Theater → 12. Build Scene + Enemies
    /// </summary>
    public static class BuildSceneWithEnemies
    {
        const string ScenePath = "Assets/Scenes/CharacterRigSide.unity";

        [MenuItem("Theater/12. Build Scene + Enemies", false, 12)]
        public static void Run()
        {
            // 1) 重建角色 / 背幕 / 平台
            CharacterRigBuilder.BuildSide();

            // 2) 放敌人（会顺带给 Player 挂 PlayerHurt）
            PaperAudienceDemoBuilder.AddDemo();

            // 3) 保存
            var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.SaveScene(sc, ScenePath);
            AssetDatabase.Refresh();

            int enemies = Object.FindObjectsOfType<PaperAudience>().Length;
            var player = GameObject.Find("Player");
            bool hasHurt = player != null && player.GetComponent<PlayerHurt>() != null;
            Debug.Log($"[Build] 场景完成：纸人观众 {enemies} 个，Player 受击组件={(hasHurt ? "已挂" : "缺失")}");
        }
    }
}
