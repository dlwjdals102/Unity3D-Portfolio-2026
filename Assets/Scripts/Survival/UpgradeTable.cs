using UnityEngine;

// 레벨업 강화의 레벨별 값. Assets/Data/Tables의 CSV를 변환 메뉴(Tools/Data/Import Tables)가 읽어 채운다.
// 여기서 직접 고치면 다음에 표를 읽을 때 덮인다.
[CreateAssetMenu(menuName = "Game/Upgrade Table")]
public class UpgradeTable : ScriptableObject
{
    [System.Serializable]
    public struct AttackLevel
    {
        public float damage;
        public float interval; // 공격 간격(초). 구슬이 여럿이면 이 간격을 구슬 수로 나눠 번갈아 쏜다
        public int orbs;       // 마법 구슬 수
        public int playerLevel; // 이 레벨로 강화할 수 있는 플레이어 레벨. 그 전에는 레벨업 후보에 나오지 않는다
    }

    [System.Serializable]
    public struct SkillLevel
    {
        public float damage;
        public float radius;   // m
        public float cooldown; // 초
        public int playerLevel; // 이 레벨을 고를 수 있는 플레이어 레벨. 1레벨이면 스킬을 얻을 수 있는 레벨이다
    }

    [System.Serializable]
    public struct VitalityLevel
    {
        public float maxHpBonus; // 그 레벨까지 모두 더한 양
        public float regen;      // 초당 회복
    }

    [System.Serializable]
    public struct SpeedLevel
    {
        public float bonus; // 그 레벨까지 모두 더한 이동 속도 증가 비율 (0.1이면 10% 빠름)
    }

    [System.Serializable]
    public struct CooldownLevel
    {
        public float reduction; // 그 레벨까지 모두 더한 스킬 쿨다운 감소 비율 (0.1이면 10% 짧음)
    }

    [System.Serializable]
    private struct SkillTrack
    {
        public SkillDefinition skill;
        public SkillLevel[] levels;
    }

    [SerializeField] private AttackLevel[] attack;
    [SerializeField] private SkillTrack[] skills;
    [SerializeField] private VitalityLevel[] vitality;
    [SerializeField] private SpeedLevel[] speed;
    [SerializeField] private CooldownLevel[] cooldown;

    // 레벨은 1부터 센다. 최대 레벨은 표의 줄 수다.
    public int AttackMaxLevel => attack.Length;
    public AttackLevel Attack(int level) => attack[level - 1];

    public int SkillMaxLevel(SkillDefinition skill) => LevelsOf(skill).Length;
    public SkillLevel Skill(SkillDefinition skill, int level) => LevelsOf(skill)[level - 1];

    // 생명력은 0레벨(아직 고르지 않음)에서 시작한다.
    public int VitalityMaxLevel => vitality.Length;
    public VitalityLevel Vitality(int level) => level == 0 ? default : vitality[level - 1];

    // 이동 속도도 0레벨(아직 고르지 않음)에서 시작한다.
    public int SpeedMaxLevel => speed.Length;
    public SpeedLevel Speed(int level) => level == 0 ? default : speed[level - 1];

    // 쿨다운 감소도 0레벨(아직 고르지 않음)에서 시작한다.
    public int CooldownMaxLevel => cooldown.Length;
    public CooldownLevel Cooldown(int level) => level == 0 ? default : cooldown[level - 1];

    private SkillLevel[] LevelsOf(SkillDefinition skill)
    {
        foreach (SkillTrack track in skills)
            if (track.skill == skill) return track.levels;
        throw new System.ArgumentException($"{name}에 {skill.name}의 강화가 없다");
    }
}
