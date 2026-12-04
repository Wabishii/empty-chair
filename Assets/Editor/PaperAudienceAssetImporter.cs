// ============================================================
//  PaperAudienceAssetImporter.cs —— 一键把纸人的所有姿势图导入并挂好
//  放置：Assets/Editor/PaperAudienceAssetImporter.cs
//  用法：Theater → 12. Import & Assign Paper Audience Sprites
//        1) 统一所有 PNG 的导入设置（Sprite / 底部中心 pivot / PPU 100 / 不压缩）
//        2) 找到场景里的 PaperAudience，把 6 个字段一次性拖好
// ============================================================
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace EmptyChair.EditorTools
{
    public static class PaperAudienceAssetImporter
    {
        const string Dir = "Assets/Art/Characters/PaperAudience/";

        [MenuItem("Theater/12. Import & Assign Paper Audience Sprites", false, 12)]
        public static void ImportAndAssign()
        {
            AssetDatabase.Refresh();

            var idle = Prepare("paper_audience_220");
            var clap = Prepare("paper_audience_clap_220");
            var thr = Prepare("paper_audience_throw_220");
            var hit = Prepare("paper_audience_hit_220");
            var note = Prepare("paper_note");

            if (idle == null)
            {
                EditorUtility.DisplayDialog("图片没导入",
                    "在 " + Dir + " 下没找到 paper_audience_220.png。\n\n" +
                    "请先在 Project 面板右键该文件夹 → Reimport，再执行本菜单。", "好");
                return;
            }

            var ai = Object.FindObjectOfType<PaperAudience>();
            if (ai == null)
            {
                EditorUtility.DisplayDialog("场景里没有纸人",
                    "先执行 Theater → 10. Add Paper Audience (demo)，再执行本菜单。", "好");
                return;
            }

            Undo.RecordObject(ai, "Assign Paper Audience Sprites");
            ai.spriteIdle = idle;
            if (clap != null) { ai.spriteWindup = clap; ai.spriteClap = clap; }
            if (thr != null) ai.spriteThrow = thr;
            if (hit != null) ai.spriteHit = hit;
            if (note != null) ai.noteSprite = note;
            EditorUtility.SetDirty(ai);

            // 顺便把 SpriteRenderer 的初始图设成站桩
            var sr = ai.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && idle != null) sr.sprite = idle;

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            Debug.Log("[Demo] 纸人姿势图已挂好：" +
                      $"\n  Idle   = {Name(idle)}" +
                      $"\n  Windup = {Name(ai.spriteWindup)}" +
                      $"\n  Clap   = {Name(ai.spriteClap)}" +
                      $"\n  Throw  = {Name(ai.spriteThrow)}" +
                      $"\n  Hit    = {Name(ai.spriteHit)}" +
                      $"\n  Note   = {Name(ai.noteSprite)}");

            EditorUtility.DisplayDialog("完成",
                "6 个字段已挂好，直接按 Play 就能看。\n\n细节看 Console 的 [Demo] 日志。", "好");
        }

        static string Name(Sprite s) => s == null ? "(空)" : s.name;

        static Sprite Prepare(string fileNoExt)
        {
            string path = Dir + fileNoExt + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return AssetDatabase.LoadAssetAtPath<Sprite>(path);

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (importer.spritePivot != new Vector2(0.5f, 0f))
            {
                importer.spritePivot = new Vector2(0.5f, 0f);
                dirty = true;
            }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f)
            {
                importer.spritePixelsPerUnit = 100f;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }
            if (importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
