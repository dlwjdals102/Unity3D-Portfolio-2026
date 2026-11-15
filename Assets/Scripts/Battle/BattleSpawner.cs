using UnityEngine;

// 전투 시작 시 양 진영 유닛을 격자 대형으로 배치한다.
// 아군은 z 음수 쪽, 적군은 z 양수 쪽에 서서 중앙선을 바라본다.
public class BattleSpawner : MonoBehaviour
{
    [Tooltip("배치할 유닛 종류. 순서대로 돌아가며 섞어 배치한다.")]
    [SerializeField] private UnitDefinition[] unitTypes;
    [SerializeField] private int unitsPerTeam = 50;
    [SerializeField] private int columns = 10;
    [SerializeField] private float spacing = 1.5f;
    [Tooltip("중앙선(z=0)에서 각 진영 첫 줄까지의 거리")]
    [SerializeField] private float frontLineDistance = 10f;

    private void Start()
    {
        Spawn(Team.Ally, -1f);
        Spawn(Team.Enemy, 1f);
    }

    // side: 아군 -1, 적군 +1. 중앙선에서 어느 쪽으로 줄을 세울지 정한다.
    private void Spawn(Team team, float side)
    {
        Quaternion facingCenter = Quaternion.LookRotation(new Vector3(0f, 0f, -side));

        for (int i = 0; i < unitsPerTeam; i++)
        {
            int row = i / columns;
            int column = i % columns;
            float x = (column - (columns - 1) * 0.5f) * spacing; // 가로 중앙 정렬
            float z = side * (frontLineDistance + row * spacing);

            // 기준 버전: 유닛 프리팹 없이 빈 오브젝트에 Unit 을 붙인다. 모델은 Unit.Init 이 데이터에서 만든다.
            var unitObject = new GameObject($"{team}_{i}");
            unitObject.transform.SetPositionAndRotation(new Vector3(x, 0f, z), facingCenter);
            unitObject.AddComponent<Unit>().Init(unitTypes[i % unitTypes.Length], team);
        }
    }
}
