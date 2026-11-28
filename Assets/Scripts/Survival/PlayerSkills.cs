using UnityEngine;
using UnityEngine.InputSystem;

// 플레이어가 버튼으로 쓰는 스킬들. 슬롯마다 스킬 데이터(experiments/12의 SkillDefinition)와 입력 동작을 하나씩 둔다.
// 쿨다운을 세고, 버튼이 눌린 프레임에 쓸 수 있으면 범위 중심을 정해 Unit.CastSkill을 부른다.
// 범위 판정, 피해와 회복, 이펙트는 Unit(적 AI가 쓰던 스킬 코드)이 한다.
public class PlayerSkills : MonoBehaviour
{
    [System.Serializable]
    private struct Slot
    {
        public SkillDefinition skill;
        [Tooltip("InputSystem_Actions의 Player/Skill1~3. 키보드 숫자 키와 화면 버튼(OnScreenButton)이 연결되어 있다.")]
        public InputActionReference button;
    }

    // 화살비처럼 적을 중심으로 쓰는 스킬이 적을 찾는 최대 거리. 화면 세로 반폭(약 12m)과 비슷하게 두어 화면 밖에는 떨어뜨리지 않는다.
    private const float TargetSearchRange = 12f;

    [SerializeField] private PlayerController player;
    [SerializeField] private Slot[] slots;

    private float[] cooldowns; // 남은 쿨다운(초). 0 이하면 쓸 수 있다

    public int SlotCount => slots.Length;

    // 화면 표시용. 1이면 방금 썼고 0이면 쓸 수 있다.
    public float CooldownRatio(int slot) =>
        cooldowns[slot] <= 0f ? 0f : cooldowns[slot] / slots[slot].skill.Cooldown;

    private void Awake() => cooldowns = new float[slots.Length];

    private void OnEnable()
    {
        foreach (Slot slot in slots) slot.button.action.Enable();
    }

    private void OnDisable()
    {
        foreach (Slot slot in slots) slot.button.action.Disable();
    }

    private void Update()
    {
        Unit unit = player.Unit;
        if (unit == null || unit.IsDead) return;

        for (int i = 0; i < slots.Length; i++)
        {
            cooldowns[i] -= Time.deltaTime;
            if (cooldowns[i] <= 0f && slots[i].button.action.WasPressedThisFrame() && TryCast(unit, slots[i].skill))
                cooldowns[i] = slots[i].skill.Cooldown;
        }
    }

    // 범위 중심을 정해 쓴다. 적 중심 스킬인데 근처에 적이 없으면 쓰지 않는다 (쿨다운도 쓰지 않는다).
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

        unit.CastSkill(skill, center);
        return true;
    }
}
