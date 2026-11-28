using Unity.Profiling;
using UnityEngine;

// 서바이벌 씬의 적 생성기. 플레이어 둘레의 화면 바로 밖 원 위에 적을 만들고, 모두 플레이어를 쫓게 한다.
// 초당 생성 수는 시작 값에서 끝 값까지 시간에 따라 늘리고, 살아 있는 적은 최대치를 넘기지 않는다.
// 생성 시간은 스테이지가 바뀌어도 이어서 센다. 그래서 뒤 스테이지일수록 많이 나온다.
// 스테이지별 적 구성은 SCOPE 12번에서 데이터로 옮긴다. 지금은 종류를 돌아가며 만든다.
// 언제 만들지(스테이지 진행 중인가)는 SurvivalGame이 Spawning으로 정한다.
public class SurvivalSpawner : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [Tooltip("만들 적 종류. 순서대로 돌아가며 만든다.")]
    [SerializeField] private UnitDefinition[] enemyTypes;

    [Tooltip("살아 있는 적의 최대 수. 목표 수치(500마리)와 같다.")]
    [SerializeField] private int maxAlive = 500;
    [Tooltip("시작할 때의 초당 생성 수")]
    [SerializeField] private float startRate = 2f;
    [Tooltip("rampSeconds가 지난 뒤의 초당 생성 수")]
    [SerializeField] private float endRate = 30f;
    [Tooltip("시작 값에서 끝 값까지 늘리는 시간. 스테이지 다섯 개를 합친 한 판 길이(450초)와 같게 둔다.")]
    [SerializeField] private float rampSeconds = 450f;

    [Tooltip("플레이어에서 생성 위치까지의 거리. 카메라(위 15m, 뒤 12.5m)에서 화면 가로 반폭이 약 25m라 그 바로 밖이다.")]
    [SerializeField] private float spawnRadius = 30f;

    // 원 위의 점이 전장 밖이면 다른 방향을 다시 뽑는 횟수. 플레이어가 모서리에 있어도 원의 1/4은 전장 안에 있다.
    private const int SpawnTries = 8;

    private static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("SurvivalSpawner.Spawn");

    private float elapsed;
    private float spawnBudget; // 쌓인 생성 몫. 1이 될 때마다 하나 만든다
    private int alive;
    private int nextType;

    // 스테이지 진행 중에만 켠다. 꺼져 있는 동안은 생성 시간도 흐르지 않는다.
    public bool Spawning { get; set; }

    private void OnEnable() => Unit.Died += OnUnitDied;
    private void OnDisable() => Unit.Died -= OnUnitDied;

    private void OnUnitDied(Unit dead)
    {
        if (dead.Team == Team.Enemy) alive--;
    }

    private void Update()
    {
        if (!Spawning || player.Unit == null || player.Unit.IsDead) return;

        elapsed += Time.deltaTime;
        float rate = Mathf.Lerp(startRate, endRate, elapsed / rampSeconds);
        spawnBudget += rate * Time.deltaTime;

        while (spawnBudget >= 1f && alive < maxAlive)
        {
            Spawn(enemyTypes[nextType]);
            nextType = (nextType + 1) % enemyTypes.Length;
            spawnBudget -= 1f;
        }

        // 최대치에 막혀 있는 동안 몫이 쌓이면, 자리가 나는 순간 한꺼번에 몰려 생긴다. 한 마리 몫까지만 남긴다.
        spawnBudget = Mathf.Min(spawnBudget, 1f);
    }

    // 스테이지가 끝나면 남은 적을 지운다. 쓰러뜨린 것이 아니므로 경험치를 주지 않게 Died를 알리지 않고 바로 지운다.
    // Destroy는 프레임 끝에 일어나고, 그때 Unit.OnDestroy가 Alive 목록에서 뺀다. 그래서 훑는 동안에는 목록이 바뀌지 않는다.
    // 쓰러지는 중인 적(이미 Alive에서 빠짐)은 스스로 사라진다.
    public void ClearEnemies()
    {
        for (int i = Unit.Alive.Count - 1; i >= 0; i--)
        {
            Unit unit = Unit.Alive[i];
            if (unit.Team == Team.Enemy) Destroy(unit.gameObject);
        }
        alive = 0;
        spawnBudget = 0f;
    }

    private void Spawn(UnitDefinition definition)
    {
        using var marker = SpawnMarker.Auto();
        Vector3 center = player.Unit.transform.position;
        Vector3 position = PickSpawnPosition(center);

        var enemyObject = new GameObject($"Enemy_{definition.name}");
        enemyObject.transform.SetPositionAndRotation(position, Quaternion.LookRotation(center - position));
        var enemy = enemyObject.AddComponent<Unit>();
        enemy.Init(definition, Team.Enemy);
        enemy.FixedTarget = player.Unit;
        alive++;
    }

    // 원 위의 무작위 방향 중 전장 안에 있는 점. 끝내 못 찾으면 전장 경계로 당긴다.
    private Vector3 PickSpawnPosition(Vector3 center)
    {
        Vector3 position = center;
        for (int i = 0; i < SpawnTries; i++)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            position = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * spawnRadius;
            if (SurvivalArena.Contains(position)) return position;
        }
        return SurvivalArena.Clamp(position);
    }
}
