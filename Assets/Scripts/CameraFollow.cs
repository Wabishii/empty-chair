using UnityEngine;

/// <summary>简单跟随相机：平滑跟随 + 限制在关卡范围内</summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 0.9f);
    public float smooth = 6f;
    public float minX = -1000f, maxX = 1000f;
    public float minY = -1000f, maxY = 1000f;

    [Header("弱引导：往前方多看一点")]
    public float lookAhead = 1.3f;
    public float lookAheadSpeed = 2.5f;
    float lead;
    PlayerController targetPc;
    Rigidbody2D targetRb;

    Vector3 logical;      // 不受屏幕抖动影响的真实相机位置
    bool inited;

    void LateUpdate()
    {
        if (target == null) return;
        if (!inited) { logical = transform.position; inited = true; }

        if (targetPc == null) targetPc = target.GetComponent<PlayerController>();
        if (targetRb == null) targetRb = target.GetComponent<Rigidbody2D>();
        float wantLead = 0f;
        if (lookAhead > 0f && targetPc != null && targetRb != null && Mathf.Abs(targetRb.velocity.x) > 0.4f)
            wantLead = targetPc.facing * lookAhead;
        lead = Mathf.Lerp(lead, wantLead, 1f - Mathf.Exp(-lookAheadSpeed * Time.deltaTime));

        Vector3 want = new Vector3(
            Mathf.Clamp(target.position.x + offset.x + lead, minX, maxX),
            Mathf.Clamp(target.position.y + offset.y, minY, maxY),
            logical.z);

        logical = Vector3.Lerp(logical, want,
            1f - Mathf.Exp(-smooth * Time.deltaTime));

        transform.position = logical;     // 抖动由 CameraShake 在本脚本之后叠加
    }

    /// <summary>立刻把相机放到目标位置（切屏用）</summary>
    public void SnapTo(Vector3 pos)
    {
        logical = pos; inited = true; lead = 0f; transform.position = pos;
    }
}
