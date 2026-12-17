using UnityEngine;

/// <summary>
/// 剧情 NPC：玩家靠近触发一次对话（复用 LorePopup 面板），
/// 离开后再靠近会翻到下一页。
/// </summary>
public class NpcDialogue : MonoBehaviour
{
    public string title = "剧场看守";
    [TextArea(2, 4)]
    public string[] pages;
    public float triggerRadius = 2.4f;
    public float showHold = 4.0f;

    [Header("通关后（Boss 已击败）")]
    public string[] pagesAfter;
    public string clearedKey = "ec_boss_cleared";

    int page;
    bool wasInside;
    Transform player;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
    }

    void Update()
    {
        if (player == null)
        {
            var p = GameObject.FindWithTag("Player");
            if (p != null) player = p.transform;
            return;
        }
        if (pages == null || pages.Length == 0) return;

        float d = Mathf.Abs(player.position.x - transform.position.x)
                + Mathf.Abs(player.position.y - transform.position.y) * 0.5f;
        bool inside = d < triggerRadius;

        if (inside && !wasInside)
        {
            bool cleared = PlayerPrefs.GetInt(clearedKey, 0) == 1;
            var usePages = (cleared && pagesAfter != null && pagesAfter.Length > 0) ? pagesAfter : pages;
            // 一次翻一页
            string text = usePages[Mathf.Min(page, usePages.Length - 1)];
            if (LorePopup.Instance != null)
                LorePopup.Instance.Show(title, new[] { text });
            page = (page + 1) % usePages.Length;
        }
        wasInside = inside;
    }
}
