using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 스테이지가 끝났을 때의 화면. 클리어면 '다음 스테이지', 승리와 패배면 '다시 하기' 버튼 하나를 보인다.
// 보이는 동안 게임을 멈춘다 (레벨업 화면처럼 Time.timeScale = 0).
// 레벨업 화면이 열려 있으면 다 고른 뒤에 띄운다. 패배는 쓰러지는 모습을 잠깐 보여 준 뒤 띄운다.
// 정식 UI(SCOPE 8번)를 만들기 전의 최소 화면이다.
public class StageResultScreen : MonoBehaviour
{
    // 쓰러지는 동작이 끝날 즈음. 게임 시간이 아니라 실제 시간으로 잰다
    private const float LostDelay = 1.5f;

    [SerializeField] private SurvivalGame game;
    [SerializeField] private PlayerLevel level;
    [SerializeField] private LevelUpScreen levelUp;

    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text infoText;
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text buttonText;

    private bool waiting;     // 띄울 결과가 있는데 아직 띄우지 않았다
    private float showAt;     // 띄울 수 있는 가장 이른 실제 시간

    private void Awake()
    {
        button.onClick.AddListener(OnButton);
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
        int stage = game.Stage + 1;
        switch (game.CurrentPhase)
        {
            case SurvivalGame.Phase.StageCleared:
                titleText.text = $"스테이지 {stage} 클리어";
                infoText.text = $"레벨 {level.Level}";
                buttonText.text = "다음 스테이지";
                break;
            case SurvivalGame.Phase.Won:
                titleText.text = "승리";
                infoText.text = $"스테이지 {game.StageCount}개를 모두 버텼다\n레벨 {level.Level}";
                buttonText.text = "다시 하기";
                break;
            case SurvivalGame.Phase.Lost:
                titleText.text = "패배";
                infoText.text = $"스테이지 {stage}에서 쓰러졌다\n레벨 {level.Level}";
                buttonText.text = "다시 하기";
                break;
        }
        panel.SetActive(true);
        Time.timeScale = 0f;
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
