using UnityEngine;

// 서바이벌 전장의 경계. 바닥(가로세로 80m)과 공간 격자(UnitGrid, 중심에서 ±40m)에 맞춘 정사각형이다.
// 생성기는 이 안에만 적을 만들고, 플레이어는 이 밖으로 나가지 못한다.
public static class SurvivalArena
{
    // 바닥 끝(40m)에서 1m 안쪽. 캐릭터 몸(반지름 0.5m)이 바닥 밖으로 걸쳐 보이지 않게 한다.
    public const float HalfSize = 39f;

    public static bool Contains(Vector3 position) =>
        Mathf.Abs(position.x) <= HalfSize && Mathf.Abs(position.z) <= HalfSize;

    public static Vector3 Clamp(Vector3 position) => new Vector3(
        Mathf.Clamp(position.x, -HalfSize, HalfSize),
        position.y,
        Mathf.Clamp(position.z, -HalfSize, HalfSize));
}
