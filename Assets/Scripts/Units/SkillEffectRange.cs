using UnityEngine;

// 스킬 이펙트의 고리를 실제 범위에 맞춘다 (experiments/13).
// 프리팹의 고리는 만들 때의 반경에 맞춘 크기라, 레벨업으로 반경이 커지면 그 비율만큼 키워야 보이는 범위와 피해 범위가 같다.
// 범위를 나타내는 고리만 키운다. 떨어지는 불덩이나 번개까지 키우면 높이와 속도도 함께 바뀌어 피해 시점과 어긋난다.
public class SkillEffectRange : MonoBehaviour
{
    [SerializeField] private Transform ring;
    [Tooltip("프리팹의 고리 크기가 나타내는 반경(m). 이펙트를 만드는 메뉴가 스킬 데이터에서 읽어 넣는다.")]
    [SerializeField] private float builtRadius;

    public void Fit(float radius) => ring.localScale = Vector3.one * (radius / builtRadius);
}
