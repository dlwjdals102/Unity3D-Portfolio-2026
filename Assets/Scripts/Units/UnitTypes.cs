// 유닛이 View에 알리는 상태. 로직은 이 값만 넘기고, 어떻게 보일지는 View가 정한다.
public enum UnitState
{
    Idle,
    Move,
    Attack,
    Dead,
    Skill,   // experiments/12. 뒤에 붙여 기존 번호(컨트롤러 조건, 구운 클립 순서)를 바꾸지 않는다
}

public enum Team
{
    Ally,
    Enemy,
}
