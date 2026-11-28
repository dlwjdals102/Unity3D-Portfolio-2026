using System.Collections.Generic;
using UnityEngine;

// 바닥(XZ 평면)을 같은 크기의 칸으로 나누고, 칸마다 그 안에 있는 유닛을 담아 둔다.
// 가까운 유닛을 찾을 때 전체를 훑지 않고 주변 칸만 보기 위한 자료 구조다.
// 평지 전장이라 범위를 미리 정할 수 있어서, 딕셔너리 대신 고정 크기 배열을 쓴다.
public class SpatialGrid
{
    private readonly Vector2 origin;   // 격자 왼쪽 아래 모서리의 월드 좌표 (x, z)
    private readonly float cellSize;
    private readonly int width;        // x 방향 칸 수
    private readonly int height;       // z 방향 칸 수
    private readonly List<Unit>[] cells;

    public SpatialGrid(Vector2 origin, float cellSize, int width, int height)
    {
        this.origin = origin;
        this.cellSize = cellSize;
        this.width = width;
        this.height = height;

        // 칸마다 리스트를 처음에 한 번만 만든다. 이후에는 비우고 다시 채우기만 해서 GC가 생기지 않는다.
        cells = new List<Unit>[width * height];
        for (int i = 0; i < cells.Length; i++)
            cells[i] = new List<Unit>();
    }

    public void Clear()
    {
        foreach (List<Unit> cell in cells)
            cell.Clear();
    }

    public void Add(Unit unit)
    {
        Vector2Int cell = CellOf(unit.transform.position);
        cells[cell.y * width + cell.x].Add(unit);
    }

    // center에서 가로세로 range 안쪽에 걸친 칸의 유닛을 모두 results에 담는다.
    // 칸 단위로 담으므로 range보다 조금 먼 유닛도 섞인다. 정확한 거리는 부르는 쪽이 잰다.
    // 대신 center에서 range 안에 있는 유닛은 빠짐없이 들어간다.
    // 본 칸이 격자 전체였으면 true를 돌려준다. 범위를 넓혀 가며 찾는 쪽이 멈출 때를 알 수 있다.
    public bool Query(Vector3 center, float range, List<Unit> results)
    {
        results.Clear();
        Vector2Int min = CellOf(center - new Vector3(range, 0f, range));
        Vector2Int max = CellOf(center + new Vector3(range, 0f, range));

        for (int z = min.y; z <= max.y; z++)
        {
            for (int x = min.x; x <= max.x; x++)
                results.AddRange(cells[z * width + x]);
        }
        return min.x == 0 && min.y == 0 && max.x == width - 1 && max.y == height - 1;
    }

    // center에서 가로세로 range 안의 칸 중, 둘레 3 × 3칸에 ally가 아닌 살아 있는 유닛이 가장 많은 곳의 중심을 찾는다.
    // 한 칸만 세지 않고 둘레까지 세는 것은 넓은 범위 스킬(메테오)이 무리 전체를 덮는 자리를 고르기 위해서다.
    // 그런 유닛이 하나도 없으면 false.
    public bool TryFindDensestEnemyArea(Vector3 center, float range, Team ally, out Vector3 areaCenter)
    {
        Vector2Int min = CellOf(center - new Vector3(range, 0f, range));
        Vector2Int max = CellOf(center + new Vector3(range, 0f, range));
        int bestCount = 0;
        Vector2Int best = default;

        for (int z = min.y; z <= max.y; z++)
        {
            for (int x = min.x; x <= max.x; x++)
            {
                int count = 0;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nz < 0 || nx >= width || nz >= height) continue;
                        foreach (Unit unit in cells[nz * width + nx])
                            if (unit.Team != ally && !unit.IsDead) count++;
                    }
                }
                if (count > bestCount)
                {
                    bestCount = count;
                    best = new Vector2Int(x, z);
                }
            }
        }

        areaCenter = new Vector3(origin.x + (best.x + 0.5f) * cellSize, 0f, origin.y + (best.y + 0.5f) * cellSize);
        return bestCount > 0;
    }

    // 격자 밖의 위치는 가장자리 칸으로 몰아넣는다.
    // Add와 Query가 같은 규칙으로 몰아넣으므로, 밖으로 밀려난 유닛도 Query에서 빠지지 않는다.
    private Vector2Int CellOf(Vector3 position)
    {
        int x = Mathf.FloorToInt((position.x - origin.x) / cellSize);
        int z = Mathf.FloorToInt((position.z - origin.y) / cellSize);
        return new Vector2Int(Mathf.Clamp(x, 0, width - 1), Mathf.Clamp(z, 0, height - 1));
    }
}
