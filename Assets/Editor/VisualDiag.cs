using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>诊断：逐个状态驱动 VisualSwitcher，报告哪个视觉对象被激活</summary>
    public static class VisualDiag
    {
        [MenuItem("Theater/99. Diagnose Visual Switch")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Act1_Level.unity");

            var pc = UnityEngine.Object.FindObjectOfType<PlayerController>();
            var vs = UnityEngine.Object.FindObjectOfType<VisualSwitcher>();
            if (pc == null || vs == null) { Debug.LogError("[Diag] 找不到 PlayerController 或 VisualSwitcher"); return; }

            Debug.Log($"[Diag] pc={pc.name}  vs={vs.name}");
            Debug.Log($"[Diag] 引用: idle={(vs.idleVisual != null)} walk={(vs.walkAnim != null)} " +
                      $"run={(vs.runAnim != null)} jump={(vs.jumpAnim != null)} " +
                      $"fall={(vs.fallAnim != null)} land={(vs.landAnim != null)}");

            var stateField = typeof(PlayerController).GetField("state",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            var late = typeof(VisualSwitcher).GetMethod("LateUpdate",
                BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);

            if (stateField == null) { Debug.LogError("[Diag] 找不到 state 字段"); return; }
            if (late == null) { Debug.LogError("[Diag] 找不到 LateUpdate"); return; }

            foreach (PlayerController.State s in Enum.GetValues(typeof(PlayerController.State)))
            {
                stateField.SetValue(pc, s);
                late.Invoke(vs, null);

                string on = "";
                if (vs.idleVisual != null && vs.idleVisual.activeSelf) on += "Idle ";
                if (vs.walkAnim != null && vs.walkAnim.gameObject.activeSelf) on += "Walk ";
                if (vs.runAnim != null && vs.runAnim.gameObject.activeSelf) on += "Run ";
                if (vs.jumpAnim != null && vs.jumpAnim.gameObject.activeSelf) on += "Jump ";
                if (vs.fallAnim != null && vs.fallAnim.gameObject.activeSelf) on += "Fall ";
                if (vs.landAnim != null && vs.landAnim.gameObject.activeSelf) on += "Land ";

                string sp = "";
                if (vs.jumpAnim != null && vs.jumpAnim.sr != null && vs.jumpAnim.sr.sprite != null)
                    sp = $" jumpSprite={vs.jumpAnim.sr.sprite.name} jumpFrames={vs.jumpAnim.frames?.Length}";

                Debug.Log($"[Diag] state={s,-6} 激活=[{on.Trim()}]{sp}");
            }
        }
    }
}
