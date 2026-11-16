using Unity.Profiling;
using UnityEngine;

// 전투 시작 시 양 진영 유닛을 격자 대형으로 배치하고, 죽은 만큼 후방에 보충해 진영당 유닛 수를 유지한다.
// 아군은 z 음수 쪽, 적군은 z 양수 쪽에 서서 중앙선을 바라본다. 전선은 x 축(가로 화면의 긴 쪽)을 따라 생긴다.
public class BattleSpawner : MonoBehaviour
{
    [Tooltip("배치할 유닛 종류. 순서대로 돌아가며 섞어 배치한다.")]
    [SerializeField] private UnitDefinition[] unitTypes;
    [SerializeField] private int unitsPerTeam = 250;
    [SerializeField] private int columns = 25;
    [SerializeField] private float spacing = 1.5f;
    [Tooltip("중앙선(z=0)에서 각 진영 첫 줄까지의 거리")]
    [SerializeField] private float frontLineDistance = 10f;

    [Header("측정 재현성")]
    [Tooltip("같은 시드면 시작 배치와 보충 위치가 매번 같다")]
    [SerializeField] private int seed = 12345;
    [Tooltip("격자 위치에 더하는 흔들림의 최대값 (±)")]
    [SerializeField] private float jitter = 0.3f;

    // UnityEngine.Random은 전역 상태라 다른 코드가 쓰면 뽑히는 순서가 바뀐다. 생성기 전용 난수를 따로 둔다.
    private System.Random random;
    private int spawnedCount;

    private void OnEnable() => Unit.Died += OnUnitDied;
    private void OnDisable() => Unit.Died -= OnUnitDied;

    private void Start()
    {
        random = new System.Random(seed);

        for (int i = 0; i < unitsPerTeam; i++)
            SpawnInFormation(Team.Ally, i);
        for (int i = 0; i < unitsPerTeam; i++)
            SpawnInFormation(Team.Enemy, i);
    }

    private void SpawnInFormation(Team team, int index)
    {
        int row = index / columns;
        int column = index % columns;
        float x = (column - (columns - 1) * 0.5f) * spacing + RandomJitter();
        float z = Side(team) * (frontLineDistance + row * spacing) + RandomJitter();
        Spawn(unitTypes[index % unitTypes.Length], team, new Vector3(x, 0f, z));
    }

    // 죽은 유닛과 같은 종류를 그 진영 대형의 맨 뒤 줄에 보충한다. 진영 구성 비율이 유지된다.
    private void OnUnitDied(Unit dead)
    {
        int rows = Mathf.CeilToInt((float)unitsPerTeam / columns);
        float halfWidth = (columns - 1) * 0.5f * spacing;
        float x = (float)(random.NextDouble() * 2.0 - 1.0) * halfWidth;
        float z = Side(dead.Team) * (frontLineDistance + rows * spacing) + RandomJitter();
        Spawn(dead.Definition, dead.Team, new Vector3(x, 0f, z));
    }

    // 보충 생성 비용(Instantiate, 모델 생성)을 프로파일러에서 따로 보기 위한 이름표.
    private static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("BattleSpawner.Spawn");

    private void Spawn(UnitDefinition definition, Team team, Vector3 position)
    {
        using var marker = SpawnMarker.Auto();
        // 기준 버전: 유닛 프리팹 없이 빈 오브젝트에 Unit을 붙인다. 모델은 Unit.Init이 데이터에서 만든다.
        var unitObject = new GameObject($"{team}_{spawnedCount++}");
        unitObject.transform.SetPositionAndRotation(position, Quaternion.LookRotation(new Vector3(0f, 0f, -Side(team))));
        unitObject.AddComponent<Unit>().Init(definition, team);
    }

    // 아군 -1, 적군 +1. 중앙선에서 어느 쪽에 설지 정한다.
    private static float Side(Team team) => team == Team.Ally ? -1f : 1f;

    private float RandomJitter() => (float)(random.NextDouble() * 2.0 - 1.0) * jitter;
}
