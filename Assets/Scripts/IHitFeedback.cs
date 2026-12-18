using UnityEngine;

/// <summary>
/// 「只出受击反馈、不扣血」的接口。
/// 远程伤害是小数值累计（0.2/发）：没凑满 1 点时不走 TakeDamage，但命中也要有受击表现。
/// </summary>
public interface IHitFeedback
{
    void OnHitFeedback(Vector2 fromPosition);
}
