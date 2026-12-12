// ============================================================
//  ProjectAudit.cs —— 场景体检
//  用法：Theater → 14. Audit Scenes（也可命令行 -executeMethod 调用）
//  检查：丢失脚本、空 Sprite、相机/AudioListener 数量、
//        纸人六张图是否挂上、木偶骨骼是否齐全
// ============================================================
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    public static class ProjectAudit
    {
        static readonly string[] Scenes =
        {
            "Assets/Scenes/Act1_EmptyChair.unity",
            "Assets/Scenes/MarionetteRig.unity",
            "Assets/Scenes/CharacterRigSide.unity",
        };

        [MenuItem("Theater/14. Audit Scenes", false, 14)]
        public static void Run()
        {
            var sb = new StringBuilder();
            int totalErrors = 0;

            foreach (var path in Scenes)
            {
                if (!File.Exists(path)) { sb.AppendLine($"[跳过] 场景不存在：{path}"); continue; }

                var sc = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int gos = 0, sprites = 0, nullSprites = 0, missing = 0, cams = 0, listeners = 0;
                var problems = new List<string>();

                foreach (var root in sc.GetRootGameObjects())
                    Walk(root.transform, ref gos, ref sprites, ref nullSprites, ref missing, ref cams, ref listeners, problems);

                sb.AppendLine($"=== {path} ===");
                sb.AppendLine($"  GameObject {gos}｜SpriteRenderer {sprites}（空图 {nullSprites}）｜丢失脚本 {missing}｜相机 {cams}｜AudioListener {listeners}");

                if (nullSprites > 0) { totalErrors++; }
                if (missing > 0) { totalErrors++; }
                if (cams != 1) { sb.AppendLine($"  ! 相机数量异常：{cams}（应为 1）"); totalErrors++; }
                if (listeners > 1) { sb.AppendLine($"  ! AudioListener 重复：{listeners}"); totalErrors++; }

                foreach (var p in problems) sb.AppendLine("  ! " + p);

                // 场景专属检查
                if (path.Contains("Act1"))
                {
                    var pc = Object.FindObjectOfType<PlayerController>();
                    sb.AppendLine(pc != null ? "  ✓ 玩家控制器在场景里" : "  ! 找不到 PlayerController（角色没实例化？）");
                    if (pc == null) totalErrors++;
                }

                if (path.Contains("Marionette"))
                {
                    var anim = Object.FindObjectOfType<MarionetteAnimator>();
                    if (anim == null) { sb.AppendLine("  ! 找不到 MarionetteAnimator"); totalErrors++; }
                    else
                    {
                        var missingBones = new List<string>();
                        foreach (var n in new[] { "Hip", "Chest", "head", "ShoulderL", "ShoulderR", "HipL", "HipR" })
                        {
                            bool found = false;
                            foreach (var tr in anim.GetComponentsInChildren<Transform>(true)) if (tr.name == n) { found = true; break; }
                            if (!found) missingBones.Add(n);
                        }
                        sb.AppendLine(missingBones.Count == 0
                            ? "  ✓ 主要骨骼全在"
                            : "  ! 缺骨骼：" + string.Join(", ", missingBones));
                        if (missingBones.Count > 0) totalErrors++;

                        var pa = Object.FindObjectOfType<PaperAudience>();
                        if (pa != null) AuditPaper(pa, sb, ref totalErrors);
                    }
                }

                if (path.Contains("Act1"))
                {
                    var pa = Object.FindObjectOfType<PaperAudience>();
                    if (pa != null) AuditPaper(pa, sb, ref totalErrors);
                }
            }

            sb.AppendLine();
            sb.AppendLine(totalErrors == 0 ? "[Audit] 通过：没有发现硬伤" : $"[Audit] 共 {totalErrors} 处需要处理");
            Debug.Log(sb.ToString());
        }

        static void AuditPaper(PaperAudience pa, StringBuilder sb, ref int errors)
        {
            var so = new SerializedObject(pa);
            string[] fields = { "spriteIdle", "spriteWindup", "spriteClap", "spriteThrow", "spriteHit", "noteSprite" };
            var empty = new List<string>();
            foreach (var f in fields)
            {
                var prop = so.FindProperty(f);
                if (prop != null && prop.objectReferenceValue == null) empty.Add(f);
            }
            sb.AppendLine(empty.Count == 0
                ? "  ✓ 纸人六张图都挂上了"
                : "  ! 纸人没挂图：" + string.Join(", ", empty));
            if (empty.Count > 0) errors++;
        }

        static void Walk(Transform t, ref int gos, ref int sprites, ref int nullSprites,
                         ref int missing, ref int cams, ref int listeners, List<string> problems)
        {
            gos++;
            var comps = t.GetComponents<Component>();
            foreach (var c in comps)
            {
                if (c == null) { missing++; problems.Add($"丢失脚本：{Path(t)}"); continue; }
                if (c is SpriteRenderer sr)
                {
                    sprites++;
                    // 灰盒平台本来就是空图（用背幕画出来的），不算问题
                    bool placeholder = Path(t).StartsWith("Act1_Greybox");
                    if (sr.sprite == null && !placeholder) { nullSprites++; problems.Add($"空图：{Path(t)}"); }
                }
                if (c is Camera) cams++;
                if (c is AudioListener) listeners++;
            }
            foreach (Transform child in t) Walk(child, ref gos, ref sprites, ref nullSprites, ref missing, ref cams, ref listeners, problems);
        }

        static string Path(Transform t)
        {
            var s = t.name;
            var p = t.parent;
            while (p != null) { s = p.name + "/" + s; p = p.parent; }
            return s;
        }
    }
}

