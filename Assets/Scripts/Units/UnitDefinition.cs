using UnityEngine;

// 유닛 종류 하나의 데이터. 근접·원거리·탱커가 각각 이 에셋을 하나씩 가진다.
// 모델을 바꿀 때는 VisualPrefab 칸만 바꾼다. 로직 코드는 모델을 직접 알지 못한다.
[CreateAssetMenu(menuName = "Game/Unit Definition")]
public class UnitDefinition : ScriptableObject
{
    // 값은 Inspector 에서만 바꾸고 코드에서는 읽기만 한다 (private set).
    // 플레이 중 코드가 ScriptableObject 값을 바꾸면 에디터에서는 그 값이 에셋에 그대로 남기 때문이다.

    [field: Header("모델")]
    [field: Tooltip("UnitView 를 가진 프리팹. 캡슐, Animator 모델, VAT 모델 중 무엇이든 된다.")]
    [field: SerializeField] public UnitView VisualPrefab { get; private set; }

    [field: Tooltip("모델 크기 배율. 같은 모델로 다른 적을 만들 때 쓴다. 거리 계산은 Radius가 따로 정한다.")]
    [field: SerializeField] public float VisualScale { get; private set; } = 1f;

    [field: Tooltip("모델 색에 곱하는 색. 흰색이면 모델 색 그대로다.")]
    [field: SerializeField] public Color Tint { get; private set; } = Color.white;

    [field: Header("능력치")]
    [field: SerializeField] public float MaxHp { get; private set; } = 100f;
    [field: SerializeField] public float MoveSpeed { get; private set; } = 3f;
    [field: SerializeField] public float AttackDamage { get; private set; } = 10f;
    [field: SerializeField] public float AttackRange { get; private set; } = 1.5f;

    [field: Tooltip("공격 한 번에 걸리는 시간(초). 이 간격으로 공격을 반복한다.")]
    [field: SerializeField] public float AttackDuration { get; private set; } = 1f;

    [field: Tooltip("공격 시작 후 데미지가 들어가는 시점(초). 애니메이션 이벤트를 쓰지 않는다.")]
    [field: SerializeField] public float AttackHitTime { get; private set; } = 0.3f;

    [field: Header("원거리 (투사체를 비우면 타격 시점에 바로 데미지)")]
    [field: SerializeField] public Projectile ProjectilePrefab { get; private set; }
    [field: SerializeField] public float ProjectileSpeed { get; private set; } = 12f;

    [field: Header("스킬 (비우면 스킬 없음)")]
    [field: SerializeField] public SkillDefinition Skill { get; private set; }

    [field: Header("서바이벌")]
    [field: Tooltip("적으로 쓰러졌을 때 플레이어가 바로 얻는 경험치. Battle 씬은 읽지 않는다.")]
    [field: SerializeField] public int Experience { get; private set; } = 1;

    [field: Header("크기")]
    [field: Tooltip("거리 계산에 쓰는 반지름. 메시 크기를 읽지 않는다.")]
    [field: SerializeField] public float Radius { get; private set; } = 0.5f;
}
