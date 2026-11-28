using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 화면 위쪽의 경험치 막대와 레벨 표시. 값이 바뀔 때만 UI에 넣어 Canvas를 불필요하게 다시 그리지 않는다.
// 정식 UI(SCOPE 8번)를 만들기 전의 최소 표시다.
public class LevelHud : MonoBehaviour
{
    [SerializeField] private PlayerLevel level;
    [Tooltip("Filled(Horizontal) 이미지. 채움 비율이 지금 레벨에서 모은 경험치 비율이다.")]
    [SerializeField] private Image experienceFill;
    [SerializeField] private TMP_Text levelText;

    private int shownLevel = -1;
    private int shownExperience = -1;

    private void Update()
    {
        if (level.Level == shownLevel && level.Experience == shownExperience) return;

        shownLevel = level.Level;
        shownExperience = level.Experience;
        experienceFill.fillAmount = (float)level.Experience / level.Required;
        levelText.text = $"Lv {level.Level}";
    }
}
