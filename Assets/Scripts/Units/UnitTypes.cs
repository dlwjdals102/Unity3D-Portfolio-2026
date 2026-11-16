// 유닛이 View에 알리는 상태. 로직은 이 값만 넘기고, 어떻게 보일지는 View가 정한다.
public enum UnitState
{
    Idle,
    Move,
    Attack,
    Dead,
}

public enum Team
{
    Ally,
    Enemy,
}
