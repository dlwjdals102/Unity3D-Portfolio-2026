using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

// 유닛 하나의 로직. 기준 버전이라 유닛마다 자기 Update에서 모든 일을 한다.
// 모델은 모른다. 보이는 것은 view.SetTeam / SetState 로만 알린다 (DESIGN.md).
public class Unit : MonoBehaviour
{
    // 살아 있는 모든 유닛. 타깃 탐색이 이 목록을 처음부터 끝까지 훑는다.
    // 유닛 n마리가 동시에 타깃을 찾으면 n × n 번 비교한다. 나중에 공간 격자로 바꿀 대상이다.
    public static readonly List<Unit> Alive = new List<Unit>();

    private const float CorpseSeconds = 3f;

    // 이 간격마다 더 가까운 적이 있는지 다시 찾는다.
    // 모든 유닛이 같은 프레임에 생성되면 타이머도 같이 돌아서, 0.5초마다 한 프레임에 탐색이 몰린다.
    // 이 몰림을 나누는 것이 업데이트 분산(SCOPE 2번)의 대상이다.
    private const float RetargetInterval = 0.5f;

    // 프로파일러에서 Unit.Update 안의 비용을 나눠 보기 위한 이름표. Deep Profile 없이도 이 이름으로 시간이 잡힌다.
    private static readonly ProfilerMarker FindTargetMarker = new ProfilerMarker("Unit.FindNearestEnemy");
    private static readonly ProfilerMarker SeparateMarker = new ProfilerMarker("Unit.SeparateFromOthers");

    // 유닛이 죽은 순간 알린다. 생성기가 보충할 때 쓴다.
    // static 이벤트라 구독한 쪽은 반드시 해제해야 한다 (BattleSpawner.OnDisable).
    public static event System.Action<Unit> Died;

    public Team Team { get; private set; }
    public UnitDefinition Definition => def;
    public bool IsDead => hp <= 0f;

    private UnitDefinition def;
    private UnitView view;
    private float hp;
    private Unit target;
    private UnitState state = UnitState.Idle;
    private float attackTimer;
    private bool hitApplied;
    private float retargetTimer; // 0에서 시작하므로 첫 Update에서 바로 탐색한다

    // 생성 직후 한 번 부른다. 첫 Update 전에 불려야 한다.
    public void Init(UnitDefinition definition, Team team)
    {
        def = definition;
        Team = team;
        hp = def.MaxHp;

        view = Instantiate(def.VisualPrefab, transform);
        view.SetTeam(team);
        view.SetState(state);

        Alive.Add(this);
    }

    private void Update()
    {
        if (IsDead) return;

        // 타깃이 없거나 죽었을 때, 그리고 일정 간격마다 가장 가까운 적을 다시 찾는다.
        retargetTimer -= Time.deltaTime;
        if (target == null || target.IsDead || retargetTimer <= 0f)
        {
            Unit nearest = FindNearestEnemy();
            if (nearest != target)
            {
                target = nearest;
                ResetAttack(); // 타깃이 바뀔 때만. 같은 타깃이면 하던 공격을 이어 간다
            }
            retargetTimer = RetargetInterval;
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

            if (toTarget.sqrMagnitude > reach * reach)
                MoveToward(toTarget);
            else
                Attack(toTarget);
        }

        SeparateFromOthers();
    }

    // 겹친 유닛에게서 밀려난다. 기준 버전이라 매 프레임 살아 있는 모든 유닛과 거리를 잰다.
    // 유닛 n마리면 프레임마다 n × n 번 비교한다. 공간 격자(SCOPE 3번)로 바꿀 두 번째 대상이다.
    private void SeparateFromOthers()
    {
        using var marker = SeparateMarker.Auto();
        Vector3 position = transform.position;
        Vector3 push = Vector3.zero;

        foreach (Unit other in Alive)
        {
            if (other == this) continue;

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

    private Unit FindNearestEnemy()
    {
        using var marker = FindTargetMarker.Auto();
        Unit nearest = null;
        float nearestSqr = float.MaxValue;
        Vector3 position = transform.position;

        foreach (Unit other in Alive)
        {
            if (other.Team == Team) continue;

            // 거리 비교만 하면 되므로 제곱근을 구하지 않는다.
            float sqr = (other.transform.position - position).sqrMagnitude;
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearest = other;
            }
        }
        return nearest;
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

    // 데이터의 타이밍으로 공격한다. 애니메이션 이벤트를 쓰지 않는다 (DESIGN.md 4번).
    private void Attack(Vector3 toTarget)
    {
        SetState(UnitState.Attack);
        if (toTarget.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(toTarget);

        attackTimer += Time.deltaTime;

        if (!hitApplied && attackTimer >= def.AttackHitTime)
        {
            if (def.ProjectilePrefab != null)
                FireProjectile();
            else
                target.TakeDamage(def.AttackDamage);
            hitApplied = true;
        }

        if (attackTimer >= def.AttackDuration)
        {
            attackTimer -= def.AttackDuration;
            hitApplied = false;
        }
    }

    // 데미지는 투사체가 닿을 때 들어간다. 발사한 유닛이 그 사이에 죽어도 날아간 투사체는 그대로 간다.
    private void FireProjectile()
    {
        Vector3 origin = transform.position + Vector3.up * Projectile.BodyHeight;
        Projectile projectile = Instantiate(def.ProjectilePrefab, origin, Quaternion.identity);
        projectile.Launch(target, def.AttackDamage, def.ProjectileSpeed);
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
        Destroy(gameObject, CorpseSeconds); // 기준 버전이라 풀링하지 않는다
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
