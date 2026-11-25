using UnityEngine;
using UnityEngine.InputSystem;

// 서바이벌 씬의 플레이어. 시작할 때 이 오브젝트에 Unit(아군)을 붙이고, 매 프레임 이동 입력을 Unit.Steer로 넘긴다.
// 입력은 Input System의 Move 동작 하나로 받는다. 에디터의 WASD와 휴대폰의 화면 조이스틱(OnScreenStick)이
// 모두 이 동작에 연결되어 있어, 이 코드는 입력 장치를 구분하지 않는다.
public class PlayerController : MonoBehaviour
{
    [SerializeField] private UnitDefinition definition;
    [Tooltip("InputSystem_Actions의 Player/Move. 값은 길이 0~1의 Vector2다.")]
    [SerializeField] private InputActionReference move;

    private Unit unit;

    private void Awake()
    {
        unit = gameObject.AddComponent<Unit>();
        unit.Init(definition, Team.Ally);
        unit.ControlledByPlayer = true;
    }

    // 액션 에셋의 동작은 켜야 값이 들어온다. 이 오브젝트가 꺼지면 같이 끈다.
    private void OnEnable() => move.action.Enable();
    private void OnDisable() => move.action.Disable();

    private void Update()
    {
        // 카메라는 회전 없이 남쪽에서 내려다보므로, 입력의 위(y)가 화면 위쪽인 월드 +z와 같다.
        Vector2 input = move.action.ReadValue<Vector2>();
        unit.Steer(new Vector3(input.x, 0f, input.y));
    }
}
