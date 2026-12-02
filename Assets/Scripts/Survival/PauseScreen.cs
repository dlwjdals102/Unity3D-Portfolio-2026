using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 일시 정지 화면. 오른쪽 위 버튼을 누르거나 앱이 뒤로 가면(홈 버튼, 전화) 게임을 멈춘다.
// 옆에 능력치 창을 두어, 지금까지 고른 강화와 지금 값을 보여 준다.
// 안드로이드 뒤로가기도 여기서 받는다. 전투와 레벨업 중이면 열고, 열려 있으면 닫는다.
// 레벨업 화면도 게임을 멈추므로(Time.timeScale = 0), 그 위에 열었다 닫을 때는 시간을 다시 흐르게 하지 않는다.
// 결과 화면과 그 직전(쓰러지는 동안)에는 열지 않는다. 결과 화면에 할 수 있는 일이 다 있고, 잘못 눌러 판을 잃지 않게 한다.
public class PauseScreen : MonoBehaviour
{
    [SerializeField] private SurvivalGame game;
    [SerializeField] private LevelUpScreen levelUp;

    [SerializeField] private GameObject panel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button exitButton;

    [Header("능력치 창")]
    [SerializeField] private PlayerUpgrades upgrades;
    [SerializeField] private TMPro.TextMeshProUGUI statsText;

    private void Awake()
    {
        pauseButton.onClick.AddListener(Open);
        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(Restart);
        exitButton.onClick.AddListener(Application.Quit); // 에디터에서는 아무 일도 하지 않는다
        panel.SetActive(false);
    }

    // 안드로이드 뒤로가기 버튼은 Input System에서 Escape 키로 들어온다.
    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (panel.activeSelf) Resume();
        else Open();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && !levelUp.IsOpen) Open(); // 레벨업 중이면 이미 멈춰 있어 그대로 둔다
    }

    private void Open()
    {
        if (game.CurrentPhase != SurvivalGame.Phase.Playing && !levelUp.IsOpen) return;
        statsText.text = upgrades.Summary(); // 연 순간의 값. 멈춰 있는 동안에는 바뀌지 않는다
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void Resume()
    {
        panel.SetActive(false);
        if (!levelUp.IsOpen) Time.timeScale = 1f;
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // 1스테이지, 1레벨부터 다시
    }
}
