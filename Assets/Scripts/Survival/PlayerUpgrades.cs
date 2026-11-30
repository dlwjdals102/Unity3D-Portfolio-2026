using System.Collections.Generic;
using UnityEngine;

// 레벨업 강화. 기본 공격과 스킬, 생명력마다 레벨을 갖고, 레벨별 값은 강화 표(UpgradeTable)에서 읽는다.
// 1편의 스탯 모디파이어처럼 범용 시스템을 두지 않고, 강화 대상마다 값을 표에 그대로 적는다 (SCOPE '1편과 겹치는 부분').
// 이 장르의 표준대로 새 스킬 얻기와 가진 것 강화를 한 후보에 섞고, 레벨업마다 그중 무작위 셋에서 하나를 고른다 (2026-11-28).
// 레벨업 화면은 RollChoices로 선택지를 받고, 고른 것을 Apply로 적용한다.
public class PlayerUpgrades : MonoBehaviour
{
    public enum Kind { Attack, SkillUnlock, SkillUpgrade, Vitality }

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
    [SerializeField] private UpgradeTable table;
    [Tooltip("화면에 보일 스킬 이름. PlayerSkills 슬롯과 같은 순서")]
    [SerializeField] private string[] skillNames;

    private int attackLevel = 1; // 기본 공격은 처음부터 1레벨
    private int vitalityLevel;   // 0이면 아직 고르지 않음
    private int[] skillLevels;   // 0이면 아직 없는 스킬

    private readonly List<Choice> candidates = new List<Choice>();

    private void Awake() => skillLevels = new int[skillNames.Length];

    // 고를 수 있는 것 중 count개를 무작위로 뽑는다. 아직 없는 스킬은 '얻기', 가진 것은 최대 레벨 전까지 '강화'가 후보다.
    // 고를 수 있는 것이 적으면 그만큼만 돌려준다.
    public List<Choice> RollChoices(int count)
    {
        candidates.Clear();
        if (attackLevel < table.AttackMaxLevel)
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

        for (int i = 0; i < skillNames.Length; i++)
        {
            if (skillLevels[i] == 0)
            {
                candidates.Add(new Choice
                {
                    kind = Kind.SkillUnlock, slot = i,
                    title = skillNames[i],
                    tag = "새 스킬",
                    description = UnlockDescription(skills.BaseSkill(i)),
                });
            }
            else if (skillLevels[i] < table.SkillMaxLevel(skills.BaseSkill(i)))
            {
                candidates.Add(new Choice
                {
                    kind = Kind.SkillUpgrade, slot = i,
                    title = skillNames[i],
                    tag = LevelTag(skillLevels[i]),
                    description = UpgradeDescription(skills.BaseSkill(i), skillLevels[i]),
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

    private static string LevelTag(int level) => $"{level} → {level + 1}레벨";

    private string AttackDescription()
    {
        UpgradeTable.AttackLevel now = table.Attack(attackLevel);
        UpgradeTable.AttackLevel next = table.Attack(attackLevel + 1);
        return $"피해 {now.damage:0} → {next.damage:0}\n" +
               $"공격 간격 {now.interval:0.00} → {next.interval:0.00}초";
    }

    private string VitalityDescription()
    {
        float baseHp = player.Unit.Definition.MaxHp;
        UpgradeTable.VitalityLevel now = table.Vitality(vitalityLevel);
        UpgradeTable.VitalityLevel next = table.Vitality(vitalityLevel + 1);
        return $"최대 체력 {baseHp + now.maxHpBonus:0} → {baseHp + next.maxHpBonus:0}\n" +
               $"초당 회복 {now.regen:0.#} → {next.regen:0.#}";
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
                UpgradeTable.SkillLevel level = table.Skill(skill, ++skillLevels[choice.slot]);
                skills.SetCurrent(choice.slot, skill.CreateLeveled(level.damage, level.radius, level.cooldown));
                break;
        }
    }
}
