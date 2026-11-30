using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 스테이지가 끝났을 때의 화면. 클리어면 '다음 스테이지', 승리와 패배면 '다시 하기' 버튼을 보이고, 그 아래에 '게임 종료'를 둔다.
// 보이는 동안 게임을 멈춘다 (레벨업 화면처럼 Time.timeScale = 0).
// 레벨업 화면이 열려 있으면 다 고른 뒤에 띄운다. 패배는 쓰러지는 모습을 잠깐 보여 준 뒤 띄운다.
public class StageResultScreen : MonoBehaviour
{
    // 쓰러지는 동작이 끝날 즈음. 게임 시간이 아니라 실제 시간으로 잰다
    private const float LostDelay = 1.5f;

    private static readonly Color ClearedColor = new Color(0.45f, 0.9f, 0.35f);
    private static readonly Color WonColor = new Color(1f, 0.82f, 0.25f);
    private static readonly Color LostColor = new Color(0.9f, 0.35f, 0.3f);

    [SerializeField] private SurvivalGame game;
    [SerializeField] private PlayerLevel level;
    [SerializeField] private LevelUpScreen levelUp;

    [SerializeField] private GameObject panel;
    [Tooltip("상자 위쪽의 색 띠")]
    [SerializeField] private Image accent;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text buttonText;
    [SerializeField] private Button quitButton;

    [Header("기록 (오른쪽 값)")]
    [SerializeField] private TMP_Text stageValue;
    [SerializeField] private TMP_Text levelValue;
    [SerializeField] private TMP_Text killsValue;
    [SerializeField] private TMP_Text timeValue;

    private bool waiting;     // 띄울 결과가 있는데 아직 띄우지 않았다
    private float showAt;     // 띄울 수 있는 가장 이른 실제 시간

    private void Awake()
    {
        button.onClick.AddListener(OnButton);
        quitButton.onClick.AddListener(Application.Quit); // 에디터에서는 아무 일도 하지 않는다
        panel.SetActive(false);
    }

    private void OnEnable() => game.PhaseChanged += OnPhaseChanged;
    private void OnDisable() => game.PhaseChanged -= OnPhaseChanged;

    private void OnPhaseChanged(SurvivalGame.Phase phase)
    {
        if (phase == SurvivalGame.Phase.Playing) return;
        waiting = true;
        showAt = Time.unscaledTime + (phase == SurvivalGame.Phase.Lost ? LostDelay : 0f);
    }

    private void Update()
    {
        if (!waiting || Time.unscaledTime < showAt || levelUp.IsOpen) return;
        waiting = false;
        Show();
    }

    private void Show()
    {
        switch (game.CurrentPhase)
        {
            case SurvivalGame.Phase.StageCleared:
                SetHeader($"스테이지 {game.Stage + 1} 클리어", ClearedColor, "다음 스테이지");
                break;
            case SurvivalGame.Phase.Won:
                SetHeader("승리", WonColor, "다시 하기");
                break;
            case SurvivalGame.Phase.Lost:
                SetHeader("패배", LostColor, "다시 하기");
                break;
        }

        int seconds = Mathf.FloorToInt(game.SurvivedSeconds);
        stageValue.text = $"{game.Stage + 1} / {game.StageCount}";
        levelValue.text = level.Level.ToString();
        killsValue.text = game.Kills.ToString();
        timeValue.text = $"{seconds / 60}분 {seconds % 60}초";

        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void SetHeader(string title, Color color, string buttonLabel)
    {
        titleText.text = title;
        accent.color = color;
        buttonText.text = buttonLabel;
    }

    private void OnButton()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        if (game.CurrentPhase == SurvivalGame.Phase.StageCleared)
            game.StartNextStage();
        else
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // 처음(1스테이지, 1레벨)부터 다시
    }

    // 씬을 벗어나며 멈춘 채로 남지 않게 한다.
    private void OnDestroy() => Time.timeScale = 1f;
}
