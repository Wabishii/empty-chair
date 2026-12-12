// ============================================================
//  BossStrings.cs —— 二阶段「提线」的提线本体
//  从画面上方垂下 3 条线，落到 Boss 的头顶与双手上。
//  抬手时线跟着被拉起、绷直；收招时淡出。
//  线是引擎画的，所以能跟着动作实时变化，也不受视频抠图影响。
// ============================================================
using UnityEngine;

public class BossStrings : MonoBehaviour
{
    public int count = 3;
    public float topHeight = 11f;      // 线从多高的地方垂下来（相对 Boss）
    public float lineWidth = 0.045f;
    public Color color = new Color(0.93f, 0.88f, 0.75f, 0.9f);
    public float fadeTime = 0.35f;

    LineRenderer[] lines;
    float alpha;         // 0..1
    float targetAlpha;
    float lift;          // 抬手时锚点往上抬多少
    float targetLift;

    void Awake()
    {
        lines = new LineRenderer[count];
        var mat = new Material(Shader.Find("Sprites/Default"));
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("String" + i);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.material = mat;
            lr.positionCount = 3;              // 三点：顶端 / 中点下垂 / 手
            lr.useWorldSpace = true;
            lr.startWidth = lineWidth;
            lr.endWidth = lineWidth * 0.6f;
            lr.sortingOrder = 50;
            lr.numCapVertices = 2;
            lr.enabled = false;
            lines[i] = lr;
        }
    }

    public void Show(float duration)
    {
        targetAlpha = 1f;
        targetLift = 0f;
        StopAllCoroutines();
        StartCoroutine(Run(duration));
    }

    public void Hide()
    {
        targetAlpha = 0f;
        StopAllCoroutines();
    }

    System.Collections.IEnumerator Run(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            // 抬手的前 60% 里，锚点被往上拽
            targetLift = Mathf.Clamp01(t / (duration * 0.6f)) * 0.8f;
            yield return null;
        }
        targetAlpha = 0f;
    }

    void LateUpdate()
    {
        alpha = Mathf.MoveTowards(alpha, targetAlpha, Time.deltaTime / Mathf.Max(0.01f, fadeTime));
        lift = Mathf.MoveTowards(lift, targetLift, Time.deltaTime * 2.2f);

        bool on = alpha > 0.01f;
        Vector3 basePos = transform.position;

        for (int i = 0; i < lines.Length; i++)
        {
            var lr = lines[i];
            lr.enabled = on;
            if (!on) continue;

            // 三个锚点：头顶、左手、右手（按朝向翻转）
            Vector3 anchor;
            if (i == 0) anchor = basePos + new Vector3(0f, 8.1f + lift, 0f);
            else
            {
                float side = (i == 1) ? -1f : 1f;
                anchor = basePos + new Vector3(0.95f * side, 5.6f + lift, 0f);
            }

            Vector3 top = basePos + new Vector3(anchor.x - basePos.x, topHeight, 0f);
            Vector3 mid = Vector3.Lerp(top, anchor, 0.5f) + Vector3.down * 0.18f * (1f - lift);

            lr.SetPosition(0, top);
            lr.SetPosition(1, mid);
            lr.SetPosition(2, anchor);

            var c = color;
            c.a = color.a * alpha;
            lr.startColor = c;
            lr.endColor = c;
        }
    }
}
