using System.Collections.Generic;
using UnityEngine;

// 플레이어의 기본 공격. 머리 위의 마법 구슬이 저마다 적을 하나씩 맡아 투사체를 쏜다.
// 몸은 이동 방향을 보고 달리므로, 몸이 아니라 구슬이 쏘게 해서 앞으로 달리며 뒤로 쏘는 어색함을 줄인다.
// 구슬이 쏠 때 몸의 방향과 동작은 바뀌지 않는다.
// 구슬이 여럿이면 번갈아 쏜다. 한꺼번에 쏘지 않고, 구슬 수만큼 빨라진다.
public class PlayerOrbs : MonoBehaviour
{
    // 구슬의 자리. 머리 위에서 노리는 적 쪽으로 조금 나간 곳이다
    private const float Height = 2.2f;
    private const float Distance = 0.6f;
    private const float TurnSpeed = 720f; // 노리는 쪽으로 도는 빠르기 (도/초)
    private const float MinGap = 45f;     // 구슬끼리 벌려 두는 각도. 같은 쪽을 노려도 겹쳐 보이지 않는다

    // 조준 (PickTarget). 바짝 붙었다고 보는 거리(m)와, 정반대 방향의 적을 몇 배 더 멀게 볼지
    private const float CloseDistance = 2f;
    private const float TurnPenalty = 4f;

    private class Orb
    {
        public Transform view;
        public Unit target;
        public bool locked;       // 노리는 적에게 한 발이라도 쐈는가. 쏜 적은 끝까지 노린다
        public float wanted;      // 가려는 방향 (플레이어에서 본 수평 각도)
        public float angle;       // 지금 방향
    }

    [SerializeField] private PlayerController player;
    [Tooltip("구슬 하나의 모습")]
    [SerializeField] private Transform orbPrefab;

    private readonly List<Orb> orbs = new List<Orb>();
    private readonly List<Unit> nearby = new List<Unit>();
    private float timer; // 마지막으로 쏜 뒤 지난 시간
    private int next;    // 다음에 쏠 구슬

    // 구슬 수를 정한다 (PlayerUpgrades). 늘기만 한다.
    public void SetCount(int count)
    {
        while (orbs.Count < count)
            orbs.Add(new Orb { view = Instantiate(orbPrefab), angle = player.Unit.transform.eulerAngles.y });
    }

    private void Update()
    {
        Unit unit = player.Unit;
        if (unit.IsDead) return;

        // 아직 쏘지 않은 적은 매 프레임 다시 고른다. 구슬이 쏘기 전에 그쪽으로 돌아가 있고,
        // 그사이 플레이어가 방향을 틀면 새 방향의 적으로 바뀐다.
        foreach (Orb orb in orbs)
        {
            if (orb.locked && IsValid(unit, orb.target)) continue;
            orb.locked = false;
            orb.target = PickTarget(unit, orb);
        }

        // 쏠 준비가 된 뒤 사거리 안에 적이 없으면 기다렸다가, 들어오는 즉시 쏜다.
        float interval = unit.AttackInterval / orbs.Count;
        timer = Mathf.Min(timer + Time.deltaTime, interval);
        if (timer < interval) return;

        if (orbs[next].target == null) return;
        Fire(unit, orbs[next]);
        timer = 0f;
        next = (next + 1) % orbs.Count;
    }

    // 플레이어가 움직인 뒤에 따라간다.
    private void LateUpdate()
    {
        Unit unit = player.Unit;
        foreach (Orb orb in orbs)
        {
            // 노리는 적이 없으면 바라보는 쪽에 둔다
            Vector3 direction = unit.transform.forward;
            if (orb.target != null) direction = orb.target.transform.position - unit.transform.position;
            orb.wanted = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }
        Spread();

        foreach (Orb orb in orbs)
        {
            orb.view.gameObject.SetActive(!unit.IsDead);
            orb.angle = Mathf.MoveTowardsAngle(orb.angle, orb.wanted, TurnSpeed * Time.deltaTime);
            orb.view.position = PositionOf(unit, orb);
        }
    }

    // 가까운 두 구슬을 서로 반씩 민다. 셋이 모이면 밀린 구슬이 다른 구슬에 다시 가까워지므로 되풀이한다.
    // 지금 자리가 아니라 가려는 방향을 밀어, 도는 동안에는 서로 지나칠 수 있다.
    private void Spread()
    {
        for (int pass = 0; pass < 8; pass++)
            for (int i = 0; i < orbs.Count; i++)
                for (int j = i + 1; j < orbs.Count; j++)
                {
                    float gap = Mathf.DeltaAngle(orbs[i].wanted, orbs[j].wanted);
                    float push = (MinGap - Mathf.Abs(gap)) / 2f;
                    if (push <= 0f) continue;
                    if (gap < 0f) push = -push;
                    orbs[i].wanted -= push;
                    orbs[j].wanted += push;
                }
    }

    private void Fire(Unit unit, Orb orb)
    {
        UnitDefinition definition = unit.Definition;
        Projectile projectile = Instantiate(definition.ProjectilePrefab, PositionOf(unit, orb), Quaternion.identity);
        projectile.Launch(orb.target, unit.AttackDamage, definition.ProjectileSpeed);
        orb.locked = true;
    }

    // 다음에 노릴 적. 쏠 때마다 가장 가까운 적을 고르면 움직이는 동안 대상이 계속 바뀌어,
    // 피해가 여러 적에게 나뉘고 공격이 사방으로 튄다 (DESIGN.md '플레이어의 조준').
    // 1. 한 발이라도 쏜 적은 살아 있고 사거리 안이면 계속 노린다 (Update).
    // 2. 아니면 가까운 적을 고르되, 바라보는 방향에서 벗어난 만큼 멀게 친다. 앞에 적이 없으면 뒤의 적을 쏜다.
    //    구슬이 쏠 때 몸은 돌지 않으므로, 서 있을 때는 마지막으로 움직인 쪽부터 쏜다.
    // 3. 바짝 붙은 적은 방향과 상관없이 거리 그대로 본다. 뒤에서 다가온 적을 놓치지 않는다.
    // 4. 다른 구슬이 노리는 적은 남은 적이 없을 때만 함께 노린다.
    private Unit PickTarget(Unit unit, Orb self)
    {
        Vector3 position = unit.transform.position;
        float reach = unit.Definition.AttackRange + unit.Definition.Radius + UnitGrid.MaxRadius;
        UnitGrid.Grid.Query(position, reach + UnitGrid.MoveMargin, nearby);

        Unit best = null;
        Unit shared = null; // 다른 구슬이 노리는 적 중 가장 나은 것
        float bestScore = float.MaxValue;
        float sharedScore = float.MaxValue;
        foreach (Unit other in nearby)
        {
            if (other.Team == unit.Team || !IsValid(unit, other)) continue;

            Vector3 offset = Flat(other.transform.position - position);
            float score = offset.magnitude;
            if (score > CloseDistance) score *= 1f + TurnPenalty * Vector3.Angle(unit.transform.forward, offset) / 180f;

            if (IsTargetedByOther(self, other))
            {
                if (score < sharedScore) (sharedScore, shared) = (score, other);
            }
            else if (score < bestScore)
            {
                (bestScore, best) = (score, other);
            }
        }
        return best != null ? best : shared;
    }

    private static bool IsValid(Unit unit, Unit target) => target != null && !target.IsDead && unit.IsInAttackRange(target);

    private bool IsTargetedByOther(Orb self, Unit enemy)
    {
        foreach (Orb orb in orbs)
            if (orb != self && orb.target == enemy) return true;
        return false;
    }

    private static Vector3 PositionOf(Unit unit, Orb orb) =>
        unit.transform.position + Quaternion.Euler(0f, orb.angle, 0f) * new Vector3(0f, Height, Distance);

    private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
