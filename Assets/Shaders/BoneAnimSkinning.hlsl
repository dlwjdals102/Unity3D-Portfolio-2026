#ifndef BONE_ANIM_SKINNING_INCLUDED
#define BONE_ANIM_SKINNING_INCLUDED

// 구운 뼈 애니메이션 텍스처로 정점을 스키닝한다 (experiments/07).
// 텍스처 한 줄이 한 프레임이고, 뼈 하나가 픽셀 3개(스키닝 행렬의 위 세 줄)를 쓴다. BoneAnimationBaker가 만든다.
// SkinnedMeshRenderer의 GPU 스키닝 단계가 하던 계산을 정점 셰이더에서 직접 한다.

// 굽기와 같은 값이어야 한다 (BoneAnimationData.FramesPerSecond).
#define BONE_ANIM_FPS 60.0

// 상태가 바뀔 때 이전 클립과 섞는 시간(초). Animator 컨트롤러(Unit.controller)의 전환 시간과 같다.
#define BONE_ANIM_BLEND_SECONDS 0.1

// 행렬 값을 정확히 읽어야 하므로 필터링 없이 픽셀 하나를 그대로 읽는다(LOAD). 샘플러가 필요 없다.
TEXTURE2D(_BoneAnimTex);

// 지금 읽을 텍스처 줄. '클립 시작 줄 + 재생 시작 뒤 지난 프레임 수'다.
// 반복 클립은 프레임 수로 감고, 한 번 재생하는 클립은 마지막 프레임에서 멈춘다.
// 시간은 _Time.y(레벨 로드 뒤 경과 시간)를 쓴다. 재생 시작 시각도 같은 기준(Time.timeSinceLevelLoad)으로 넘겨야 한다.
int BoneAnimRow(float startRow, float frameCount, float loop, float startTime)
{
    float frame = max(floor((_Time.y - startTime) * BONE_ANIM_FPS), 0.0);
    frame = loop > 0.5 ? fmod(frame, frameCount) : min(frame, frameCount - 1.0);
    return (int)(startRow + frame);
}

float3x4 BoneAnimMatrix(int row, uint bone)
{
    int x = (int)bone * 3;
    return float3x4(
        LOAD_TEXTURE2D(_BoneAnimTex, int2(x, row)),
        LOAD_TEXTURE2D(_BoneAnimTex, int2(x + 1, row)),
        LOAD_TEXTURE2D(_BoneAnimTex, int2(x + 2, row)));
}

// 정점 하나의 스키닝 행렬. 정점이 붙은 뼈 최대 4개의 행렬을 가중치로 섞는다.
float3x4 BoneAnimSkinMatrix(int row, uint4 indices, float4 weights)
{
    return BoneAnimMatrix(row, indices.x) * weights.x
         + BoneAnimMatrix(row, indices.y) * weights.y
         + BoneAnimMatrix(row, indices.z) * weights.z
         + BoneAnimMatrix(row, indices.w) * weights.w;
}

// 스키닝 행렬로 위치, 법선, 탄젠트를 옮긴다. 결과는 오브젝트 좌표다.
// 법선과 탄젠트는 위치 이동이 없는 3 × 3 부분만 쓴다. 비균등 스케일이 없는 캐릭터라 역전치 행렬이 필요 없다.
void BoneAnimApply(float3x4 m, inout float3 positionOS, inout float3 normalOS, inout float4 tangentOS)
{
    positionOS = mul(m, float4(positionOS, 1.0));
    normalOS = normalize(mul((float3x3)m, normalOS));
    tangentOS.xyz = normalize(mul((float3x3)m, tangentOS.xyz));
}

#endif
