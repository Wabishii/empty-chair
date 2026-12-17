using UnityEngine;
using UnityEngine.UI;

/// <summary>左上角血量：血条（兼容旧的心形图标模式）。</summary>
public class HealthUI : MonoBehaviour
{
    public PlayerHurt player;

    [Header("血条")]
    public Image barFill;       // Filled 类型
    public Image barBg;
    public Text hpText;

    [Header("旧版心形（barFill 为空时使用）")]
    public Image[] hearts;
    public Sprite fullSprite;
    public Sprite emptySprite;

    int shown = -1;

    void LateUpdate()
    {
        if (player == null) return;

        if (barFill != null)
        {
            int hp = Mathf.Max(0, player.hp);
            float f = Mathf.Clamp01((float)hp / Mathf.Max(1, player.maxHp));
            barFill.fillAmount = f;
            if (hpText != null) hpText.text = hp + " / " + player.maxHp;
            return;
        }

        if (hearts == null || hearts.Length == 0) return;

        // 最大生命变多（强化奖励）→ 复制心图标
        if (player.maxHp > hearts.Length) AddHearts(player.maxHp);

        int h = Mathf.Max(0, player.hp);
        if (h == shown) return;
        shown = h;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;
            bool on = i < h;
            hearts[i].sprite = on ? fullSprite : emptySprite;
            hearts[i].color = Color.white;
        }
    }

    void AddHearts(int need)
    {
        var list = new System.Collections.Generic.List<Image>(hearts);
        var last = hearts[hearts.Length - 1];
        var lastRt = last.GetComponent<RectTransform>();
        int guard = 0;
        while (list.Count < need && guard++ < 20)
        {
            var go = Instantiate(last.gameObject, last.transform.parent);
            go.name = "Heart" + list.Count;
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = new Vector2(
                lastRt.anchoredPosition.x + 50f * (list.Count - (hearts.Length - 1)),
                lastRt.anchoredPosition.y);
            list.Add(go.GetComponent<Image>());
        }
        hearts = list.ToArray();
        shown = -1;
    }
}
