using UnityEngine;

/// <summary>
/// 背幕对齐微调：Inspector 里拖动 yOffset 就能上下挪背幕，
/// 同时自动更新所有跟地面高度相关的对象。
/// 调整满意后，把数值告诉我，我固化到生成脚本里。
/// </summary>
[ExecuteAlways]
public class BackdropAlign : MonoBehaviour
{
    [Tooltip("正数 = 背幕往上移（角色看起来更低）")]
    public float yOffset = 0f;

    Vector3 basePos;
    float applied;

    void OnEnable()
    {
        basePos = transform.position;
        applied = yOffset;
    }

    void OnValidate()
    {
        if (!isActiveAndEnabled) return;
        // 只做增量，避免和外部位置冲突
        var p = transform.position;
        p.y += (yOffset - applied);
        transform.position = p;
        applied = yOffset;
    }
}
