using Unity.Profiling;
using UnityEngine;

// 살아 있는 유닛의 공간 격자를 가진다. 프레임마다 유닛들이 움직이기 전에 한 번 다시 채운다.
// 실행 순서를 앞당겨, 같은 프레임의 모든 Unit.Update가 이번 프레임 위치로 채운 격자를 보게 한다.
[DefaultExecutionOrder(-100)]
public class UnitGrid : MonoBehaviour
{
    // 칸 크기는 밀어내기 거리(반지름 합 1m)보다 크게 잡아, 밀어내기 한 번이 칸 2 × 2 안팎만 보게 한다.
    // 더 작게 나누면 후보는 줄지만 비우고 훑을 칸이 늘어난다. 측정에서 격자 비용이 크게 나오면 다시 본다.
    private const float CellSize = 2f;

    // 전장 중심에서 가로세로 40m. 시작 대형(가로 약 36m, 세로 약 50m)과 밀려나는 여유를 덮는다.
    // 밖으로 나간 유닛은 가장자리 칸에 들어가 결과는 맞고, 그 칸만 붐빈다.
    private const float HalfExtent = 40f;
    private const int CellsPerSide = (int)(HalfExtent * 2f / CellSize);

    public static readonly SpatialGrid Grid = new SpatialGrid(
        new Vector2(-HalfExtent, -HalfExtent), CellSize, CellsPerSide, CellsPerSide);

    // 격자는 프레임 처음의 위치로 채운다. 같은 프레임 안에서 유닛이 움직이면 실제 위치와 칸이 그만큼 어긋난다.
    // 찾는 범위에 이 여유를 더해 어긋난 유닛도 빠지지 않게 한다.
    // 가장 빠른 이동 속도 3m/s로 0.1초(10fps 한 프레임) 움직이는 0.3m에, 밀려나는 거리를 더해 넉넉히 잡았다.
    public const float MoveMargin = 0.5f;

    // 이번 프레임에 격자에 넣은 유닛 중 가장 큰 반지름. 밀어내기가 찾을 범위를 정할 때 쓴다.
    public static float MaxRadius { get; private set; }

    private static readonly ProfilerMarker RebuildMarker = new ProfilerMarker("UnitGrid.Rebuild");

    private void Update()
    {
        using var marker = RebuildMarker.Auto();
        Grid.Clear();
        MaxRadius = 0f;
        foreach (Unit unit in Unit.Alive)
        {
            Grid.Add(unit);
            MaxRadius = Mathf.Max(MaxRadius, unit.Definition.Radius);
        }
    }
}
