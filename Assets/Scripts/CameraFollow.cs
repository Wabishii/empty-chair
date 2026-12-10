using UnityEngine;

/// <summary>简单跟随相机：平滑跟随 + 限制在关卡范围内</summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 0.9f);
    public float smooth = 6f;
    public float minX = -1000f, maxX = 1000f;
    public float minY = -1000f, maxY = 1000f;

    Vector3 logical;      // 不受屏幕抖动影响的真实相机位置
    bool inited;

    void LateUpdate()
    {
        if (target == null) return;
        if (!inited) { logical = transform.position; inited = true; }

        Vector3 want = new Vector3(
            Mathf.Clamp(target.position.x + offset.x, minX, maxX),
            Mathf.Clamp(target.position.y + offset.y, minY, maxY),
            logical.z);

        logical = Vector3.Lerp(logical, want,
            1f - Mathf.Exp(-smooth * Time.deltaTime));

        transform.position = logical;     // 抖动由 CameraShake 在本脚本之后叠加
    }

    /// <summary>立刻把相机放到目标位置（切屏用）</summary>
    public void SnapTo(Vector3 pos)
    {
        logical = pos; inited = true; transform.position = pos;
    }
}
