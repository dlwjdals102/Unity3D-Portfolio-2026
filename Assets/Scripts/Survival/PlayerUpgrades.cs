using System.Collections.Generic;
using UnityEngine;

// 레벨업 강화. 기본 공격과 스킬마다 레벨을 갖고, 레벨이 오를 때마다 정해진 양만큼 수치를 올린다 (레벨별 수치 표).
// 1편의 스탯 모디파이어처럼 범용 시스템을 두지 않고, 강화 대상과 늘어나는 양을 이 표에 바로 적는다 (SCOPE '1편과 겹치는 부분').
// 이 장르의 표준대로 새 스킬 얻기와 가진 것 강화를 한 후보에 섞고, 레벨업마다 그중 무작위 셋에서 하나를 고른다 (2026-11-28).
// 레벨업 화면은 RollChoices로 선택지를 받고, 고른 것을 Apply로 적용한다.
public class PlayerUpgrades : MonoBehaviour
{
    public enum Kind { Attack, SkillUnlock, SkillUpgrade, Vitality }

    public struct Choice
    {
        public Kind kind;
        public int slot;          // 스킬이면 PlayerSkills의 슬롯 번호
        public string title;      // 예: "회전베기 얻기", "기본 공격 3레벨"
        public string description;
    }

    [System.Serializable]
    private struct SkillTrack
    {
        public string displayName;
        [Tooltip("레벨마다 더하는 피해 또는 회복량")]
        public float amountPerLevel;
        [Tooltip("레벨마다 더하는 반경(m)")]
        public float radiusPerLevel;
        [Tooltip("레벨마다 줄이는 쿨다운(초)")]
        public float cooldownPerLevel;
    }

    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerSkills skills;
    [SerializeField] private int maxLevel = 5;

    [Header("기본 공격 (처음부터 1레벨)")]
    [SerializeField] private float attackDamagePerLevel = 3f;
    [Tooltip("레벨마다 공격 간격에 곱하는 값")]
    [SerializeField] private float attackIntervalScalePerLevel = 0.9f;

    [Header("스킬 (PlayerSkills 슬롯과 같은 순서. 얻기 전에는 0레벨)")]
    [SerializeField] private SkillTrack[] skillTracks;

    [Header("생명력 패시브 (처음에는 0레벨). 회복 스킬이 없어 버티는 힘을 여기서 얻는다")]
    [SerializeField] private float maxHpPerLevel = 10f;
    [SerializeField] private float regenPerLevel = 0.5f;

    private int attackLevel = 1;
    private int vitalityLevel;
    private int[] skillLevels;

    private readonly List<Choice> candidates = new List<Choice>();

    private void Awake() => skillLevels = new int[skillTracks.Length];

    // 고를 수 있는 것 중 count개를 무작위로 뽑는다. 아직 없는 스킬은 '얻기', 가진 것은 최대 레벨 전까지 '강화'가 후보다.
    // 고를 수 있는 것이 적으면 그만큼만 돌려준다.
    public List<Choice> RollChoices(int count)
    {
        candidates.Clear();
        if (attackLevel < maxLevel)
            candidates.Add(new Choice
            {
                kind = Kind.Attack,
                title = $"기본 공격 {attackLevel + 1}레벨",
                description = $"피해 +{attackDamagePerLevel}, 공격 간격 -{(1f - attackIntervalScalePerLevel) * 100f:0}%",
            });

        if (vitalityLevel < maxLevel)
            candidates.Add(new Choice
            {
                kind = Kind.Vitality,
                title = $"생명력 {vitalityLevel + 1}레벨",
                description = $"최대 체력 +{maxHpPerLevel:0}, 초당 회복 +{regenPerLevel:0.#}",
            });

        for (int i = 0; i < skillTracks.Length; i++)
        {
            SkillTrack track = skillTracks[i];
            if (skillLevels[i] == 0)
            {
                SkillDefinition skill = skills.BaseSkill(i);
                candidates.Add(new Choice
                {
                    kind = Kind.SkillUnlock, slot = i,
                    title = $"{track.displayName} 얻기",
                    description = $"수치 {skill.Amount:0}, 반경 {skill.Radius:0.#}m, 쿨다운 {skill.Cooldown:0.#}초",
                });
            }
            else if (skillLevels[i] < maxLevel)
            {
                candidates.Add(new Choice
                {
                    kind = Kind.SkillUpgrade, slot = i,
                    title = $"{track.displayName} {skillLevels[i] + 1}레벨",
                    description = UpgradeDescription(track),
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

    // 레벨마다 늘어나는 항목만 적는다 (치유처럼 반경이 늘지 않으면 "반경 +0m"를 빼려고).
    private static string UpgradeDescription(SkillTrack track)
    {
        var parts = new List<string>(3);
        if (track.amountPerLevel != 0f) parts.Add($"수치 +{track.amountPerLevel:0}");
        if (track.radiusPerLevel != 0f) parts.Add($"반경 +{track.radiusPerLevel:0.#}m");
        if (track.cooldownPerLevel != 0f) parts.Add($"쿨다운 -{track.cooldownPerLevel:0.#}초");
        return string.Join(", ", parts);
    }

    public void Apply(Choice choice)
    {
        switch (choice.kind)
        {
            case Kind.Attack:
                attackLevel++;
                Unit unit = player.Unit;
                unit.AttackDamageBonus += attackDamagePerLevel;
                unit.AttackIntervalScale *= attackIntervalScalePerLevel;
                break;

            case Kind.Vitality:
                vitalityLevel++;
                Unit body = player.Unit;
                body.MaxHpBonus += maxHpPerLevel;
                body.Heal(maxHpPerLevel); // 늘어난 만큼 지금 체력도 채운다
                body.HpRegenPerSecond += regenPerLevel;
                break;

            case Kind.SkillUnlock:
            case Kind.SkillUpgrade:
                int level = ++skillLevels[choice.slot];
                SkillTrack track = skillTracks[choice.slot];
                int extra = level - 1; // 1레벨이 원본 값이다
                skills.SetCurrent(choice.slot, skills.BaseSkill(choice.slot).CreateLeveled(
                    track.amountPerLevel * extra, track.radiusPerLevel * extra, track.cooldownPerLevel * extra));
                break;
        }
    }
}
