using UnityEngine;

/// <summary>
/// 合成配方：琴头（neck）+ 缺琴头的小提琴（violin_broken）→ 小提琴（violin）。
/// 拾取任一材料、读档时都会统一检查，两种拾取顺序都能合成；已经有成品就不再生成。
/// </summary>
public static class Recipes
{
    public const string SynthItemId = "violin";
    public const string SynthName = "小提琴";

    public static readonly string[] SynthLore = {
        "琴头接上了......「塞西莉亚·霍洛韦」。",
        "小时候我在后台练琴，每拉错一个音，就从头再来一遍。",
        "引座的男孩说，他也想坐着听。",
        "我就在票根上给他画了把椅子。"
    };

    /// <summary>检查并合成；返回是否本次刚合成（用于只播一次回忆文本）。</summary>
    public static bool Check()
    {
        if (GameState.HasItem("neck") && GameState.HasItem("violin_broken") && !GameState.HasItem(SynthItemId))
        {
            GameState.AddItem(SynthItemId);
            return true;
        }
        return false;
    }
}
