using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 레벨업 선택지 카드 한 장. 무엇을 보일지는 LevelUpScreen이 정하고, 이 코드는 그림, 표시, 글자를 채우기만 한다.
public class LevelUpCard : MonoBehaviour
{
    private static readonly Color NewTagColor = new Color(1f, 0.82f, 0.25f);
    private static readonly Color NewTagTextColor = new Color(0.15f, 0.1f, 0f);
    private static readonly Color LevelTagColor = new Color(1f, 1f, 1f, 0.14f);

    [SerializeField] private Button button;
    [Tooltip("카드 위쪽의 색 띠")]
    [SerializeField] private Image accent;
    [SerializeField] private Image icon;
    [SerializeField] private Image tagBackground;
    [SerializeField] private TMP_Text tagText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    public Button Button => button;

    public void Show(PlayerUpgrades.Choice choice, Sprite sprite, Color color)
    {
        accent.color = color;
        icon.sprite = sprite;
        icon.color = color;

        // 새로 얻는 스킬은 노란 표시로 눈에 띄게 한다
        bool isNew = choice.kind == PlayerUpgrades.Kind.SkillUnlock;
        tagBackground.color = isNew ? NewTagColor : LevelTagColor;
        tagText.color = isNew ? NewTagTextColor : Color.white;
        tagText.text = choice.tag;

        titleText.text = choice.title;
        descriptionText.text = choice.description;
    }
}
