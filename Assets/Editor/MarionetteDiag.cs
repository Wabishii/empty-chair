using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Text;

namespace EmptyChair.EditorTools
{
    /// <summary>诊断木偶在关卡里的真实世界尺寸与脚底位置</summary>
    public static class MarionetteDiag
    {
        const string ScenePath = "Assets/Scenes/Act1_Level.unity";

        [MenuItem("Theater/95. Diagnose Marionette", false, 95)]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var sb = new StringBuilder();
            sb.AppendLine("[Diag] ===== 木偶诊断 =====");

            var all = Object.FindObjectsOfType<Transform>(true);
            int found = 0;
            foreach (var t in all)
            {
                if (!t.name.StartsWith("Marionette_")) continue;
                found++;

                Vector3 pos = t.position;
                Vector3 lossy = t.lossyScale;

                // 合并所有 renderer 的世界包围盒
                var rends = t.GetComponentsInChildren<Renderer>(true);
                if (rends.Length == 0) { sb.AppendLine($"[Diag] {t.name} 没有 Renderer"); continue; }

                Bounds b = rends[0].bounds;
                foreach (var r in rends) b.Encapsulate(r.bounds);

                sb.AppendLine($"[Diag] {t.name}");
                sb.AppendLine($"[Diag]   根位置       ({pos.x:F3}, {pos.y:F3})");
                sb.AppendLine($"[Diag]   lossyScale   ({lossy.x:F3}, {lossy.y:F3})");
                sb.AppendLine($"[Diag]   包围盒 y     {b.min.y:F3} ~ {b.max.y:F3}   高 {b.size.y:F3}");
                sb.AppendLine($"[Diag]   包围盒 x     {b.min.x:F3} ~ {b.max.x:F3}   宽 {b.size.x:F3}");
                sb.AppendLine($"[Diag]   脚底距根     {b.min.y - pos.y:+0.000;-0.000;0}");
                sb.AppendLine($"[Diag]   Renderer 数  {rends.Length}");
                foreach (var r in rends)
                    sb.AppendLine($"[Diag]     {r.name}  order={(r as SpriteRenderer)?.sortingOrder}  y={r.bounds.min.y:F3}~{r.bounds.max.y:F3}");
            }
            if (found == 0) sb.AppendLine("[Diag] 场景里没找到 Marionette_ 开头的物体");

            // 顺便对比玩家
            var pc = Object.FindObjectOfType<PlayerController>();
            if (pc != null)
            {
                var rends = pc.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    foreach (var r in rends) b.Encapsulate(r.bounds);
                    sb.AppendLine($"[Diag] 玩家 {pc.name} 根 y={pc.transform.position.y:F3} 包围盒 y {b.min.y:F3}~{b.max.y:F3} 高 {b.size.y:F3} lossyScale=({pc.transform.lossyScale.x:F3},{pc.transform.lossyScale.y:F3})");
                }
            }

            Debug.Log(sb.ToString());
        }
    }
}
