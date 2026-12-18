// ============================================================
//  MarionetteDeathPiece.cs —— 提线木偶死亡散架的碎片
//  木偶被打死 → 断线瘫倒 → 六个肢体各自飞散落地 → 停留一会儿淡出。
//  纯手工运动（不走物理），不会和玩家/平台碰撞，只是演出。
// ============================================================
using UnityEngine;

public class MarionetteDeathPiece : MonoBehaviour
{
    public float groundY = 2.7f;
    public float gravity = 20f;
    public float life = 1.3f;        // 落地后停留多久再淡出
    public float fadeTime = 0.4f;

    Vector2 vel;
    float rotVel;
    float restT;
    bool landed;
    SpriteRenderer sr;
    Color baseColor;

    public void Init(float ground, Vector2 v, float spin)
    {
        groundY = ground;
        vel = v;
        rotVel = spin;
        sr = GetComponent<SpriteRenderer>();
        if (sr != null) baseColor = sr.color;
    }

    void Update()
    {
        if (sr == null) { Destroy(gameObject); return; }

        if (!landed)
        {
            vel.y -= gravity * Time.deltaTime;
            var p = transform.position;
            p.x += vel.x * Time.deltaTime;
            p.y += vel.y * Time.deltaTime;

            float floor = groundY + 0.2f;
            if (p.y <= floor) { p.y = floor; landed = true; vel = Vector2.zero; }
            transform.position = p;
            transform.Rotate(0f, 0f, rotVel * Time.deltaTime);
            return;
        }

        restT += Time.deltaTime;
        if (restT > life)
        {
            float f = Mathf.Clamp01((restT - life) / fadeTime);
            sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * (1f - f));
            if (f >= 1f) Destroy(gameObject);
        }
    }
}
