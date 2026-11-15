using UnityEngine;

// 원거리 공격의 투사체. 발사 순간의 타깃을 따라가 닿으면 데미지를 준다 (유도형이라 빗나가지 않는다).
// 기준 버전이라 발사할 때마다 Instantiate, 끝나면 Destroy 한다. 풀링하지 않는다.
public class Projectile : MonoBehaviour
{
    // 타깃의 몸통 높이를 노린다. 유닛 키가 약 2 라는 전제다. 모델마다 키가 달라지면 데이터로 옮긴다.
    public const float BodyHeight = 1f;

    private Unit target;
    private float damage;
    private float speed;

    public void Launch(Unit target, float damage, float speed)
    {
        this.target = target;
        this.damage = damage;
        this.speed = speed;
    }

    private void Update()
    {
        // 날아가는 동안 타깃이 죽거나 사라지면 투사체도 사라진다.
        if (target == null || target.IsDead)
        {
            Destroy(gameObject);
            return;
        }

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
}
