using UnityEngine;

/// <summary>怪物出场特效：一小团纸屑/灰尘从出场点炸开并淡出。</summary>
public static class SpawnFx
{
    static Sprite _white;

    static Sprite White()
    {
        if (_white != null) return _white;
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
                t.SetPixel(x, y, Color.white);
        t.Apply();
        t.filterMode = FilterMode.Bilinear;
        _white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        return _white;
    }

    /// <summary>在 pos 处放一圈散开的纸屑（默认 8 片）。</summary>
    public static void Burst(Vector3 pos, int count = 8, float size = 0.14f, float spread = 2.4f)
    {
        for (int i = 0; i < count; i++)
        {
            var go = new GameObject("SpawnFx");
            go.transform.position = pos + new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(-0.25f, 0.7f), 0f);
            float k = Random.Range(size * 0.5f, size * 1.5f);
            go.transform.localScale = new Vector3(k, k * Random.Range(0.6f, 1.4f), 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = White();
            sr.sortingOrder = 40;
            sr.color = new Color(0.96f, 0.92f, 0.84f, 0.85f);

            var p = go.AddComponent<SpawnFxParticle>();
            p.vel = new Vector2(Random.Range(-spread, spread), Random.Range(0.8f, 3.0f));
            p.life = Random.Range(0.35f, 0.65f);
        }
    }
}

public class SpawnFxParticle : MonoBehaviour
{
    public Vector2 vel;
    public float life = 0.5f;

    float t;
    float rot;
    float rotSpeed;
    SpriteRenderer sr;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        rotSpeed = Random.Range(-420f, 420f);
    }

    void Update()
    {
        t += Time.deltaTime;
        float dt = Time.deltaTime;
        vel.y -= 6.5f * dt;
        transform.position += (Vector3)vel * dt;
        rot += rotSpeed * dt;
        transform.rotation = Quaternion.Euler(0f, 0f, rot);

        float k = 1f - Mathf.Clamp01(t / life);
        if (sr != null) sr.color = new Color(0.96f, 0.92f, 0.84f, 0.85f * k);
        if (t >= life) Destroy(gameObject);
    }
}
