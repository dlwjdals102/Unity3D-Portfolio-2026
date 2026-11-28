using TMPro;
using UnityEngine;

// 화면 위쪽의 스테이지 번호와 남은 시간(초). 보이는 값(정수 초)이 바뀔 때만 UI에 넣어 Canvas를 불필요하게 다시 그리지 않는다.
// 정식 UI(SCOPE 8번)를 만들기 전의 최소 표시다.
public class StageHud : MonoBehaviour
{
    [SerializeField] private SurvivalGame game;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private TMP_Text timeText;

    private int shownStage = -1;
    private int shownSeconds = -1;

    private void Update()
    {
        // 0.2초가 남았을 때 0으로 보이지 않게 올림한다. 0이 보이는 순간 스테이지가 끝난다.
        int seconds = Mathf.CeilToInt(game.RemainingSeconds);
        if (game.Stage == shownStage && seconds == shownSeconds) return;

        if (game.Stage != shownStage) stageText.text = $"스테이지 {game.Stage + 1} / {game.StageCount}";
        shownStage = game.Stage;
        shownSeconds = seconds;
        timeText.text = seconds.ToString();
    }
}
