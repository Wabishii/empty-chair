using UnityEngine;

/// <summary>
/// 钢丝（单向平台）：从下往上可以穿过，站在上面；按 ↓ + 跳跃 可以掉下去。
/// 依赖同物体上的 BoxCollider2D(usedByEffector=true) + PlatformEffector2D(useOneWay=true)。
/// </summary>
public class OneWayPlatform : MonoBehaviour
{
    Collider2D col;
    public float dropTime = 0.32f;
    float restoreAt;

    void Awake()
    {
        col = GetComponent<Collider2D>();
    }

    void Update()
    {
        if (restoreAt > 0f && Time.time >= restoreAt)
        {
            if (col != null) col.enabled = true;
            restoreAt = 0f;
        }
    }

    /// <summary>掉下平台：暂时关掉碰撞体 dropTime 秒。返回是否真的掉了。</summary>
    public bool DropThrough()
    {
        if (col == null || restoreAt > 0f) return false;
        col.enabled = false;
        restoreAt = Time.time + dropTime;
        return true;
    }
}
