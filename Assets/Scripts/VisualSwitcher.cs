using UnityEngine;

/// <summary>
/// 待机 / 移动两套视觉切换：
///   待机 → 整张立绘（A 图，3/4 角度，只做呼吸起伏）
///   移动 → 骨骼拆件（C 图，纯侧面，走跑跳爬）
/// 两张图已按同一高度与脚底对齐，切换不跳。
/// </summary>
public class VisualSwitcher : MonoBehaviour
{
    public PlayerController pc;
    public GameObject idleVisual;    // A 整张
    public GameObject moveRig;       // C 骨骼根（Hip）

    void LateUpdate()
    {
        if (pc == null) return;
        bool idle = pc.state == PlayerController.State.Idle;
        if (idleVisual != null && idleVisual.activeSelf != idle) idleVisual.SetActive(idle);
        if (moveRig != null && moveRig.activeSelf != !idle) moveRig.SetActive(!idle);
    }
}
