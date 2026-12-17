using UnityEditor;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>压缩队友的大尺寸角色序列帧（Duelist / Boss / PaperAudience / Marionette）：
    /// 单独对 Standalone 平台设 maxSize 1024 + DXT5，减小包体。
    /// 自己的归一化帧（360px）不动。</summary>
    public static class DuelistTextureTune
    {
        static readonly string[] Targets =
        {
            "Assets/Art/Characters/Duelist",
            "Assets/Art/Characters/Boss",
            "Assets/Art/Characters/PaperAudience",
            "Assets/Art/Characters/Marionette",
        };

        [MenuItem("Theater/91. Compress Duelist Frames")]
        public static void Tune()
        {
            int n = 0;
            foreach (var dir in Targets)
            {
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { dir }))
                {
                    var path = AssetDatabase.GUIDToAssetPath(g);
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;

                    const int max = 512;
                    ti.maxTextureSize = max;
                    ti.textureCompression = TextureImporterCompression.Compressed;

                    var ps = ti.GetPlatformTextureSettings("Standalone");
                    ps.overridden = true;
                    ps.maxTextureSize = max;
                    ps.textureCompression = TextureImporterCompression.Compressed;
                    ps.format = TextureImporterFormat.DXT5;
                    ps.compressionQuality = 60;
                    ti.SetPlatformTextureSettings(ps);

                    ti.SaveAndReimport();
                    n++;
                }
            }
            Debug.Log("[Tune] 大尺寸序列帧压缩完成：" + n + " 张");
        }
    }
}
