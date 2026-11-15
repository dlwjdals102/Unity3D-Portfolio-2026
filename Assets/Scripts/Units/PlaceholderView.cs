using UnityEngine;

// 에셋이 오기 전까지 쓰는 캡슐 모델용 View.
// 진영은 머티리얼로, 상태는 자세(높이·크기·기울기)로 구분한다. 매 프레임 하는 일은 없다.
// 캡슐 크기(높이 2, 반지름 0.5)를 전제로 한 값이 들어 있다. 이 클래스는 캡슐 전용이다.
public class PlaceholderView : UnitView
{
    [SerializeField] private Renderer body;
    [SerializeField] private Material allyMaterial;
    [SerializeField] private Material enemyMaterial;

    private static readonly Vector3 StandPosition = new Vector3(0f, 1f, 0f);       // 발이 바닥(y=0)에 닿는 높이
    private static readonly Vector3 AttackPosition = new Vector3(0f, 0.85f, 0f);   // 납작해진 만큼 내려서 발을 바닥에 붙인다
    private static readonly Vector3 AttackScale = new Vector3(1.15f, 0.85f, 1.15f);
    private static readonly Vector3 DeadPosition = new Vector3(0f, 0.5f, 0f);      // 누운 캡슐의 중심 높이 = 반지름
    private static readonly Quaternion DeadRotation = Quaternion.Euler(90f, 0f, 0f);

    public override void SetTeam(Team team)
    {
        // sharedMaterial: 모든 유닛이 같은 머티리얼 에셋을 함께 쓴다.
        // .material 을 쓰면 유닛마다 사본이 만들어져 배칭에서 서로 묶이지 못하고, 사본은 직접 지우지 않으면 메모리에 남는다.
        body.sharedMaterial = team == Team.Ally ? allyMaterial : enemyMaterial;
    }

    public override void SetState(UnitState state)
    {
        switch (state)
        {
            case UnitState.Attack:
                SetPose(AttackPosition, Quaternion.identity, AttackScale);
                break;
            case UnitState.Dead:
                SetPose(DeadPosition, DeadRotation, Vector3.one);
                break;
            default: // Idle, Move 는 캡슐로는 구분하지 않는다. 움직이는지는 위치 변화로 보인다.
                SetPose(StandPosition, Quaternion.identity, Vector3.one);
                break;
        }
    }

    private void SetPose(Vector3 position, Quaternion rotation, Vector3 scale)
    {
        Transform t = body.transform;
        t.SetLocalPositionAndRotation(position, rotation);
        t.localScale = scale;
    }
}
