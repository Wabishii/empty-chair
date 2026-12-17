using UnityEngine;

/// <summary>
/// 闪避残影：Dash 状态期间每 0.035 秒留一个半透明残影，残影很快淡出。
/// 残影用当前显示的帧（优先 DashVisual）。
/// </summary>
public class DashAfterimage : MonoBehaviour
{
    public float interval = 0.035f;
    public float ghostLife = 0.22f;
    public Color ghostColor = new Color(0.72f, 0.86f, 1f, 0.55f);

    PlayerController pc;
    VisualSwitcher vs;
    float timer;

    void Awake()
    {
        pc = GetComponent<PlayerController>();
        vs = GetComponent<VisualSwitcher>();
    }

    void Update()
    {
        if (pc == null) return;
        if (pc.state != PlayerController.State.Dash) { timer = 0f; return; }

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = interval;
            SpawnGhost();
        }
    }

    void SpawnGhost()
    {
        SpriteRenderer sr = null;
        if (vs != null)
        {
            if (vs.dashAnim != null && vs.dashAnim.gameObject.activeInHierarchy && vs.dashAnim.sr != null)
                sr = vs.dashAnim.sr;
            else if (vs.idleVisual != null && vs.idleVisual.activeInHierarchy)
                sr = vs.idleVisual.GetComponent<SpriteRenderer>();
        }
        if (sr == null || sr.sprite == null) return;

        var go = new GameObject("DashGhost");
        go.transform.position = sr.transform.position;
        go.transform.rotation = sr.transform.rotation;
        go.transform.localScale = sr.transform.lossyScale;

        var gsr = go.AddComponent<SpriteRenderer>();
        gsr.sprite = sr.sprite;
        gsr.sortingOrder = sr.sortingOrder - 1;
        gsr.color = ghostColor;

        var fade = go.AddComponent<DashGhostFade>();
        fade.sr = gsr;
        fade.life = ghostLife;
        fade.color = ghostColor;
    }
}

public class DashGhostFade : MonoBehaviour
{
    public SpriteRenderer sr;
    public float life = 0.22f;
    public Color color;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        float k = 1f - Mathf.Clamp01(t / life);
        if (sr != null) sr.color = new Color(color.r, color.g, color.b, color.a * k);
        if (t >= life) Destroy(gameObject);
    }
}
