using UnityEngine;

// 스킬 하나의 데이터 (experiments/12). 유닛 종류마다 하나씩 UnitDefinition의 스킬 칸에 넣는다.
// 세 스킬(회전베기, 화살비, 치유)은 모두 '어느 지점을 중심으로, 반경 안의 적 또는 아군에게, 얼마를'로 나타낼 수 있어
// 스킬마다 클래스를 따로 만들지 않고 이 데이터 하나로 나타낸다.
[CreateAssetMenu(menuName = "Game/Skill Definition")]
public class SkillDefinition : ScriptableObject
{
    // 범위의 중심
    public enum Center
    {
        Self,    // 자기 위치 (회전베기, 치유)
        Target,  // 지금 공격하는 타깃의 위치 (화살비, 낙뢰)
        Densest, // 근처에서 적이 가장 많이 모인 곳 (메테오). 서바이벌 플레이어 스킬만 쓴다
    }

    // 범위 안에서 효과를 받는 쪽
    public enum Affects
    {
        Enemies, // 피해를 준다
        Allies,  // 체력을 회복시킨다
    }

    // UnitDefinition과 같은 이유로 값은 Inspector에서만 바꾸고 코드에서는 읽기만 한다.

    [field: Header("범위")]
    [field: SerializeField] public Center AreaCenter { get; private set; } = Center.Self;
    [field: SerializeField] public Affects AreaAffects { get; private set; } = Affects.Enemies;
    [field: Tooltip("효과를 주는 반경(m). 유닛 중심 사이 거리로 잰다.")]
    [field: SerializeField] public float Radius { get; private set; } = 2.5f;

    [field: Header("수치")]
    [field: Tooltip("범위 안 유닛 하나에 주는 피해 또는 회복량.")]
    [field: SerializeField] public float Amount { get; private set; } = 20f;
    [field: Tooltip("한 번 쓴 뒤 다시 쓸 수 있을 때까지의 시간(초).")]
    [field: SerializeField] public float Cooldown { get; private set; } = 10f;

    [field: Header("시간")]
    [field: Tooltip("스킬 동작 전체 길이(초). 이 시간 동안 이동과 기본 공격을 하지 않는다.")]
    [field: SerializeField] public float Duration { get; private set; } = 1.5f;
    [field: Tooltip("스킬 시작 후 효과가 들어가는 시점(초). 기본 공격과 같이 애니메이션 이벤트를 쓰지 않는다 (DESIGN.md 4번).")]
    [field: SerializeField] public float HitTime { get; private set; } = 0.8f;

    [field: Header("이펙트")]
    [field: Tooltip("효과가 들어가는 순간 범위의 중심에 생성한다. 비워 두면 이펙트 없이 효과만 준다.")]
    [field: SerializeField] public GameObject EffectPrefab { get; private set; }
    [field: Tooltip("효과가 들어가는 순간 화면을 흔드는 세기. 0이면 흔들지 않는다. 플레이어가 쓴 스킬에만 쓴다 (서바이벌 ScreenShake).")]
    [field: SerializeField] public float HitShake { get; private set; }

    // 강화로 쿨다운을 줄일 때의 하한(초). 강화 표를 읽을 때 검사한다
    public const float MinCooldown = 1f;

    // 강화된 값을 담은 실행 중 사본을 만든다 (서바이벌 레벨업). 에셋은 바꾸지 않는다.
    // 사본은 만든 쪽이 다 쓰면 Destroy한다.
    public SkillDefinition CreateLeveled(float amount, float radius, float cooldown)
    {
        SkillDefinition copy = Instantiate(this);
        copy.name = name;
        copy.Amount = amount;
        copy.Radius = radius;
        copy.Cooldown = cooldown;
        return copy;
    }
}
