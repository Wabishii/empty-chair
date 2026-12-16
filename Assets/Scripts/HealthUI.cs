using UnityEngine;
using UnityEngine.UI;

/// <summary>左上角血量：一排心，满/空两张图切换。</summary>
public class HealthUI : MonoBehaviour
{
    public PlayerHurt player;
    public Image[] hearts;
    public Sprite fullSprite;
    public Sprite emptySprite;

    int shown = -1;

    void LateUpdate()
    {
        if (player == null || hearts == null || hearts.Length == 0) return;

        // 最大生命变多（强化奖励）→ 复制心图标
        if (player.maxHp > hearts.Length) AddHearts(player.maxHp);

        int hp = Mathf.Max(0, player.hp);
        if (hp == shown) return;
        shown = hp;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] == null) continue;
            bool on = i < hp;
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
