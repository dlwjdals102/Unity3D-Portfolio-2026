using System.Collections;
using UnityEngine;

// 서바이벌의 가장 바쁜 순간을 휴대폰에서 재기 위한 측정 모드 (experiments/17).
// 마지막 스테이지를 시간 제한 없이 이어 가고, 강화를 모두 최대로 적용한다. 적 수가 실제 판보다 적지 않게 생성 속도를 올린다.
// 플레이어는 쓰러지지 않고, 손을 대지 않아도 경기장 가운데를 원으로 돈다. 레벨업 화면은 열리지 않는다.
// 생성 속도가 끝 값에 닿고 적 수가 안정될 때까지 기다린 뒤 기록기를 켠다.
// Survival 씬에 꺼 둔 채 두고 측정 빌드에서만 켠다. 게임 규칙은 바꾸지 않는다.
public class SurvivalPeakBenchmark : MonoBehaviour
{
    [SerializeField] private SurvivalGame game;
    [SerializeField] private SurvivalSpawner spawner;
    [SerializeField] private PlayerController player;
    [SerializeField] private PlayerLevel level;
    [SerializeField] private PlayerUpgrades upgrades;
    [SerializeField] private PlayerSkills skills;
    [SerializeField] private UpgradeTable table;
    [Tooltip("기록기(FrameTimeRecorder)가 붙은 오브젝트. 꺼 둔 채 두면 준비가 끝난 뒤 켠다")]
    [SerializeField] private GameObject recorder;
    [Tooltip("기록 전에 기다리는 시간. 마지막 스테이지 길이(60초)면 생성 속도가 끝 값에 닿는다")]
    [SerializeField] private float warmupSeconds = 60f;
    [Tooltip("표의 생성 속도에 곱하는 값. 강화를 모두 최대로 하면 적이 빨리 쓰러져, 실제 판의 5스테이지 끝(봇 기준 약 125마리)보다 적이 적다. " +
             "1배에서 평균 61마리였다 (experiments/17)")]
    [SerializeField] private float spawnRateScale = 2f;
    [Tooltip("플레이어가 도는 원의 반지름(m). 경기장은 가운데에서 ±39m다")]
    [SerializeField] private float circleRadius = 15f;
    [SerializeField] private int seed = 12345;

    // 최대 체력에 더하는 양. 20분 동안 적에게 맞아도 다 닳지 않을 만큼 크게 둔다.
    private const float Invulnerable = 1000000f;

    private Unit body;

    private void Awake() => Random.InitState(seed);

    private IEnumerator Start()
    {
        level.enabled = false;  // 경험치를 받지 않아 레벨업 화면이 열리지 않는다
        player.enabled = false; // 입력 대신 이 컴포넌트가 움직인다
        yield return null;      // SurvivalGame.Start가 1스테이지를 시작한 뒤에 바꾼다

        body = player.Unit;
        game.PlayEndless(game.StageCount - 1);
        spawner.RateScale = spawnRateScale;
        MaxUpgrades();
        body.MaxHpBonus += Invulnerable; // 생명력 강화가 MaxHpBonus를 덮어쓰므로 강화 뒤에 더한다
        body.Heal(body.MaxHp);

        yield return new WaitForSeconds(warmupSeconds);
        if (recorder != null) recorder.SetActive(true);
    }

    // 레벨업 화면에서 고르는 것과 같은 길(PlayerUpgrades.Apply)로 모든 강화를 최대 레벨까지 올린다.
    private void MaxUpgrades()
    {
        Apply(PlayerUpgrades.Kind.Attack, table.AttackMaxLevel - 1); // 기본 공격은 1레벨에서 시작한다
        Apply(PlayerUpgrades.Kind.Vitality, table.VitalityMaxLevel);
        Apply(PlayerUpgrades.Kind.Speed, table.SpeedMaxLevel);
        Apply(PlayerUpgrades.Kind.Cooldown, table.CooldownMaxLevel);
        for (int slot = 0; slot < skills.SlotCount; slot++)
            Apply(PlayerUpgrades.Kind.SkillUpgrade, table.SkillMaxLevel(skills.BaseSkill(slot)), slot);
    }

    private void Apply(PlayerUpgrades.Kind kind, int times, int slot = 0)
    {
        for (int i = 0; i < times; i++)
            upgrades.Apply(new PlayerUpgrades.Choice { kind = kind, slot = slot });
    }

    // 원의 접선 방향으로 걷고, 반지름에서 벗어난 만큼 안팎으로 당긴다. 조이스틱을 끝까지 민 것과 같은 속도다.
    private void Update()
    {
        if (body == null) return;

        Vector3 position = body.transform.position;
        position.y = 0f;
        float distance = position.magnitude;
        if (distance < 0.01f)
        {
            body.Steer(Vector3.right);
            return;
        }
        Vector3 outward = position / distance;
        Vector3 tangent = new Vector3(-outward.z, 0f, outward.x);
        body.Steer((tangent + outward * ((circleRadius - distance) / circleRadius)).normalized);
    }

    // PlayerController를 껐으므로 그 대신 전장 밖으로 밀려나지 않게 한다.
    private void LateUpdate()
    {
        if (body != null) player.transform.position = SurvivalArena.Clamp(player.transform.position);
    }
}
