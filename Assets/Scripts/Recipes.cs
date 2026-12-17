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
        "把琴头接回去的时候，我终于想起自己为什么要把那张票根藏进琴里了。",
        "小时候，我常在开演前躲在侧幕旁练习，每当拉错一个音，就得从第一个小节重新开始。",
        "有一晚台下已经坐满了人，衣帽间那个穿红制服的小男孩，替坐在第一排的一位先生送来了这张票根。",
        "「亲爱的小提琴家，前半段我已经会哼了，今晚我有幸听到后半段吗？」"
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
