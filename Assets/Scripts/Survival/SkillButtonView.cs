using UnityEngine;
using UnityEngine.UI;

// 스킬 칸. 얻은 스킬의 그림을 보이고, 그 위에 쿨다운을 덮개로 보여 준다. 덮개 이미지(Filled, Radial 360)의 채움 비율을 남은 쿨다운 비율로 둔다.
// 스킬은 자동으로 나가므로 누르는 버튼이 아니라 표시만 한다. 잠긴 칸은 그림 없이 어두운 빈칸이다.
// 값이 바뀔 때만 이미지에 넣어 Canvas를 불필요하게 다시 그리지 않는다.
public class SkillButtonView : MonoBehaviour
{
    [SerializeField] private PlayerSkills skills;
    [SerializeField] private int slot;
    [SerializeField] private Image icon;
    [SerializeField] private Image cooldownOverlay;

    private void Update()
    {
        bool unlocked = skills.IsUnlocked(slot);
        if (icon.enabled != unlocked) icon.enabled = unlocked;

        float ratio = unlocked ? skills.CooldownRatio(slot) : 0f;
        if (!Mathf.Approximately(cooldownOverlay.fillAmount, ratio))
            cooldownOverlay.fillAmount = ratio;
    }
}
