using UnityEngine;

// 스테이지마다의 시간과 적 구성. Assets/Data/Tables/stages.csv를 변환 메뉴(Tools/Data/Import Tables)가 읽어 채운다.
// 여기서 직접 고치면 다음에 표를 읽을 때 덮인다. 적 종류(enemies)만 여기서 정한다.
[CreateAssetMenu(menuName = "Game/Stage Table")]
public class StageTable : ScriptableObject
{
    [System.Serializable]
    public struct Stage
    {
        public float seconds;     // 버틸 시간
        public float startRate;   // 시작할 때의 초당 생성 수
        public float endRate;     // 끝날 때의 초당 생성 수
        public float[] weights;   // 적 종류별 비율. enemies와 같은 순서이고, 0이면 나오지 않는다
        public float hpScale;     // 적 체력에 곱하는 값
        public float damageScale; // 적 공격력에 곱하는 값
    }

    [Tooltip("표의 열(melee, ranged, tank, fast, elite)과 같은 순서")]
    [SerializeField] private UnitDefinition[] enemies;
    [SerializeField] private Stage[] stages;

    public int Count => stages.Length;
    public Stage this[int stage] => stages[stage]; // 0부터 센다
    public UnitDefinition Enemy(int type) => enemies[type];
}
