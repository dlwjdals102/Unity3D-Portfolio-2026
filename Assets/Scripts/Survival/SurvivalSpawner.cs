using Unity.Profiling;
using UnityEngine;

// 서바이벌 씬의 적 생성기. 플레이어 둘레의 화면 바로 밖 원 위에 적을 만들고, 모두 플레이어를 쫓게 한다.
// 스테이지마다의 생성 속도, 종류별 비율, 체력과 공격력 배율은 스테이지 표(StageTable)에서 읽는다.
// 초당 생성 수는 스테이지의 시작 값에서 끝 값까지 시간에 따라 늘리고, 살아 있는 적은 최대치를 넘기지 않는다.
// 언제 만들지는 SurvivalGame이 정한다 (BeginStage로 시작하고 Spawning으로 멈춘다).
public class SurvivalSpawner : MonoBehaviour
{
    [SerializeField] private PlayerController player;
    [Tooltip("살아 있는 적의 최대 수. 목표 수치(500마리)와 같다.")]
    [SerializeField] private int maxAlive = 500;
    [Tooltip("플레이어에서 생성 위치까지의 거리. 카메라(위 15m, 뒤 12.5m)에서 화면 가로 반폭이 약 25m라 그 바로 밖이다.")]
    [SerializeField] private float spawnRadius = 30f;

    // 원 위의 점이 전장 밖이면 다른 방향을 다시 뽑는 횟수. 플레이어가 모서리에 있어도 원의 1/4은 전장 안에 있다.
    private const int SpawnTries = 8;

    // 쓰러진 적이 남는 시간. 쓰러지는 동작(0.82초)이 끝나면 곧 지워, 쓰러진 적이 살아 있는 적과 섞여 화면을 덮지 않게 한다.
    private const float EnemyCorpseSeconds = 1f;

    private static readonly ProfilerMarker SpawnMarker = new ProfilerMarker("SurvivalSpawner.Spawn");

    private StageTable table;
    private StageTable.Stage stage;
    private float elapsed;       // 이 스테이지에서 흐른 시간
    private float spawnBudget;   // 쌓인 생성 몫. 1이 될 때마다 하나 만든다
    private float[] typeCredits; // 적 종류마다 쌓인 몫 (PickType)
    private int alive;

    // 스테이지 진행 중에만 켠다. 꺼져 있는 동안은 생성 시간도 흐르지 않는다.
    public bool Spawning { get; set; }

    // 표의 생성 속도에 곱하는 값. 게임에서는 1이고, 측정 모드(SurvivalPeakBenchmark)만 바꾼다.
    public float RateScale { get; set; } = 1f;

    public void BeginStage(StageTable stageTable, int index)
    {
        table = stageTable;
        stage = stageTable[index];
        elapsed = 0f;
        typeCredits = new float[stage.weights.Length];
        Spawning = true;
    }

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
        float rate = Mathf.Lerp(stage.startRate, stage.endRate, elapsed / stage.seconds) * RateScale;
        spawnBudget += rate * Time.deltaTime;

        while (spawnBudget >= 1f && alive < maxAlive)
        {
            Spawn(table.Enemy(PickType()));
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

        // 날던 투사체도 지운다. 투사체는 쏜 적이 아니라 타깃(플레이어)이 살아 있는지만 보므로 쏜 적을 지워도 남는다.
        // 남기면 클리어 화면이 시간을 멈춘 동안 공중에 서 있다가 다음 스테이지가 시작되면 날아와 맞는다.
        foreach (Projectile projectile in FindObjectsByType<Projectile>(FindObjectsSortMode.None))
            Destroy(projectile.gameObject);

        alive = 0;
        spawnBudget = 0f;
    }

    // 비율만큼 차례로 고른다. 종류마다 비율만큼 몫을 쌓고, 가장 많이 쌓인 종류를 고른 뒤 전체 비율만큼 뺀다.
    // 무작위로 뽑으면 짧은 동안 한 종류가 몰릴 수 있지만, 이렇게 하면 어느 구간에서든 비율이 거의 지켜진다.
    private int PickType()
    {
        float total = 0f;
        int best = 0;
        for (int i = 0; i < typeCredits.Length; i++)
        {
            typeCredits[i] += stage.weights[i];
            total += stage.weights[i];
            if (typeCredits[i] > typeCredits[best]) best = i;
        }
        typeCredits[best] -= total;
        return best;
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
        enemy.CorpseSeconds = EnemyCorpseSeconds;

        // 배율은 플레이어 강화가 쓰는 값(데이터에 더하는 양)으로 준다. 체력은 새 최대치로 맞춘다.
        enemy.MaxHpBonus = definition.MaxHp * (stage.hpScale - 1f);
        enemy.Heal(enemy.MaxHp);
        enemy.AttackDamageBonus = definition.AttackDamage * (stage.damageScale - 1f);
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
