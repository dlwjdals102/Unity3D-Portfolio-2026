using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

// 유닛 하나의 로직. 기준 버전이라 유닛마다 자기 Update에서 모든 일을 한다.
// 모델은 모른다. 보이는 것은 view.SetTeam / SetState 로만 알린다 (DESIGN.md).
public class Unit : MonoBehaviour
{
    // 살아 있는 모든 유닛. UnitGrid가 프레임마다 이 목록으로 격자를 채운다.
    public static readonly List<Unit> Alive = new List<Unit>();

    private const float CorpseSeconds = 3f;

    // 이 간격마다 더 가까운 적이 있는지 다시 찾는다.
    // 모든 유닛이 같은 프레임에 생성되면 타이머도 같이 돌아서, 0.5초마다 한 프레임에 탐색이 몰린다.
    // 이 몰림을 나누는 것이 업데이트 분산(SCOPE 2번)의 대상이다.
    private const float RetargetInterval = 0.5f;

    // 타깃 탐색을 시작하는 범위. 맞붙은 뒤에는 가장 가까운 적이 대개 이 안에 있어 한 번에 끝난다.
    // 근접은 1~2m, 원거리는 사거리 6m 근처에서 싸우므로 원거리는 한 번 넓혀 8m에서 찾는다.
    private const float SearchStartRange = 4f;

    // 공격 중인 유닛은 사거리보다 이만큼 더 멀어져야 이동으로 돌아간다 (히스테리시스).
    // 사거리 경계에서 공격하던 유닛이 밀어내기로 몇 cm 밀려나면, 한 프레임 이동했다가 다시 공격하기를 되풀이했다.
    // 그때마다 공격 타이머가 처음으로 돌아가 데미지가 들어가지 않았다. 밀려난 거리는 99%가 0.47m 안이었다 (experiments/08).
    private const float AttackLeaveMargin = 0.5f;

    // 스킬을 쓸 수 있는데 조건(범위 안의 적, 다친 아군)이 맞지 않으면 이만큼 뒤에 다시 본다.
    // 매 프레임 보면 쿨다운이 끝난 유닛마다 격자 검색을 프레임마다 하게 된다 (타깃 재탐색 간격과 같다).
    private const float SkillRetryInterval = 0.5f;

    // 프로파일러에서 Unit.Update 안의 비용을 나눠 보기 위한 이름표. Deep Profile 없이도 이 이름으로 시간이 잡힌다.
    private static readonly ProfilerMarker FindTargetMarker = new ProfilerMarker("Unit.FindNearestEnemy");
    private static readonly ProfilerMarker SeparateMarker = new ProfilerMarker("Unit.SeparateFromOthers");
    private static readonly ProfilerMarker SkillMarker = new ProfilerMarker("Unit.Skill");

    // 유닛이 죽은 순간 알린다. 생성기가 보충할 때 쓴다.
    // static 이벤트라 구독한 쪽은 반드시 해제해야 한다 (BattleSpawner.OnDisable).
    public static event System.Action<Unit> Died;

    public Team Team { get; private set; }
    public UnitDefinition Definition => def;
    public bool IsDead => hp <= 0f;
    public float Hp => hp;

    // 플레이어가 조종하는 유닛이면 true. 적을 쫓는 AI를 돌리지 않고 Steer로 받은 방향으로 움직이며,
    // 기본 공격은 사거리 안의 가장 가까운 적에게 자동으로 한다. 체력, 피해, 밀어내기, 상태 알림은 AI 유닛과 같다.
    public bool ControlledByPlayer { get; set; }

    // 정해 두면 가장 가까운 적을 찾지 않고 이 유닛을 쫓는다. 서바이벌의 적은 모두 플레이어를 쫓는다.
    // 비워 두면(Battle 씬) 지금처럼 공간 격자에서 가장 가까운 적을 찾는다.
    public Unit FixedTarget { get; set; }

    // 쓰러진 뒤 CorpseSeconds가 지나면 오브젝트를 지우는가. 적과 Battle 씬 유닛은 기본값(true)이라 지금처럼 지운다.
    // 서바이벌의 플레이어는 같은 오브젝트에 레벨, 스킬 같은 컴포넌트가 붙어 있고 결과 화면이 그 값을 읽으므로 남긴다.
    public bool DestroyOnDeath { get; set; } = true;

    // 플레이어 강화(서바이벌 레벨업)와 스테이지 배율(서바이벌의 적)로 바뀌는 기본 공격 값.
    // 데이터(UnitDefinition)는 그대로 두고 여기에 더하거나 곱한다. Battle 씬 유닛은 기본값(0, 1)이라 데이터 값 그대로 공격한다.
    public float AttackDamageBonus { get; set; }
    public float AttackIntervalScale { get; set; } = 1f;

    // 플레이어 강화(생명력 패시브)와 스테이지 배율(서바이벌의 적)로 바뀌는 체력 값. Battle 씬 유닛은 0이라 데이터 값 그대로다.
    // 초당 회복은 플레이어 분기(UpdatePlayer)에서만 적용한다.
    public float MaxHpBonus { get; set; }
    public float HpRegenPerSecond { get; set; }
    public float MaxHp => def.MaxHp + MaxHpBonus;

    private float AttackDamage => def.AttackDamage + AttackDamageBonus;
    private float AttackInterval => def.AttackDuration * AttackIntervalScale;

    private UnitDefinition def;
    private UnitView view;
    private float hp;
    private Unit target;
    private UnitState state = UnitState.Idle;
    private float attackTimer;
    private bool hitApplied;
    private float retargetTimer; // 0에서 시작하므로 첫 Update에서 바로 탐색한다
    private bool steering;       // 플레이어 유닛이 이번 프레임에 입력으로 움직였는가
    private float actionHold;    // 플레이어 유닛이 서 있을 때 지금 동작(공격, 스킬)을 더 유지할 시간

    // 스킬 (experiments/12)
    private float skillCooldown;   // 0 이하가 되면 쓸 수 있다
    private float skillTimer = -1f; // 스킬 시작 후 지난 시간. 쓰는 중이 아니면 음수
    private bool skillApplied;
    private Vector3 skillCenter;   // 시작할 때 정한 범위의 중심. 화살비는 그 순간 타깃이 있던 자리에 떨어진다

    // 생성 직후 한 번 부른다. 첫 Update 전에 불려야 한다.
    public void Init(UnitDefinition definition, Team team)
    {
        def = definition;
        Team = team;
        hp = def.MaxHp;

        // 첫 쿨다운을 유닛마다 다르게 해서, 같은 프레임에 생성된 500마리가 같은 순간에 스킬을 쓰지 않게 한다.
        // 생성기의 난수(시드 고정)와 섞이지 않도록 Unity 전역 난수를 쓴다.
        if (def.Skill != null) skillCooldown = Random.Range(0f, def.Skill.Cooldown);

        view = Instantiate(def.VisualPrefab, transform);
        view.SetTeam(team);
        view.SetState(state);

        Alive.Add(this);
    }

    private void Update()
    {
        if (IsDead) return;

        if (ControlledByPlayer)
        {
            UpdatePlayer();
            SeparateFromOthers();
            return;
        }

        // 타깃이 없거나 죽었을 때, 그리고 일정 간격마다 가장 가까운 적을 다시 찾는다.
        retargetTimer -= Time.deltaTime;
        if (target == null || target.IsDead || retargetTimer <= 0f)
        {
            Unit nearest = ChooseTarget();
            if (nearest != target)
            {
                target = nearest;
                ResetAttack(); // 타깃이 바뀔 때만. 같은 타깃이면 하던 공격을 이어 간다
            }
            retargetTimer = RetargetInterval;
        }

        // 스킬을 쓰는 동안에는 이동과 기본 공격을 하지 않는다.
        if (def.Skill != null)
        {
            skillCooldown -= Time.deltaTime;
            if (skillTimer >= 0f || (skillCooldown <= 0f && TryStartSkill()))
            {
                UpdateSkill();
                SeparateFromOthers();
                return;
            }
        }

        if (target == null)
        {
            SetState(UnitState.Idle);
        }
        else
        {
            Vector3 toTarget = target.transform.position - transform.position;
            toTarget.y = 0f;
            float reach = def.AttackRange + def.Radius + target.def.Radius;
            if (state == UnitState.Attack) reach += AttackLeaveMargin;

            if (toTarget.sqrMagnitude > reach * reach)
                MoveToward(toTarget);
            else
                Attack(toTarget);
        }

        SeparateFromOthers();
    }

    // 근처 유닛을 담아 오는 임시 목록. 유닛 Update는 메인 스레드에서 하나씩 돌므로 모든 유닛이 하나를 같이 써도 된다.
    // 유닛마다 목록을 두면 메모리만 늘고, 매번 새로 만들면 GC가 생긴다.
    private static readonly List<Unit> Nearby = new List<Unit>();

    // 겹친 유닛에게서 밀려난다. 공간 격자에서 겹칠 수 있는 범위의 칸만 보고 거리를 잰다 (experiments/04).
    // 기준 버전은 살아 있는 모든 유닛과 거리를 재서 프레임마다 n × n 번 비교했다.
    private void SeparateFromOthers()
    {
        using var marker = SeparateMarker.Auto();
        Vector3 position = transform.position;
        Vector3 push = Vector3.zero;

        // 겹칠 수 있는 가장 먼 거리(내 반지름 + 가장 큰 반지름)에, 격자가 채워진 뒤 움직였을 거리를 더한다.
        UnitGrid.Grid.Query(position, def.Radius + UnitGrid.MaxRadius + UnitGrid.MoveMargin, Nearby);

        foreach (Unit other in Nearby)
        {
            // 격자는 프레임 처음에 채워서, 이번 프레임에 먼저 죽은 유닛이 남아 있을 수 있다. 전체 훑기와 같게 뺀다.
            if (other == this || other.IsDead) continue;

            Vector3 away = position - other.transform.position;
            away.y = 0f;
            float minDistance = def.Radius + other.def.Radius;
            float sqr = away.sqrMagnitude;

            // 겹치지 않았거나, 정확히 같은 자리라 밀 방향을 정할 수 없으면 건너뛴다.
            if (sqr >= minDistance * minDistance || sqr < 0.000001f) continue;

            float distance = Mathf.Sqrt(sqr);
            // 겹친 길이의 절반만 민다. 나머지 절반은 상대가 자기 Update에서 밀려난다.
            push += away / distance * ((minDistance - distance) * 0.5f);
        }

        transform.position = position + push;
    }

    public void TakeDamage(float amount)
    {
        if (IsDead) return;

        hp -= amount;
        if (IsDead) Die();
    }

    // 최대 체력을 넘지 않게 회복한다. 죽은 유닛은 살리지 않는다.
    public void Heal(float amount)
    {
        if (IsDead) return;

        hp = Mathf.Min(hp + amount, MaxHp);
    }

    // 스킬을 쓸 조건이 맞으면 시작한다. 범위 판정은 기본 공격처럼 공간 격자로 한다 (experiments/04).
    private bool TryStartSkill()
    {
        using var marker = SkillMarker.Auto();
        SkillDefinition skill = def.Skill;

        // 타깃 중심 스킬(화살비)은 지금 공격하고 있는 적이 있을 때만 쓴다. 멀리 있는 적에게 쓰지 않게 한다.
        if (skill.AreaCenter == SkillDefinition.Center.Target && (state != UnitState.Attack || target == null))
        {
            skillCooldown = SkillRetryInterval;
            return false;
        }

        Vector3 center = skill.AreaCenter == SkillDefinition.Center.Target ? target.transform.position : transform.position;
        if (!HasSkillTarget(skill, center))
        {
            skillCooldown = SkillRetryInterval;
            return false;
        }

        skillCenter = center;
        skillTimer = 0f;
        skillApplied = false;
        skillCooldown = skill.Cooldown;
        ResetAttack(); // 스킬이 끝나면 기본 공격은 처음부터 다시
        SetState(UnitState.Skill);
        return true;
    }

    private void UpdateSkill()
    {
        SkillDefinition skill = def.Skill;
        skillTimer += Time.deltaTime;

        if (!skillApplied && skillTimer >= skill.HitTime)
        {
            ApplySkill(skill);
            skillApplied = true;
        }

        // 다음 프레임부터 평소 행동(이동, 공격)으로 돌아간다. 상태는 그쪽에서 바꾼다.
        if (skillTimer >= skill.Duration) skillTimer = -1f;
    }

    // 범위 안에 효과를 받을 유닛이 있는가. 피해는 살아 있는 적, 회복은 다친 아군(자기 포함)이 있어야 쓴다.
    public bool HasSkillTarget(SkillDefinition skill, Vector3 center)
    {
        UnitGrid.Grid.Query(center, skill.Radius + UnitGrid.MoveMargin, Nearby);
        foreach (Unit other in Nearby)
        {
            if (!IsSkillTarget(skill, other, center)) continue;
            if (skill.AreaAffects == SkillDefinition.Affects.Enemies || other.hp < other.MaxHp) return true;
        }
        return false;
    }

    // 적 AI의 스킬: 효과 시점에 범위 안의 모든 대상에게 효과를 주고, 범위의 중심에 이펙트를 만든다.
    private void ApplySkill(SkillDefinition skill)
    {
        HitArea(skill, skillCenter);
        SpawnSkillEffect(skill, skillCenter);
    }

    // 범위 안의 모든 대상에게 피해를 주거나 회복시킨다.
    private void HitArea(SkillDefinition skill, Vector3 center)
    {
        using var marker = SkillMarker.Auto();
        UnitGrid.Grid.Query(center, skill.Radius + UnitGrid.MoveMargin, Nearby);
        foreach (Unit other in Nearby)
        {
            if (!IsSkillTarget(skill, other, center)) continue;

            if (skill.AreaAffects == SkillDefinition.Affects.Enemies)
                other.TakeDamage(skill.Amount);
            else
                other.Heal(skill.Amount);
        }
    }

    private static GameObject SpawnSkillEffect(SkillDefinition skill, Vector3 center)
    {
        if (skill.EffectPrefab == null) return null;
        return Instantiate(skill.EffectPrefab, new Vector3(center.x, 0f, center.z), Quaternion.identity);
    }

    // 살아 있고, 효과를 받을 진영이고, 반경 안에 있는가. 격자는 칸 단위로 넉넉하게 돌려주므로 거리를 다시 잰다.
    private bool IsSkillTarget(SkillDefinition skill, Unit other, Vector3 center)
    {
        if (other.IsDead) return false;
        bool enemy = other.Team != Team;
        if (enemy != (skill.AreaAffects == SkillDefinition.Affects.Enemies)) return false;

        Vector3 offset = other.transform.position - center;
        offset.y = 0f;
        return offset.sqrMagnitude <= skill.Radius * skill.Radius;
    }

    // 정해진 타깃이 있으면 그 유닛, 없으면 가장 가까운 적.
    // 정해진 타깃이 죽었으면 null을 돌려 서 있게 한다. 파괴된 오브젝트는 Unity의 == 비교에서 null과 같아 찾기로 넘어간다.
    private Unit ChooseTarget()
    {
        if (FixedTarget != null) return FixedTarget.IsDead ? null : FixedTarget;
        return FindNearestEnemy();
    }

    // 가장 가까운 적을 찾는다. 가까운 범위의 칸부터 보고, 확실한 답이 없으면 범위를 두 배로 넓힌다.
    // 기준 버전은 살아 있는 모든 유닛을 훑었다. 결과는 같고 보는 유닛 수만 줄인다 (experiments/04).
    public Unit FindNearestEnemy()
    {
        using var marker = FindTargetMarker.Auto();
        Vector3 position = transform.position;
        float range = SearchStartRange;

        while (true)
        {
            bool coveredAll = UnitGrid.Grid.Query(position, range + UnitGrid.MoveMargin, Nearby);

            Unit nearest = null;
            float nearestSqr = float.MaxValue;
            foreach (Unit other in Nearby)
            {
                if (other.Team == Team || other.IsDead) continue;

                // 거리 비교만 하면 되므로 제곱근을 구하지 않는다.
                float sqr = (other.transform.position - position).sqrMagnitude;
                if (sqr < nearestSqr)
                {
                    nearestSqr = sqr;
                    nearest = other;
                }
            }

            // range 안에서 찾았다면 range 밖의 적은 이보다 가까울 수 없다.
            // range 밖에서만 찾았다면 아직 보지 않은 칸에 더 가까운 적이 있을 수 있어 넓힌다.
            if (nearest != null && nearestSqr <= range * range) return nearest;
            if (coveredAll) return nearest; // 격자 전체를 봤다. 적이 없으면 null
            range *= 2f;
        }
    }

    private void MoveToward(Vector3 toTarget)
    {
        SetState(UnitState.Move);
        ResetAttack(); // 사거리 밖으로 나가면 하던 공격은 처음부터 다시

        Vector3 direction = toTarget.normalized;
        transform.SetPositionAndRotation(
            transform.position + direction * (def.MoveSpeed * Time.deltaTime),
            Quaternion.LookRotation(direction));
    }

    // 플레이어 입력으로 움직인다. direction은 바닥(XZ) 방향이고 길이가 0~1이다 (조이스틱을 민 정도).
    // 길이만큼 속도를 줄여, 조이스틱을 살짝 밀면 천천히 걷는다. 상태(동작)는 UpdatePlayer가 공격과 함께 보고 정한다.
    public void Steer(Vector3 direction)
    {
        if (IsDead) return;

        direction.y = 0f;
        direction = Vector3.ClampMagnitude(direction, 1f);
        steering = direction.sqrMagnitude >= 0.0001f;
        if (!steering) return;

        transform.SetPositionAndRotation(
            transform.position + direction * (def.MoveSpeed * Time.deltaTime),
            Quaternion.LookRotation(direction));
    }

    // 플레이어 유닛의 자동 기본 공격과 동작. 공격 간격(AttackDuration)마다 사거리 안의 가장 가까운 적을 노린다.
    // 움직이는 동안에도 쏜다. 뼈 애니메이션 텍스처는 동작을 하나만 재생하므로, 움직이면 달리기 동작을 우선하고
    // 서 있을 때만 쏘는 순간 타깃 쪽으로 몸을 돌려 공격 동작을 처음부터 재생한다.
    // 메이지의 공격 클립은 반복하지 않아, 상태를 '공격'으로 두기만 하면 첫 발 뒤로는 마지막 자세에 멈춰 있었다.
    private void UpdatePlayer()
    {
        UpdatePendingHits();
        if (HpRegenPerSecond > 0f) Heal(HpRegenPerSecond * Time.deltaTime);

        // 쏠 준비가 된 뒤 사거리 안에 적이 없으면 기다렸다가, 들어오는 즉시 쏜다.
        attackTimer = Mathf.Min(attackTimer + Time.deltaTime, AttackInterval);
        bool fired = false;
        if (attackTimer >= AttackInterval)
        {
            Unit nearest = FindNearestEnemy();
            if (nearest != null && IsInAttackRange(nearest))
            {
                target = nearest;
                Hit();
                attackTimer = 0f;
                fired = true;
            }
        }

        actionHold -= Time.deltaTime;
        bool castingSkill = state == UnitState.Skill && actionHold > 0f;
        if (steering)
        {
            SetState(UnitState.Move);
            actionHold = 0f;
        }
        else if (fired && !castingSkill)
        {
            // 쏜 동작은 다음 발을 쏠 수 있을 때까지 둔다. 스킬 동작 중에 쏜 발은 동작을 바꾸지 않는다.
            FaceToward(target.transform.position);
            PlayAction(UnitState.Attack, AttackInterval);
        }
        else if (actionHold <= 0f)
        {
            SetState(UnitState.Idle);
        }
        steering = false; // 다음 프레임에 Steer가 다시 알려 준다
    }

    // 플레이어 스킬. 이펙트는 쓰는 순간 만들고, 피해나 회복은 효과 시점(HitTime)에 준다.
    // 효과 시점이 0이면 바로 들어간다. 메테오처럼 떨어지는 모습을 먼저 보여 주는 스킬은 그만큼 기다렸다 들어간다.
    // 쿨다운과 범위 중심은 부르는 쪽(PlayerSkills)이 정한다. 서 있으면 스킬 동작을 그 길이만큼 보여 준다.
    public void CastSkill(SkillDefinition skill, Vector3 center)
    {
        if (IsDead) return;

        // 레벨업으로 커진 반경에 고리를 맞춘다. 적 AI의 스킬은 반경이 바뀌지 않아 하지 않는다.
        GameObject effect = SpawnSkillEffect(skill, center);
        if (effect != null && effect.TryGetComponent(out SkillEffectRange range)) range.Fit(skill.Radius);

        if (skill.HitTime <= 0f)
            HitArea(skill, center);
        else
            (pendingHits ??= new List<PendingHit>()).Add(new PendingHit { skill = skill, center = center, timeLeft = skill.HitTime });

        if (!steering)
        {
            if (skill.AreaCenter != SkillDefinition.Center.Self) FaceToward(center);
            PlayAction(UnitState.Skill, skill.Duration);
        }
    }

    // 효과 시점을 기다리는 플레이어 스킬. 여러 스킬이 겹쳐 기다릴 수 있어 목록으로 둔다.
    private struct PendingHit
    {
        public SkillDefinition skill;
        public Vector3 center;
        public float timeLeft;
    }

    // 플레이어만 쓰므로 처음 쓸 때 만든다. 계속 생기는 적 유닛마다 빈 목록을 할당하지 않기 위해서다.
    private List<PendingHit> pendingHits;

    private void UpdatePendingHits()
    {
        if (pendingHits == null) return;
        for (int i = pendingHits.Count - 1; i >= 0; i--)
        {
            PendingHit hit = pendingHits[i];
            hit.timeLeft -= Time.deltaTime;
            if (hit.timeLeft > 0f)
            {
                pendingHits[i] = hit;
                continue;
            }
            HitArea(hit.skill, hit.center);
            pendingHits.RemoveAt(i);
        }
    }

    // 동작을 처음부터 재생하고 정해진 시간 동안 유지한다. 같은 동작이어도 다시 시작한다 (반복하지 않는 클립).
    private void PlayAction(UnitState action, float holdSeconds)
    {
        state = action;
        view.Replay(action);
        actionHold = holdSeconds;
    }

    private void FaceToward(Vector3 point)
    {
        Vector3 offset = point - transform.position;
        offset.y = 0f;
        if (offset.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(offset);
    }

    private bool IsInAttackRange(Unit other)
    {
        Vector3 offset = other.transform.position - transform.position;
        offset.y = 0f;
        float reach = def.AttackRange + def.Radius + other.def.Radius;
        return offset.sqrMagnitude <= reach * reach;
    }

    // 타격 한 번. 원거리는 투사체를 쏘고(닿을 때 피해), 근접은 바로 피해를 준다.
    private void Hit()
    {
        if (def.ProjectilePrefab != null)
            FireProjectile();
        else
            target.TakeDamage(AttackDamage);
    }

    // 데이터의 타이밍으로 공격한다. 애니메이션 이벤트를 쓰지 않는다 (DESIGN.md 4번).
    private void Attack(Vector3 toTarget)
    {
        SetState(UnitState.Attack);
        if (toTarget.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toTarget);

        attackTimer += Time.deltaTime;

        if (!hitApplied && attackTimer >= def.AttackHitTime)
        {
            Hit();
            hitApplied = true;
        }

        if (attackTimer >= AttackInterval)
        {
            attackTimer -= AttackInterval;
            hitApplied = false;
        }
    }

    // 데미지는 투사체가 닿을 때 들어간다. 발사한 유닛이 그 사이에 죽어도 날아간 투사체는 그대로 간다.
    private void FireProjectile()
    {
        Vector3 origin = transform.position + Vector3.up * Projectile.BodyHeight;
        Projectile projectile = Instantiate(def.ProjectilePrefab, origin, Quaternion.identity);
        projectile.Launch(target, AttackDamage, def.ProjectileSpeed);
    }

    private void ResetAttack()
    {
        attackTimer = 0f;
        hitApplied = false;
    }

    private void Die()
    {
        Alive.Remove(this);
        SetState(UnitState.Dead);
        if (DestroyOnDeath) Destroy(gameObject, CorpseSeconds); // 기준 버전이라 풀링하지 않는다
        Died?.Invoke(this);
    }

    // 살아 있는 채로 파괴되는 경우(씬 종료 등)에도 목록에서 빠지게 한다.
    private void OnDestroy()
    {
        Alive.Remove(this);
    }

    // 같은 상태를 매 프레임 다시 알리지 않는다.
    private void SetState(UnitState next)
    {
        if (state == next) return;
        state = next;
        view.SetState(next);
    }
}
