using UnityEngine;

// 로직이 모델에 닿는 유일한 통로. 모델 프리팹의 루트에 붙는다.
// 캡슐, Animator 모델, VAT 모델이 각자 이 클래스를 상속해 "어떻게 보일지"만 다르게 구현한다.
public abstract class UnitView : MonoBehaviour
{
    public abstract void SetTeam(Team team);

    public abstract void SetState(UnitState state);
}
