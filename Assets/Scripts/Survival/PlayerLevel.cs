using UnityEngine;

// 플레이어의 경험치와 레벨. 적이 쓰러질 때마다 그 적의 경험치(UnitDefinition.Experience)가 바로 들어온다.
// 경험치가 다음 레벨에 필요한 값을 넘으면 레벨을 올리고 알린다. 한 번에 많이 들어오면 여러 레벨이 오를 수 있어,
// 오를 때마다 따로 알린다 (선택 화면이 그 수만큼 뜬다).
public class PlayerLevel : MonoBehaviour
{
    [Tooltip("1레벨에서 2레벨로 가는 데 필요한 경험치")]
    [SerializeField] private int firstLevelExperience = 5;
    [Tooltip("레벨마다 필요한 경험치가 늘어나는 양")]
    [SerializeField] private int experienceGrowth = 3;

    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }  // 지금 레벨에서 모은 경험치
    public int Required => firstLevelExperience + experienceGrowth * (Level - 1);

    public event System.Action<int> LeveledUp;   // 새 레벨

    private void OnEnable() => Unit.Died += OnUnitDied;
    private void OnDisable() => Unit.Died -= OnUnitDied;

    private void OnUnitDied(Unit dead)
    {
        if (dead.Team == Team.Enemy) Add(dead.Definition.Experience);
    }

    public void Add(int amount)
    {
        Experience += amount;
        while (Experience >= Required)
        {
            Experience -= Required;
            Level++;
            LeveledUp?.Invoke(Level);
        }
    }
}
