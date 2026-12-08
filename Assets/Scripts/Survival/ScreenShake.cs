using Unity.Cinemachine;
using UnityEngine;

// 플레이어 스킬의 효과가 들어가는 순간 화면을 짧게 흔든다 (19-5). 지금은 메테오만 흔든다.
// 흔들기는 Cinemachine Impulse(공식 기능)로 한다. 이 오브젝트의 Impulse Source가 신호를 내고,
// 카메라(CinemachineCamera)의 Impulse Listener가 신호를 받아 카메라를 움직인다. 카메라 위치 계산은 Cinemachine이 한다.
// 어느 스킬을 얼마나 흔들지는 스킬 데이터(SkillDefinition.HitShake)가 정하고, 이 코드는 신호만 낸다.
// 적 AI의 스킬(Battle 씬)은 흔들지 않는다. 화면 흔들림은 플레이어가 한 일에 대한 반응이기 때문이다.
[RequireComponent(typeof(CinemachineImpulseSource))]
public class ScreenShake : MonoBehaviour
{
    private CinemachineImpulseSource source;

    private void Awake() => source = GetComponent<CinemachineImpulseSource>();
    private void OnEnable() => Unit.SkillHit += OnSkillHit;
    private void OnDisable() => Unit.SkillHit -= OnSkillHit;

    private void OnSkillHit(Unit caster, SkillDefinition skill, Vector3 center)
    {
        if (!caster.ControlledByPlayer || skill.HitShake <= 0f) return;
        source.GenerateImpulseWithForce(skill.HitShake); // Impulse Source의 기본 방향(아래로 1)에 세기를 곱한 만큼 흔든다
    }
}
