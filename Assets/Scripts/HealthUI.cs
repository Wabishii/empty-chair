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
        if (player == null || hearts == null) return;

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
}
