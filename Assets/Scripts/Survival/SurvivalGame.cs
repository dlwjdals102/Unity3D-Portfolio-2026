using UnityEngine;

// 서바이벌 한 판의 진행. 짧은 스테이지를 차례로 버티게 한다 (SCOPE '게임', 2026-11-28). 스테이지 수와 시간은 스테이지 표에서 읽는다.
// 스테이지 시간을 다 버티면 적 생성을 멈추고 남은 적을 지운 뒤, 다음 스테이지 시작(StartNextStage)을 기다린다.
// 마지막 스테이지를 버티면 승리, 플레이어가 쓰러지면 패배다. 화면(남은 시간, 클리어, 결과)은 이 상태와 이벤트를 읽어 그린다.
public class SurvivalGame : MonoBehaviour
{
    public enum Phase { Playing, StageCleared, Won, Lost }

    [SerializeField] private PlayerController player;
    [SerializeField] private SurvivalSpawner spawner;
    [SerializeField] private StageTable stages;

    public Phase CurrentPhase { get; private set; }
    public int Stage { get; private set; }            // 0부터 센다. 화면에는 1을 더해 보인다
    public int StageCount => stages.Count;
    public float RemainingSeconds { get; private set; }
    public float SurvivedSeconds { get; private set; } // 한 판 동안 버틴 시간 (결과 화면용)
    public int Kills { get; private set; }             // 한 판 동안 쓰러뜨린 적

    public event System.Action<Phase> PhaseChanged;

    private bool endless; // 측정 모드(SurvivalPeakBenchmark)가 켠다. 남은 시간이 줄지 않아 스테이지가 끝나지 않는다

    private void OnEnable() => Unit.Died += OnUnitDied;
    private void OnDisable() => Unit.Died -= OnUnitDied;

    private void Start() => BeginStage(0);

    // 클리어 화면의 '다음 스테이지' 버튼이 부른다.
    public void StartNextStage()
    {
        if (CurrentPhase != Phase.StageCleared) return;
        BeginStage(Stage + 1);
    }

    // 측정용. 이 스테이지를 시간 제한 없이 이어 간다 (experiments/17).
    public void PlayEndless(int stage)
    {
        endless = true;
        BeginStage(stage);
    }

    private void BeginStage(int stage)
    {
        Stage = stage;
        RemainingSeconds = stages[stage].seconds;

        // 스테이지마다 체력을 다 채우고 시작한다. 스테이지가 짧아 앞 스테이지의 실수가 판 전체를 끝내지 않게 한다 (2026-11-28).
        Unit body = player.Unit;
        body.Heal(body.MaxHp);

        spawner.BeginStage(stages, stage);
        SetPhase(Phase.Playing);
    }

    private void Update()
    {
        if (CurrentPhase != Phase.Playing) return;

        // 레벨업 화면이 멈춘 동안(Time.timeScale = 0)에는 시간이 줄지 않는다.
        SurvivedSeconds += Time.deltaTime;
        if (endless) return;
        RemainingSeconds -= Time.deltaTime;
        if (RemainingSeconds > 0f) return;

        RemainingSeconds = 0f;
        spawner.Spawning = false;
        spawner.ClearEnemies();
        SetPhase(Stage == stages.Count - 1 ? Phase.Won : Phase.StageCleared);
    }

    private void OnUnitDied(Unit dead)
    {
        if (CurrentPhase != Phase.Playing) return;
        if (dead.Team == Team.Enemy) Kills++;
        if (dead != player.Unit) return;

        spawner.Spawning = false; // 남은 적은 그대로 둔다. 쓰러진 플레이어 곁에 서 있는다
        SetPhase(Phase.Lost);
    }

    private void SetPhase(Phase next)
    {
        CurrentPhase = next;
        PhaseChanged?.Invoke(next);
    }
}
