using Cinemachine;
using UnityEngine;

/// <summary>
/// CinemachineBrain 手动驱动：确保 Brain 在本帧的 CameraFollow + CameraShake 之后再更新，
/// 这样摄像机不会晚一帧（也保证抖动生效）。
/// 配合 CinemachineBrain.m_UpdateMethod = ManualUpdate 使用。
/// </summary>
[DefaultExecutionOrder(1000)]
public class CinemachineDriver : MonoBehaviour
{
    public CinemachineBrain brain;

    void LateUpdate()
    {
        if (brain != null) brain.ManualUpdate();
    }
}
