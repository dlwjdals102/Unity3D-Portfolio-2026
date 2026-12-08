using UnityEngine;

// 플레이어의 스킬들. 슬롯마다 스킬 데이터(experiments/12의 SkillDefinition)를 하나씩 둔다.
// 처음에는 모든 슬롯이 잠겨 있고, 레벨업(PlayerUpgrades)이 강화된 사본을 넣어 주면 열린다.
// 이 장르의 표준대로 스킬은 자동으로 쓴다(2026-11-28). 쿨다운이 끝나고 조건이 맞으면 범위 중심을 정해 Unit.CastSkill을 부른다.
// 범위 판정, 피해와 회복, 이펙트는 Unit(적 AI가 쓰던 스킬 코드)이 한다.
public class PlayerSkills : MonoBehaviour
{
    // 화살비처럼 적을 중심으로 쓰는 스킬이 적을 찾는 최대 거리. 화면 세로 반폭(약 12m)과 비슷하게 두어 화면 밖에는 떨어뜨리지 않는다.
    private const float TargetSearchRange = 12f;

    // 메테오처럼 적이 가장 많이 모인 곳에 쓰는 스킬이 찾는 범위(플레이어 둘레 가로세로). 화면은 위로 약 29m, 옆으로 약 24m 보이지만
    // 아래(카메라 쪽)로는 약 9.6m만 보여, 화면 아래 끝에 떨어지면 폭발 일부가 잘린다. 일부라도 보이면 괜찮다고 보고 그대로 둔다 (DESIGN.md '알려진 동작').
    private const float DensestSearchRange = 14f;

    // 조건(범위 안의 적, 잃은 체력)이 맞지 않으면 이만큼 뒤에 다시 본다. 매 프레임 격자를 검색하지 않게 한다 (적 AI와 같은 값).
    private const float RetryInterval = 0.5f;

    [SerializeField] private PlayerController player;
    [Tooltip("1레벨 값. 강화는 이 값에 더한 실행 중 사본으로 한다.")]
    [SerializeField] private SkillDefinition[] slots;

    private SkillDefinition[] current; // 지금 쓰는 강화된 사본. 비어 있으면 잠긴 슬롯
    private float[] cooldowns;         // 남은 쿨다운(초). 0 이하면 쓸 수 있다
    private bool[] waitingRetry;       // 쿨다운이 아니라 조건을 기다리는 중인가 (화면 표시는 '쓸 수 있음'으로 둔다)

    // 쿨다운 감소 강화(PlayerUpgrades)가 정하는 배율. 0.8이면 모든 스킬의 쿨다운이 20% 짧다. 최소 쿨다운 아래로는 내려가지 않는다.
    public float CooldownScale { get; set; } = 1f;

    public int SlotCount => slots.Length;
    public SkillDefinition BaseSkill(int slot) => slots[slot];
    public SkillDefinition CurrentSkill(int slot) => current[slot]; // 강화된 값. 잠겨 있으면 null
    public bool IsUnlocked(int slot) => current[slot] != null;

    // 화면 표시용. 1이면 쓸 수 없고(잠김, 방금 씀) 0이면 쓸 수 있다.
    public float CooldownRatio(int slot)
    {
        if (current[slot] == null) return 1f;
        if (waitingRetry[slot] || cooldowns[slot] <= 0f) return 0f;
        return Mathf.Min(1f, cooldowns[slot] / CooldownOf(current[slot]));
    }

    private float CooldownOf(SkillDefinition skill) => Mathf.Max(SkillDefinition.MinCooldown, skill.Cooldown * CooldownScale);

    // 강화된 사본으로 바꾼다. 잠긴 슬롯이면 이것으로 열린다. 남은 쿨다운은 그대로 둔다.
    public void SetCurrent(int slot, SkillDefinition leveled)
    {
        if (current[slot] != null) Destroy(current[slot]);
        current[slot] = leveled;
    }

    private void Awake()
    {
        current = new SkillDefinition[slots.Length];
        cooldowns = new float[slots.Length];
        waitingRetry = new bool[slots.Length];
    }

    private void OnDestroy()
    {
        foreach (SkillDefinition copy in current)
            if (copy != null) Destroy(copy);
    }

    private void Update()
    {
        Unit unit = player.Unit;
        if (unit == null || unit.IsDead) return;

        for (int i = 0; i < slots.Length; i++)
        {
            SkillDefinition skill = current[i];
            if (skill == null) continue;

            cooldowns[i] -= Time.deltaTime;
            if (cooldowns[i] > 0f) continue;

            bool cast = TryCast(unit, skill);
            waitingRetry[i] = !cast;
            cooldowns[i] = cast ? CooldownOf(skill) : RetryInterval;
        }
    }

    // 조건이 맞으면 범위 중심을 정해 쓴다.
    // 적에게 쓰는 스킬은 범위 안에 적이 있을 때, 회복 스킬은 잃은 체력이 회복량 이상일 때만 쓴다 (조금 다쳤을 때 낭비하지 않게).
    private static bool TryCast(Unit unit, SkillDefinition skill)
    {
        Vector3 center = unit.transform.position;
        if (skill.AreaCenter == SkillDefinition.Center.Target)
        {
            Unit nearest = unit.FindNearestEnemy();
            if (nearest == null) return false;
            center = nearest.transform.position;
            if ((center - unit.transform.position).sqrMagnitude > TargetSearchRange * TargetSearchRange) return false;
        }
        else if (skill.AreaCenter == SkillDefinition.Center.Densest)
        {
            // 공간 격자에서 둘레 3 × 3칸(6m × 6m)에 적이 가장 많은 곳 (experiments/04의 격자를 범위 판정 밖에서도 쓴다)
            if (!UnitGrid.Grid.TryFindDensestEnemyArea(center, DensestSearchRange, unit.Team, out center)) return false;
        }
        else if (skill.AreaAffects == SkillDefinition.Affects.Allies)
        {
            if (unit.MaxHp - unit.Hp < skill.Amount) return false;
        }
        else if (!unit.HasSkillTarget(skill, center))
        {
            return false;
        }

        unit.CastSkill(skill, center);
        return true;
    }
}
