using UnityEngine;

/// <summary>
/// 小怪死亡演出：用同一张贴图生成一个「倒地的尸体」——
/// 旋转倒下 + 落到地面 + 躺一会儿 + 淡出。
/// 由各敌人的 Die() 调用 EnemyDeathBody.Spawn(...)。
/// </summary>
public class EnemyDeathBody : MonoBehaviour
{
    public SpriteRenderer sr;
    public float groundY = 2.7f;
    public float fallTime = 0.28f;
    public float lieTime = 1.1f;
    public float fadeTime = 0.45f;
    public float fallDir = 1f;          // +1 顺时针倒，-1 逆时针倒

    float t;
    Vector3 startPos;
    Quaternion startRot;
    Quaternion endRot;
    float endY;
    Color baseColor;

    public static EnemyDeathBody Spawn(SpriteRenderer visual, float groundY, float fallDir, int orderOffset = 0)
    {
        if (visual == null || visual.sprite == null) return null;

        var go = new GameObject("EnemyDeadBody");
        go.transform.position = visual.transform.position;
        go.transform.rotation = visual.transform.rotation;
        go.transform.localScale = visual.transform.lossyScale;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = visual.sprite;
        sr.color = visual.color;
        sr.sortingOrder = visual.sortingOrder + orderOffset;

        var body = go.AddComponent<EnemyDeathBody>();
        body.sr = sr;
        body.groundY = groundY;
        body.startPos = go.transform.position;
        body.startRot = go.transform.rotation;
        body.fallDir = fallDir >= 0f ? 1f : -1f;
        // 倒地后：贴图高度变成水平方向，厚度 ≈ 原宽度；中心放在地面上方一点
        float thick = visual.sprite.bounds.size.x * Mathf.Abs(visual.transform.lossyScale.y);
        body.endY = groundY + Mathf.Max(0.25f, thick * 0.45f);
        body.endRot = Quaternion.Euler(0f, 0f, 90f * body.fallDir) * go.transform.rotation;
        body.baseColor = sr.color;
        return body;
    }

    void Update()
    {
        t += Time.deltaTime;

        if (t < fallTime)
        {
            float k = Mathf.Clamp01(t / fallTime);
            k = k * k;                                    // 加速倒下
            transform.rotation = Quaternion.Slerp(startRot, endRot, k);
            var p = startPos;
            p.y = Mathf.Lerp(startPos.y, endY, k);
            transform.position = p;
            return;
        }

        transform.rotation = endRot;

        if (t < fallTime + lieTime) return;

        float f = Mathf.Clamp01((t - fallTime - lieTime) / fadeTime);
        if (sr != null)
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - f));

        if (f >= 1f) Destroy(gameObject);
    }
}
