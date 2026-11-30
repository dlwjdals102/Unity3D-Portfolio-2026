using UnityEngine;
using UnityEngine.UI;

// 플레이어 발밑의 체력 막대. 월드에 놓지 않고 화면 UI가 플레이어를 따라가게 해서, 적에 둘러싸여도 가려지지 않고 플레이어의 자리도 알려 준다.
// 카메라(Cinemachine)가 이번 프레임의 자리를 정한 뒤에 따라가야 한 프레임 밀리지 않아서, LateUpdate 중에서도 늦게 실행한다.
[DefaultExecutionOrder(1000)]
public class PlayerHealthBar : MonoBehaviour
{
    // 발보다 카메라 쪽(남쪽)으로 이만큼 내려온 바닥을 막대의 자리로 쓴다 (m)
    private const float GroundOffset = 0.9f;

    [SerializeField] private PlayerController player;
    [SerializeField] private Camera worldCamera;
    [Tooltip("Filled(Horizontal) 이미지. 채움 비율이 남은 체력 비율이다.")]
    [SerializeField] private Image fill;
    [Tooltip("막대 전체. 쓰러지면 감춘다.")]
    [SerializeField] private RectTransform bar;

    private void LateUpdate()
    {
        Unit unit = player.Unit;
        bool visible = !unit.IsDead;
        if (bar.gameObject.activeSelf != visible) bar.gameObject.SetActive(visible);
        if (!visible) return;

        // Overlay Canvas에서는 UI의 position이 화면 픽셀 좌표다
        bar.position = worldCamera.WorldToScreenPoint(unit.transform.position + Vector3.back * GroundOffset);

        float ratio = unit.Hp / unit.MaxHp;
        if (!Mathf.Approximately(fill.fillAmount, ratio)) fill.fillAmount = ratio;
    }
}
