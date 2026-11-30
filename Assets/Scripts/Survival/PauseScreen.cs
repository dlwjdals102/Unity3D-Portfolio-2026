using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 일시 정지 화면. 오른쪽 위 버튼을 누르거나 앱이 뒤로 가면(홈 버튼, 전화) 게임을 멈춘다.
// 레벨업과 결과 화면도 게임을 멈추므로(Time.timeScale = 0), 그것들이 떠 있거나 스테이지가 끝났으면 열지 않는다.
// 그래야 이 화면의 '계속하기'가 다른 화면이 멈춘 게임을 움직이지 않는다.
public class PauseScreen : MonoBehaviour
{
    [SerializeField] private SurvivalGame game;
    [SerializeField] private LevelUpScreen levelUp;

    [SerializeField] private GameObject panel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;

    private void Awake()
    {
        pauseButton.onClick.AddListener(Open);
        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(Restart);
        panel.SetActive(false);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Open();
    }

    private void Open()
    {
        if (game.CurrentPhase != SurvivalGame.Phase.Playing || levelUp.IsOpen) return;
        panel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void Resume()
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
    }

    private void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); // 1스테이지, 1레벨부터 다시
    }
}
