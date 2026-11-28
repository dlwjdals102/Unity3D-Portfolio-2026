using UnityEngine;
using UnityEngine.UI;

// 스킬 칸 위에 쿨다운을 덮개로 보여 준다. 덮개 이미지(Filled, Radial 360)의 채움 비율을 남은 쿨다운 비율로 둔다.
// 스킬은 자동으로 나가므로 누르는 버튼이 아니라 표시만 한다. 잠긴 칸은 덮개가 가득 차 어둡게 보인다.
// 정식 UI(SCOPE 8번)를 만들기 전의 최소 표시다. 값이 바뀔 때만 이미지에 넣어 Canvas를 불필요하게 다시 그리지 않는다.
public class SkillButtonView : MonoBehaviour
{
    [SerializeField] private PlayerSkills skills;
    [SerializeField] private int slot;
    [SerializeField] private Image cooldownOverlay;

    private void Update()
    {
        float ratio = skills.CooldownRatio(slot);
        if (!Mathf.Approximately(cooldownOverlay.fillAmount, ratio))
            cooldownOverlay.fillAmount = ratio;
    }
}
