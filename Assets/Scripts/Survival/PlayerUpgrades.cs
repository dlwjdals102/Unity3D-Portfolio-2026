using System.Collections.Generic;
using UnityEngine;

// 레벨업 강화. 기본 공격과 스킬, 생명력, 이동 속도, 쿨다운 감소마다 레벨을 갖고, 레벨별 값은 강화 표(UpgradeTable)에서 읽는다.
// 1편의 스탯 모디파이어처럼 범용 시스템을 두지 않고, 강화 대상마다 값을 표에 그대로 적는다 (SCOPE '1편과 겹치는 부분').
// 이 장르의 표준대로 새 스킬 얻기와 가진 것 강화를 한 후보에 섞고, 레벨업마다 그중 무작위 셋에서 하나를 고른다 (2026-11-28).
// 레벨업 화면은 RollChoices로 선택지를 받고, 고른 것을 Apply로 적용한다.
public class PlayerUpgrades : MonoBehaviour
{
    public enum Kind { Attack, SkillUnlock, SkillUpgrade, Vitality, Speed, Cooldown }

    public struct Choice
    {
        public Kind kind;
        public int slot;          // 스킬이면 PlayerSkills의 슬롯 번호
        public string title;      // 예: "서리 폭발", "기본 공격"
        public string tag;        // 예: "새 스킬", "2 → 3레벨"
        public string description; // 지금 값과 다음 값. 여러 줄이다
    }

    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerSkills skills;
    [SerializeField] private PlayerOrbs orbs;
    [SerializeField] private PlayerLevel level;
    [SerializeField] private UpgradeTable table;
    [Tooltip("화면에 보일 스킬 이름. PlayerSkills 슬롯과 같은 순서")]
    [SerializeField] private string[] skillNames;

    private int attackLevel = 1; // 기본 공격은 처음부터 1레벨
    private int vitalityLevel;   // 0이면 아직 고르지 않음
    private int speedLevel;      // 0이면 아직 고르지 않음
    private int cooldownLevel;   // 0이면 아직 고르지 않음
    private int[] skillLevels;   // 0이면 아직 없는 스킬

    private readonly List<Choice> candidates = new List<Choice>();

    private void Awake() => skillLevels = new int[skillNames.Length];

    private void Start() => orbs.SetCount(table.Attack(attackLevel).orbs);

    // 고를 수 있는 것 중 count개를 무작위로 뽑는다. 아직 없는 스킬은 '얻기', 가진 것은 최대 레벨 전까지 '강화'가 후보다.
    // 표의 player_level보다 플레이어 레벨이 낮으면 후보에 넣지 않는다. 강한 스킬과 구슬이 처음부터 나오지 않게 한다.
    // 고를 수 있는 것이 적으면 그만큼만 돌려준다.
    public List<Choice> RollChoices(int count)
    {
        candidates.Clear();
        if (attackLevel < table.AttackMaxLevel && IsOpen(table.Attack(attackLevel + 1).playerLevel))
            candidates.Add(new Choice
            {
                kind = Kind.Attack,
                title = "기본 공격",
                tag = LevelTag(attackLevel),
                description = AttackDescription(),
            });

        if (vitalityLevel < table.VitalityMaxLevel)
            candidates.Add(new Choice
            {
                kind = Kind.Vitality,
                title = "생명력",
                tag = LevelTag(vitalityLevel),
                description = VitalityDescription(),
            });

        if (speedLevel < table.SpeedMaxLevel)
            candidates.Add(new Choice
            {
                kind = Kind.Speed,
                title = "이동 속도",
                tag = LevelTag(speedLevel),
                description = SpeedDescription(),
            });

        // 스킬이 하나도 없으면 효과가 없으므로 후보에 넣지 않는다.
        if (cooldownLevel < table.CooldownMaxLevel && HasAnySkill())
            candidates.Add(new Choice
            {
                kind = Kind.Cooldown,
                title = "쿨다운 감소",
                tag = LevelTag(cooldownLevel),
                description = $"모든 스킬 쿨다운\n-{table.Cooldown(cooldownLevel).reduction * 100f:0}% → -{table.Cooldown(cooldownLevel + 1).reduction * 100f:0}%",
            });

        for (int i = 0; i < skillNames.Length; i++)
        {
            SkillDefinition skill = skills.BaseSkill(i);
            int next = skillLevels[i] + 1;
            if (next > table.SkillMaxLevel(skill) || !IsOpen(table.Skill(skill, next).playerLevel)) continue;

            if (skillLevels[i] == 0)
            {
                candidates.Add(new Choice
                {
                    kind = Kind.SkillUnlock, slot = i,
                    title = skillNames[i],
                    tag = "새 스킬",
                    description = UnlockDescription(skill),
                });
            }
            else
            {
                candidates.Add(new Choice
                {
                    kind = Kind.SkillUpgrade, slot = i,
                    title = skillNames[i],
                    tag = LevelTag(skillLevels[i]),
                    description = UpgradeDescription(skill, skillLevels[i]),
                });
            }
        }

        // 앞에서부터 count개 자리에 남은 후보 중 하나를 골라 넣는다 (섞기를 count번만 한다).
        for (int i = 0; i < count && i < candidates.Count; i++)
        {
            int pick = Random.Range(i, candidates.Count);
            (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);
        }
        if (candidates.Count > count) candidates.RemoveRange(count, candidates.Count - count);
        return new List<Choice>(candidates);
    }

    // 일시 정지 화면의 능력치 창에 보일 글. 고른 강화의 레벨과 지금 값을 두 줄씩 적는다. 그림과 색은 화면이 정한다.
    public string Summary()
    {
        Unit unit = player.Unit;
        UpgradeTable.AttackLevel attack = table.Attack(attackLevel);
        var lines = new List<string>
        {
            $"기본 공격 {attackLevel}레벨",
            $"   피해 {unit.AttackDamage:0}, 초당 공격 {attack.orbs / unit.AttackInterval:0.0}번, 구슬 {attack.orbs}개",
            $"생명력 {vitalityLevel}레벨",
            $"   최대 체력 {unit.MaxHp:0}, 초당 회복 {unit.HpRegenPerSecond:0.#}",
            $"이동 속도 {speedLevel}레벨",
            $"   이동 속도 {unit.MoveSpeed:0.0}",
            $"쿨다운 감소 {cooldownLevel}레벨",
            $"   모든 스킬 쿨다운 -{table.Cooldown(cooldownLevel).reduction * 100f:0}%",
        };
        var owned = new List<string>(skillNames.Length);
        for (int i = 0; i < skillNames.Length; i++)
            owned.Add(skillLevels[i] > 0 ? $"{skillNames[i]} {skillLevels[i]}레벨" : $"{skillNames[i]} 없음");
        lines.Add("스킬");
        lines.Add("   " + string.Join(", ", owned));
        return string.Join("\n", lines);
    }

    private bool IsOpen(int playerLevel) => level.Level >= playerLevel;

    private bool HasAnySkill()
    {
        foreach (int skillLevel in skillLevels)
            if (skillLevel > 0) return true;
        return false;
    }

    private static string LevelTag(int level) => $"{level} → {level + 1}레벨";

    private string AttackDescription()
    {
        UpgradeTable.AttackLevel now = table.Attack(attackLevel);
        UpgradeTable.AttackLevel next = table.Attack(attackLevel + 1);
        // 간격(초)보다 '초당 몇 번'이 바로 읽힌다. 구슬이 여럿이면 번갈아 쏘므로 구슬 수를 곱한다.
        string text = $"피해 {now.damage:0} → {next.damage:0}\n" +
                      $"초당 공격 {now.orbs / now.interval:0.0} → {next.orbs / next.interval:0.0}번";
        return next.orbs == now.orbs ? text : $"구슬 {now.orbs} → {next.orbs}개\n{text}"; // 눈에 띄는 변화를 맨 위에 적는다
    }

    private string VitalityDescription()
    {
        float baseHp = player.Unit.Definition.MaxHp;
        UpgradeTable.VitalityLevel now = table.Vitality(vitalityLevel);
        UpgradeTable.VitalityLevel next = table.Vitality(vitalityLevel + 1);
        return $"최대 체력 {baseHp + now.maxHpBonus:0} → {baseHp + next.maxHpBonus:0}\n" +
               $"초당 회복 {now.regen:0.#} → {next.regen:0.#}";
    }

    private string SpeedDescription()
    {
        float baseSpeed = player.Unit.Definition.MoveSpeed;
        float now = baseSpeed * (1f + table.Speed(speedLevel).bonus);
        float next = baseSpeed * (1f + table.Speed(speedLevel + 1).bonus);
        return $"이동 속도 {now:0.0} → {next:0.0}"; // 다른 카드('피해 10 → 13')처럼 지금 값과 다음 값을 적는다
    }

    private static string UnlockDescription(SkillDefinition skill)
    {
        string where;
        switch (skill.AreaCenter)
        {
            case SkillDefinition.Center.Target: where = "가장 가까운 적 둘레"; break;
            case SkillDefinition.Center.Densest: where = "적이 가장 많은 곳"; break;
            default: where = "내 둘레"; break;
        }
        return $"{where} {skill.Radius:0.#}m\n피해 {skill.Amount:0}\n쿨다운 {skill.Cooldown:0.#}초";
    }

    // 이번 레벨에 바뀌는 항목만 적는다 (반경이 그대로면 반경 줄을 뺀다).
    private string UpgradeDescription(SkillDefinition skill, int level)
    {
        UpgradeTable.SkillLevel now = table.Skill(skill, level);
        UpgradeTable.SkillLevel next = table.Skill(skill, level + 1);
        var lines = new List<string>(3);
        if (next.damage != now.damage) lines.Add($"피해 {now.damage:0} → {next.damage:0}");
        if (next.radius != now.radius) lines.Add($"반경 {now.radius:0.#} → {next.radius:0.#}m");
        if (next.cooldown != now.cooldown) lines.Add($"쿨다운 {now.cooldown:0.#} → {next.cooldown:0.#}초");
        return string.Join("\n", lines);
    }

    public void Apply(Choice choice)
    {
        switch (choice.kind)
        {
            case Kind.Attack:
                // Unit은 데이터 값에 더하거나 곱하는 양을 받으므로, 표의 값과 데이터(1레벨 값)의 차이로 바꿔 넣는다
                UpgradeTable.AttackLevel attack = table.Attack(++attackLevel);
                Unit unit = player.Unit;
                unit.AttackDamageBonus = attack.damage - unit.Definition.AttackDamage;
                unit.AttackIntervalScale = attack.interval / unit.Definition.AttackDuration;
                orbs.SetCount(attack.orbs);
                break;

            case Kind.Vitality:
                UpgradeTable.VitalityLevel before = table.Vitality(vitalityLevel);
                UpgradeTable.VitalityLevel after = table.Vitality(++vitalityLevel);
                Unit body = player.Unit;
                body.MaxHpBonus = after.maxHpBonus;
                body.Heal(after.maxHpBonus - before.maxHpBonus); // 늘어난 만큼 지금 체력도 채운다
                body.HpRegenPerSecond = after.regen;
                break;

            case Kind.SkillUnlock:
            case Kind.SkillUpgrade:
                SkillDefinition skill = skills.BaseSkill(choice.slot);
                UpgradeTable.SkillLevel values = table.Skill(skill, ++skillLevels[choice.slot]);
                skills.SetCurrent(choice.slot, skill.CreateLeveled(values.damage, values.radius, values.cooldown));
                break;

            case Kind.Speed:
                player.Unit.MoveSpeedScale = 1f + table.Speed(++speedLevel).bonus;
                break;

            case Kind.Cooldown:
                skills.CooldownScale = 1f - table.Cooldown(++cooldownLevel).reduction;
                break;
        }
    }
}
