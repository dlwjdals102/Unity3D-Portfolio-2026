using System.Collections.Generic;
using UnityEngine;

// 레벨업 화면. 레벨이 오르면 게임을 멈추고 선택지(새 스킬 얻기, 가진 것 강화)를 카드로 보여 준다.
// 한 번에 여러 레벨이 오르면 하나를 고를 때마다 다음 선택지를 이어서 보여 준다.
public class LevelUpScreen : MonoBehaviour
{
    private const float ChoiceSpacing = 440f; // 카드 사이 간격 (기준 해상도 1920 × 1080). 카드 네 장(너비 410)이 화면에 들어간다

    // 강화 대상마다의 그림과 색
    [System.Serializable]
    private struct Style
    {
        public Sprite icon;
        public Color color;
    }

    [SerializeField] private PlayerLevel level;
    [SerializeField] private PlayerUpgrades upgrades;

    [Header("선택 화면")]
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private LevelUpCard[] cards;

    [Header("그림과 색")]
    [SerializeField] private Style attackStyle;
    [SerializeField] private Style vitalityStyle;
    [SerializeField] private Style speedStyle;
    [SerializeField] private Style cooldownStyle;
    [Tooltip("PlayerSkills 슬롯과 같은 순서")]
    [SerializeField] private Style[] skillStyles;

    private List<PlayerUpgrades.Choice> shown;
    private int pending; // 아직 고르지 않은 레벨업 수

    // 선택 화면이 열려 있는가. 스테이지 결과 화면은 이것이 닫힌 뒤에 뜬다.
    public bool IsOpen => choicePanel.activeSelf;

    private void Awake()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i; // 람다가 반복 변수 대신 이 값을 붙잡게 한다
            cards[i].Button.onClick.AddListener(() => Choose(index));
        }
        choicePanel.SetActive(false);
    }

    private void OnEnable() => level.LeveledUp += OnLeveledUp;
    private void OnDisable() => level.LeveledUp -= OnLeveledUp;

    private void OnLeveledUp(int newLevel)
    {
        pending++;
        if (!choicePanel.activeSelf) ShowNext();
    }

    private void ShowNext()
    {
        shown = upgrades.RollChoices(cards.Length);
        if (shown.Count == 0)
        {
            // 모두 최대 레벨이라 고를 것이 없다
            pending = 0;
            Close();
            return;
        }

        for (int i = 0; i < cards.Length; i++)
        {
            bool used = i < shown.Count;
            cards[i].gameObject.SetActive(used);
            if (!used) continue;

            Style style = StyleOf(shown[i]);
            cards[i].Show(shown[i], style.icon, style.color);

            // 보이는 카드만 가운데를 기준으로 고르게 놓는다 (둘이면 왼쪽으로 치우치지 않게).
            var rect = (RectTransform)cards[i].transform;
            rect.anchoredPosition = new Vector2((i - (shown.Count - 1) * 0.5f) * ChoiceSpacing, rect.anchoredPosition.y);
        }
        choicePanel.SetActive(true);
        Time.timeScale = 0f; // 고르는 동안 전투를 멈춘다. UI는 멈춘 시간과 상관없이 동작한다
    }

    private Style StyleOf(PlayerUpgrades.Choice choice)
    {
        switch (choice.kind)
        {
            case PlayerUpgrades.Kind.Attack: return attackStyle;
            case PlayerUpgrades.Kind.Vitality: return vitalityStyle;
            case PlayerUpgrades.Kind.Speed: return speedStyle;
            case PlayerUpgrades.Kind.Cooldown: return cooldownStyle;
            default: return skillStyles[choice.slot];
        }
    }

    private void Choose(int index)
    {
        upgrades.Apply(shown[index]);
        pending--;
        if (pending > 0) ShowNext();
        else Close();
    }

    private void Close()
    {
        choicePanel.SetActive(false);
        Time.timeScale = 1f;
    }

    // 씬을 벗어나며 멈춘 채로 남지 않게 한다.
    private void OnDestroy() => Time.timeScale = 1f;
}
