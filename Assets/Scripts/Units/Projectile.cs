using UnityEngine;

// 원거리 공격의 투사체. 날아가는 방식은 두 가지다.
// - 따라가기(기본): 발사 순간의 타깃을 따라가 닿으면 데미지를 준다. 빗나가지 않는다. Battle과 플레이어의 구슬이 쓴다.
// - 곧게: 쏜 순간 타깃이 있던 쪽으로 곧게 날아가, 그 타깃의 몸에 닿으면 데미지를 준다. 움직이면 피할 수 있다.
//   서바이벌의 원거리 적이 쓴다 (DESIGN.md '적 투사체').
// 기준 버전이라 발사할 때마다 Instantiate, 끝나면 Destroy한다. 풀링하지 않는다.
public class Projectile : MonoBehaviour
{
    // 타깃의 몸통 높이를 노린다. 유닛 키가 약 2라는 전제다. 모델마다 키가 달라지면 데이터로 옮긴다.
    public const float BodyHeight = 1f;

    // 곧게 나는 투사체가 사라지는 거리(m). 적의 사거리(6m)를 넉넉히 넘겨 화면 밖까지 날아가게 한다.
    private const float StraightRange = 15f;

    [Tooltip("끄면 쏜 순간 타깃이 있던 쪽으로 곧게 날아가 피할 수 있다")]
    [SerializeField] private bool followTarget = true;

    private Unit target;
    private float damage;
    private float speed;
    private Vector3 direction; // 곧게 날 때의 방향 (수평)
    private float travelled;

    public void Launch(Unit target, float damage, float speed)
    {
        this.target = target;
        this.damage = damage;
        this.speed = speed;

        direction = target.transform.position - transform.position;
        direction.y = 0f;
        direction.Normalize();
    }

    private void Update()
    {
        // 날아가는 동안 타깃이 죽거나 사라지면 투사체도 사라진다.
        if (target == null || target.IsDead)
        {
            Destroy(gameObject);
            return;
        }

        if (followTarget) Follow();
        else FlyStraight();
    }

    private void Follow()
    {
        Vector3 toAim = target.transform.position + Vector3.up * BodyHeight - transform.position;
        float step = speed * Time.deltaTime;

        // 이번 프레임에 이동할 거리 안에 들어오면 닿은 것으로 본다. 넘어가 지나치는 일이 없다.
        if (toAim.sqrMagnitude <= step * step)
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position += toAim.normalized * step;
    }

    // 이번 프레임에 지나는 선분이 타깃의 몸(반지름)에 닿으면 맞은 것으로 본다. 빨리 날아도 몸을 뚫고 지나치지 않는다.
    // 쏜 타깃만 맞힌다. 서바이벌에서 적이 노리는 것은 플레이어 하나다.
    private void FlyStraight()
    {
        float step = speed * Time.deltaTime;
        Vector3 from = transform.position;
        Vector3 to = from + direction * step;

        Vector3 center = target.transform.position;
        Vector3 offset = center - from;
        offset.y = 0f;
        float along = Mathf.Clamp(Vector3.Dot(offset, direction), 0f, step);
        Vector3 closest = from + direction * along;
        closest.y = center.y;
        if ((closest - center).sqrMagnitude <= target.Definition.Radius * target.Definition.Radius)
        {
            target.TakeDamage(damage);
            Destroy(gameObject);
            return;
        }

        transform.position = to;
        travelled += step;
        if (travelled >= StraightRange) Destroy(gameObject);
    }
}
