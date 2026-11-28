using UnityEngine;

// Animator를 쓰는 실제 캐릭터 모델용 View.
// 상태를 Animator의 정수 파라미터 `State`로 넘긴다. 값은 UnitState와 같다 (Idle=0, Move=1, Attack=2, Dead=3, Skill=4).
// 컨트롤러는 Any State에서 각 상태로 가는 전이를 'State == 값' 조건으로 가진다.
// 상태별 클립은 컨트롤러가 정하고, 캐릭터마다 다른 클립은 Animator Override Controller로 바꿔 끼운다 (DESIGN.md 3번).
public class AnimatorView : UnitView
{
    // 파라미터 이름을 숫자(해시)로 한 번만 바꿔 둔다. SetInteger에 문자열을 넘기면 호출마다 변환한다.
    private static readonly int StateParameter = Animator.StringToHash("State");

    [SerializeField] private Animator animator;
    [Tooltip("진영 색을 입힐 몸 부위들. KayKit 캐릭터는 부위마다 렌더러가 따로 있고 머티리얼은 하나를 같이 쓴다.")]
    [SerializeField] private Renderer[] bodyRenderers;
    [SerializeField] private Material allyMaterial;
    [SerializeField] private Material enemyMaterial;

    public override void SetTeam(Team team)
    {
        Material material = team == Team.Ally ? allyMaterial : enemyMaterial;
        foreach (Renderer body in bodyRenderers)
            body.sharedMaterial = material; // PlaceholderView와 같은 이유로 sharedMaterial
    }

    public override void SetState(UnitState state)
    {
        animator.SetInteger(StateParameter, (int)state);
    }

    // 파라미터에 같은 값을 넣으면 전이가 일어나지 않는다. 상태를 이름으로 처음부터 재생한다.
    // 컨트롤러의 상태 이름은 UnitState 이름과 같다 (BoneAnimationBaker의 StateOrder와 같은 약속).
    public override void Replay(UnitState state)
    {
        animator.SetInteger(StateParameter, (int)state);
        animator.Play(state.ToString(), 0, 0f);
    }
}
