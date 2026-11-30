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
        public float interval; // 공격 간격(초)
    }

    [System.Serializable]
    public struct SkillLevel
    {
        public float damage;
        public float radius;   // m
        public float cooldown; // 초
    }

    [System.Serializable]
    public struct VitalityLevel
    {
        public float maxHpBonus; // 그 레벨까지 모두 더한 양
        public float regen;      // 초당 회복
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

    // 레벨은 1부터 센다. 최대 레벨은 표의 줄 수다.
    public int AttackMaxLevel => attack.Length;
    public AttackLevel Attack(int level) => attack[level - 1];

    public int SkillMaxLevel(SkillDefinition skill) => LevelsOf(skill).Length;
    public SkillLevel Skill(SkillDefinition skill, int level) => LevelsOf(skill)[level - 1];

    // 생명력은 0레벨(아직 고르지 않음)에서 시작한다.
    public int VitalityMaxLevel => vitality.Length;
    public VitalityLevel Vitality(int level) => level == 0 ? default : vitality[level - 1];

    private SkillLevel[] LevelsOf(SkillDefinition skill)
    {
        foreach (SkillTrack track in skills)
            if (track.skill == skill) return track.levels;
        throw new System.ArgumentException($"{name}에 {skill.name}의 강화가 없다");
    }
}
