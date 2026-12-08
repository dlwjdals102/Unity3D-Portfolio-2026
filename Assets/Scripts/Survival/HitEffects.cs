using UnityEngine;

// 맞은 자리 불꽃. 적이 피해를 받으면(Unit.Damaged) 가슴 높이에 둥근 섬광 하나와 작은 빛 조각을 뿌린다 (19-2, 2026-12-07 사용자 선택 'D').
// 맞을 때마다 파티클 오브젝트를 새로 만들지 않고, 미리 둔 파티클 시스템 둘에 Emit으로 뿌리기만 한다.
// 그리는 모습(색, 크기, 수명)은 프리팹(FX_Hit, Tools/FX/Build Hit Effects)에 있고, 이 코드는 어디에 몇 개를 뿌릴지만 정한다.
// 맞은 적의 몸을 하얗게 번쩍이는 연출도 만들어 봤지만, 같은 자리의 흰 섬광과 겹쳐 잘 보이지 않아 뺐다 (19-3, 2026-12-08 사용자 결정).
public class HitEffects : MonoBehaviour
{
    [SerializeField] private ParticleSystem flash;
    [SerializeField] private ParticleSystem bits;
    [Tooltip("한 번 맞을 때 뿌리는 빛 조각 수")]
    [SerializeField] private int bitCount = 7;
    [Tooltip("발에서 가슴까지의 높이(m). 큰 적(VisualScale)은 그만큼 높인다")]
    [SerializeField] private float chestHeight = 1f;

    private void OnEnable() => Unit.Damaged += OnDamaged;
    private void OnDisable() => Unit.Damaged -= OnDamaged;

    private void OnDamaged(Unit unit)
    {
        if (unit.Team != Team.Enemy) return;

        var emit = new ParticleSystem.EmitParams
        {
            position = unit.transform.position + Vector3.up * (chestHeight * unit.Definition.VisualScale),
            applyShapeToPosition = true, // 조각이 한 점에서 사방으로 퍼지게 Shape(작은 구)를 따른다
        };
        flash.Emit(emit, 1);
        bits.Emit(emit, bitCount);
    }
}
