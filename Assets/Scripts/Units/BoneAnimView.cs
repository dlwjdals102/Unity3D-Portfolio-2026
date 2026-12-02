using UnityEngine;

// 뼈 애니메이션 텍스처로 움직이는 캐릭터 모델용 View (experiments/07).
// Animator 대신 머티리얼 값으로 '어느 클립을 언제부터 재생하는지'만 셰이더(JM3D/BoneAnimLit)에 알린다.
// 자세는 셰이더가 매 프레임 시간으로 계산하므로, 이 클래스는 상태가 바뀔 때만 일한다.
public class BoneAnimView : UnitView
{
    // 셰이더 속성 이름을 숫자로 한 번만 바꿔 둔다 (AnimatorView의 StateParameter와 같은 이유).
    private static readonly int BoneAnimTexId = Shader.PropertyToID("_BoneAnimTex");
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ClipStartRowId = Shader.PropertyToID("_ClipStartRow");
    private static readonly int ClipFrameCountId = Shader.PropertyToID("_ClipFrameCount");
    private static readonly int ClipLoopId = Shader.PropertyToID("_ClipLoop");
    private static readonly int ClipStartTimeId = Shader.PropertyToID("_ClipStartTime");
    private static readonly int PrevClipStartRowId = Shader.PropertyToID("_PrevClipStartRow");
    private static readonly int PrevClipFrameCountId = Shader.PropertyToID("_PrevClipFrameCount");
    private static readonly int PrevClipLoopId = Shader.PropertyToID("_PrevClipLoop");
    private static readonly int PrevClipStartTimeId = Shader.PropertyToID("_PrevClipStartTime");

    [SerializeField] private BoneAnimationData animationData;
    [SerializeField] private Renderer body;
    [Tooltip("JM3D/BoneAnimLit 셰이더 머티리얼. 진영 색과 기본 텍스처만 다르다.")]
    [SerializeField] private Material allyMaterial;
    [SerializeField] private Material enemyMaterial;

    // 이 유닛만 쓰는 머티리얼 복사본. 유닛마다 재생 중인 클립과 시작 시각이 달라서 공유할 수 없다.
    private Material material;

    // 지금 재생 중인 클립과 시작 시각. 다음 상태로 바뀔 때 '이전 클립'으로 셰이더에 넘긴다.
    private BoneAnimationData.Clip clip;
    private float clipStartTime;
    private bool playing;

    // 렌더러의 상자 설정은 프리팹에 저장되지 않아서, 생성될 때마다 넣는다.
    private void Awake()
    {
        body.localBounds = animationData.Bounds;
    }

    public override void SetTeam(Team team)
    {
        material = new Material(team == Team.Ally ? allyMaterial : enemyMaterial);
        // 텍스처는 클립 표와 같은 에셋에서 가져온다. 머티리얼마다 따로 넣어 두면 다른 캐릭터의 텍스처가 들어가도 알 수 없다.
        material.SetTexture(BoneAnimTexId, animationData.Texture);
        body.sharedMaterial = material;
    }

    // 유닛마다 머티리얼 복사본이 있으므로 그 색만 바꾼다. 배치나 그리기 비용은 늘지 않는다.
    public override void SetTint(Color tint) => material.SetColor(BaseColorId, material.GetColor(BaseColorId) * tint);

    // Unit.Init이 SetTeam 다음에 부른다. 상태 번호가 곧 클립 표의 순서다.
    public override void SetState(UnitState state)
    {
        BoneAnimationData.Clip next = animationData.Clips[(int)state];
        // 셰이더의 _Time.y와 같은 기준(레벨 로드 뒤 경과 시간)이어야 클립이 첫 프레임부터 재생된다.
        float now = Time.timeSinceLevelLoad;

        // 지금까지 재생하던 클립은 이전 클립으로 넘겨, 셰이더가 0.1초 동안 새 클립과 섞게 한다.
        // 처음 불릴 때는 섞을 클립이 없으므로 새 클립을 그대로 이전 클립으로 둔다.
        if (!playing)
        {
            clip = next;
            clipStartTime = now;
            playing = true;
        }
        material.SetFloat(PrevClipStartRowId, clip.startRow);
        material.SetFloat(PrevClipFrameCountId, clip.frameCount);
        material.SetFloat(PrevClipLoopId, clip.loop ? 1f : 0f);
        material.SetFloat(PrevClipStartTimeId, clipStartTime);

        clip = next;
        clipStartTime = now;
        material.SetFloat(ClipStartRowId, clip.startRow);
        material.SetFloat(ClipFrameCountId, clip.frameCount);
        material.SetFloat(ClipLoopId, clip.loop ? 1f : 0f);
        material.SetFloat(ClipStartTimeId, clipStartTime);
    }

    // 코드로 만든 머티리얼은 오브젝트가 사라져도 메모리에 남는다. 직접 지운다.
    private void OnDestroy()
    {
        Destroy(material);
    }
}
