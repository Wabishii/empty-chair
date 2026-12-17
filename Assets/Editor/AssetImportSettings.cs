using System.IO;
using UnityEditor;
using UnityEngine;

namespace EmptyChair.EditorTools
{
    /// <summary>
    /// 统一修正美术资源的导入设置。
    /// 角色立绘是 1200px 高、游戏里缩到 180px，必须关压缩 + 开 mipmap，否则会糊。
    /// </summary>
    public static class AssetImportSettings
    {
        [System.Serializable] public class PartRec { public string name; public int x0, y0, x1, y1; }
        [System.Serializable] public class LayoutRec { public int[] canvas; public PartRec[] parts; }

        [MenuItem("Theater/5. Fix Sprite Import Settings", false, 5)]
        public static void FixAll()
        {
            // 角色部件的 PPU：让 1174px 高在 scale=1 时天然等于 1.8 单位
            float PPUOf(string layoutPath)
            {
                if (!File.Exists(layoutPath)) return 100f;
                var d = JsonUtility.FromJson<LayoutRec>(File.ReadAllText(layoutPath));
                int mn = int.MaxValue, mx = int.MinValue;
                foreach (var p in d.parts) { mn = Mathf.Min(mn, p.y0); mx = Mathf.Max(mx, p.y1); }
                return (mx - mn) / 1.8f;
            }
            float ppuFront = PPUOf("Assets/Art/Characters/Parts/parts_layout.json");
            float ppuSide  = PPUOf("Assets/Art/Characters/SideParts/parts_layout.json");

            int n = 0;
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            foreach (var g in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;

                // 只处理我们自己的素材，绝不改动队友的目录
                bool mine = path.StartsWith("Assets/Art/Props")
                         || path.StartsWith("Assets/Art/UI")
                         || path.StartsWith("Assets/Art/Act1")
                         || path.StartsWith("Assets/Art/Act2")
                         || path.StartsWith("Assets/Art/Ending")
                         || path.StartsWith("Assets/Resources/Items")
                         || path.StartsWith("Assets/Art/Platforms")
                         || path.StartsWith("Assets/Art/Characters/WalkFrames")
                         || path.StartsWith("Assets/Art/Characters/RunFrames")
                         || path.StartsWith("Assets/Art/Characters/JumpFrames")
                         || path.StartsWith("Assets/Art/Characters/FallFrames")
                         || path.StartsWith("Assets/Art/Characters/LandFrames")
                         || path.StartsWith("Assets/Art/Characters/AttackFrames") ||
                    path.StartsWith("Assets/Art/Characters/DashFrames")
                         || path.StartsWith("Assets/Art/Characters/DeathFrames")
                         || path.StartsWith("Assets/Art/Characters/WakeFrames")
                         || path.StartsWith("Assets/Art/Characters/_")
                         || path.StartsWith("Assets/Art/Characters/NPC")
                         || path.StartsWith("Assets/Art/Characters/Flyer")
                         || path == "Assets/Art/Characters/character_idle.png";
                if (path.StartsWith("Assets/Art/Platforms/Placeholder")) mine = false;   // 队友的占位图，别动
    if (!mine) continue;

                ti.textureType = TextureImporterType.Sprite;
                // 木板面板用九宫格，拉宽不拉伸四角
                if (path.EndsWith("panel_wood.png"))
                    ti.spriteBorder = new Vector4(110f, 70f, 110f, 70f);
                ti.spriteImportMode = SpriteImportMode.Single;
                if (path.StartsWith("Assets/Art/Props")) ti.spritePixelsPerUnit = 200f;
                else if (path.StartsWith("Assets/Art/Characters/WalkFrames") ||
                    path.StartsWith("Assets/Art/Characters/RunFrames") ||
                    path.StartsWith("Assets/Art/Characters/JumpFrames") ||
                    path.StartsWith("Assets/Art/Characters/FallFrames") ||
                    path.StartsWith("Assets/Art/Characters/LandFrames") ||
                    path.StartsWith("Assets/Art/Characters/AttackFrames") ||
                    path.StartsWith("Assets/Art/Characters/DashFrames")
                         || path.StartsWith("Assets/Art/Characters/DeathFrames")
                         || path.StartsWith("Assets/Art/Characters/WakeFrames")) ti.spritePixelsPerUnit = 200f;
                else if (path.StartsWith("Assets/Art/Characters/SideParts")) ti.spritePixelsPerUnit = ppuSide;
                else if (path.StartsWith("Assets/Art/Characters/Parts")) ti.spritePixelsPerUnit = ppuFront;
                else ti.spritePixelsPerUnit = 100f;
                ti.filterMode = FilterMode.Bilinear;      // 平涂手绘不要用 Point
                ti.mipmapEnabled = true;                  // 缩小显示的关键
                ti.alphaIsTransparency = true;
                ti.textureCompression = TextureImporterCompression.Uncompressed;  // 关压缩
                ti.maxTextureSize = 2048;
                ti.npotScale = TextureImporterNPOTScale.None;

                var s = new TextureImporterSettings();
                ti.ReadTextureSettings(s);
                s.spriteMeshType = SpriteMeshType.FullRect;   // 避免 Tight 网格带来接缝
                s.spriteGenerateFallbackPhysicsShape = false;
                ti.SetTextureSettings(s);

                ti.SaveAndReimport();
                n++;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[Import] 已修正 {n} 张纹理：关压缩 / 开 mipmap / Bilinear / FullRect ｜ 正面 PPU={ppuFront:F2} / 侧面 PPU={ppuSide:F2}");
        }
    }
}
