// 유닛이 View에 알리는 상태. 로직은 이 값만 넘기고, 어떻게 보일지는 View가 정한다.
public enum UnitState
{
    Idle,
    Move,
    Attack,
    Dead,
    Skill,   // 번호가 컨트롤러 조건과 구운 클립 순서로 쓰이므로 새 상태는 뒤에 붙인다
}

public enum Team
{
    Ally,
    Enemy,
}
