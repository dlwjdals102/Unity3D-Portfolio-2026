using UnityEngine;

// 미리 구운 뼈 애니메이션 (experiments/07). 굽기는 에디터 메뉴(BoneAnimationBaker)가 한다.
// 텍스처 한 줄이 한 프레임이고, 뼈 하나가 픽셀 3개(행렬의 위 세 줄)를 쓴다. 넷째 줄은 항상 (0, 0, 0, 1)이라 저장하지 않는다.
// 셰이더는 '클립 시작 줄 + 지금 프레임' 줄에서 정점의 뼈 번호에 해당하는 픽셀을 읽어 스키닝한다.
public class BoneAnimationData : ScriptableObject
{
    // 셰이더는 프레임 사이를 보간하지 않는다. 화면 목표(60fps)와 같게 구워, 60fps로 돌 때도 동작이 끊겨 보이지 않게 한다.
    // 30으로 구우면 텍스처는 절반이지만 한 자세가 두 화면 프레임 동안 멈춰 있어 끊겨 보였다 (experiments/07).
    public const float FramesPerSecond = 60f;

    [System.Serializable]
    public struct Clip
    {
        public int startRow;   // 텍스처에서 이 클립 첫 프레임의 줄 번호
        public int frameCount;
        public bool loop;      // false면 마지막 프레임에서 멈춘다 (Dead)
    }

    [field: SerializeField] public Texture2D Texture { get; private set; }
    [field: SerializeField] public int BoneCount { get; private set; }

    // UnitState 순서(Idle, Move, Attack, Dead, Skill)로 들어 있다. 상태 번호로 바로 찾기 위해서다.
    [field: SerializeField] public Clip[] Clips { get; private set; }

    // 구운 모든 프레임의 정점을 덮는 상자 (렌더러 기준 좌표). 화면 밖 판정에 쓴다.
    // MeshRenderer는 메시의 기본 자세 상자만 쓰므로, 쓰러진 자세처럼 그 밖으로 나가는 프레임을 위해 따로 둔다.
    [field: SerializeField] public Bounds Bounds { get; private set; }

#if UNITY_EDITOR
    public void SetBaked(Texture2D texture, int boneCount, Clip[] clips, Bounds bounds)
    {
        Texture = texture;
        BoneCount = boneCount;
        Clips = clips;
        Bounds = bounds;
    }
#endif
}
