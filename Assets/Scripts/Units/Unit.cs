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

    // 가장 가까운 적을 찾는다. 가까운 범위의 칸부터 보고, 확실한 답이 없으면 범위를 두 배로 넓힌다.
    // 기준 버전은 살아 있는 모든 유닛을 훑었다. 결과는 같고 보는 유닛 수만 줄인다 (experiments/04).
    private Unit FindNearestEnemy()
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
