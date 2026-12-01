using UnityEngine;

/// <summary>简单跟随相机：平滑跟随 + 限制在关卡范围内</summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector2 offset = new Vector2(0f, 0.9f);
    public float smooth = 6f;
    public float minX = -1000f, maxX = 1000f;
    public float minY = -1000f, maxY = 1000f;

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 want = new Vector3(
            Mathf.Clamp(target.position.x + offset.x, minX, maxX),
            Mathf.Clamp(target.position.y + offset.y, minY, maxY),
            transform.position.z);

        transform.position = Vector3.Lerp(transform.position, want,
            1f - Mathf.Exp(-smooth * Time.deltaTime));
    }
}
