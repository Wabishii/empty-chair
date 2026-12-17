using UnityEngine;

/// <summary>开场独白：等开场章节卡播完后，用 SimpleLore 在屏幕下方显示几行独白。</summary>
public class OpeningMonologue : MonoBehaviour
{
    public ChapterTitle chapter;
    public string[] lines;
    public float hold = 5.5f;

    bool shown;

    void Update()
    {
        if (shown) return;
        if (chapter != null && !chapter.Done) return;
        shown = true;
        SimpleLore.Show("", lines, hold);
    }
}
