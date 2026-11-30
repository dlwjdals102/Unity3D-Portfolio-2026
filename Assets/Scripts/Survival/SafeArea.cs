using UnityEngine;
using Screen = UnityEngine.Device.Screen; // 휴대폰에서는 UnityEngine.Screen과 같고, Device Simulator에서는 흉내 낸 값을 준다

// 이 오브젝트의 크기를 카메라 구멍과 둥근 모서리를 뺀 영역(Screen.safeArea)에 맞춘다. 전투 중 보는 UI를 이 아래에 둔다.
// 화면 전체를 덮는 어두운 배경(레벨업, 결과)은 이 밖에 둔다.
// 부모가 화면 전체 크기(Canvas 바로 아래)여야 한다. 앵커를 화면에 대한 비율로 정하므로 CanvasScaler의 배율과 상관없이 맞는다.
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private Rect appliedArea;
    private Vector2Int appliedScreen;

    // 휴대폰을 뒤집으면(왼쪽 가로 ↔ 오른쪽 가로) 구멍의 자리가 바뀌어, 값이 바뀌었는지 매 프레임 본다.
    private void Update()
    {
        Rect area = Screen.safeArea;
        var screen = new Vector2Int(Screen.width, Screen.height);
        if (area == appliedArea && screen == appliedScreen) return;

        appliedArea = area;
        appliedScreen = screen;
        Apply((RectTransform)transform, area, screen);
    }

    private static void Apply(RectTransform rect, Rect area, Vector2 screen)
    {
        if (screen.x <= 0f || screen.y <= 0f) return;
        rect.anchorMin = area.min / screen;
        rect.anchorMax = area.max / screen;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
