using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;

// 화면 왼쪽 영역에서 누른 곳에 조이스틱을 옮긴다. 밀어낸 방향과 정도는 공식 OnScreenStick이 계산하므로 눌림을 넘겨 주기만 한다.
// OnScreenStick에도 누른 곳을 중심으로 쓰는 설정(Exact Position With Dynamic Origin)이 있지만,
// 손잡이만 옮기고 바탕은 남으며, 누를 수 있는 영역이 손잡이 둘레의 원이라 쓰지 않았다 (experiments/14).
// 이 오브젝트에는 눌림을 받을 투명한 Image가 있어야 하고, 손잡이의 Raycast Target은 꺼 둔다.
public class FloatingJoystick : MonoBehaviour,
    IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const int NoPointer = int.MinValue;

    [Tooltip("조이스틱 바탕. 손잡이가 이 아래에 있다.")]
    [SerializeField] private RectTransform stickBase;
    [SerializeField] private OnScreenStick stick;

    private Vector2 restPosition;          // 손을 떼면 돌아갈 자리
    private int activePointer = NoPointer; // 지금 조이스틱을 쓰는 손가락

    private void Awake() => restPosition = stickBase.anchoredPosition;

    // UI 끌기는 기본으로 몇 픽셀 움직여야 시작된다. 조이스틱은 조금만 밀어도 바로 반응하게 한다.
    public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activePointer != NoPointer) return; // 두 번째 손가락은 무시한다

        activePointer = eventData.pointerId;
        stickBase.position = eventData.position; // Overlay Canvas에서는 UI의 position이 화면 픽셀 좌표다
        stick.OnPointerDown(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (eventData.pointerId == activePointer) stick.OnDrag(eventData);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.pointerId != activePointer) return;

        activePointer = NoPointer;
        stick.OnPointerUp(eventData);
        stickBase.anchoredPosition = restPosition;
    }
}
