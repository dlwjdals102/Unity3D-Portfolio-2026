using UnityEngine;

// 로직이 모델에 닿는 유일한 통로. 모델 프리팹의 루트에 붙는다.
// 캡슐, Animator 모델, VAT 모델이 각자 이 클래스를 상속해 '어떻게 보일지'만 다르게 구현한다.
public abstract class UnitView : MonoBehaviour
{
    public abstract void SetTeam(Team team);

    public abstract void SetState(UnitState state);

    // 같은 상태의 동작을 처음부터 다시 재생한다. 반복하지 않는 공격 클립을 쏠 때마다 다시 보여 줄 때 쓴다.
    // 기본은 SetState를 다시 부른다. BoneAnimView는 SetState가 늘 클립을 처음부터 시작하므로 이것으로 충분하다.
    public virtual void Replay(UnitState state) => SetState(state);

    // 모델 색에 곱할 색. 같은 모델로 다른 적을 구분할 때 쓴다 (UnitDefinition.Tint). 기본은 아무것도 하지 않는다.
    public virtual void SetTint(Color tint) { }
}
