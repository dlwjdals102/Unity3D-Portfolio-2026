using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 일시 정지 화면. 오른쪽 위 버튼을 누르거나 앱이 뒤로 가면(홈 버튼, 전화) 게임을 멈춘다.
// 레벨업과 결과 화면도 게임을 멈추므로(Time.timeScale = 0), 그것들이 떠 있거나 스테이지가 끝났으면 열지 않는다.
// 그래야 이 화면의 '계속하기'가 다른 화면이 멈춘 게임을 움직이지 않는다.
// 안드로이드 뒤로가기도 여기서 받는다. 전투 중이면 열고, 열려 있으면 닫고, 레벨업과 결과 화면에서는 앱을 나간다.
public class PauseScreen : MonoBehaviour
{
    [SerializeField] private SurvivalGame game;
    [SerializeField] private LevelUpScreen levelUp;

    [SerializeField] private GameObject panel;
    [SerializeField] private Button pauseButton;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button restartButton;
    [SerializeField] private Button exitButton;

    private void Awake()
    {
        pauseButton.onClick.AddListener(Open);
        resumeButton.onClick.AddListener(Resume);
        restartButton.onClick.AddListener(Restart);
        exitButton.onClick.AddListener(LeaveApp);
        panel.SetActive(false);
    }

    // 안드로이드 뒤로가기 버튼은 Input System에서 Escape 키로 들어온다.
    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;

        if (panel.activeSelf) Resume();
        else if (CanOpen) Open();
        else LeaveApp();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) Open();
    }

    private bool CanOpen => game.CurrentPhase == SurvivalGame.Phase.Playing && !levelUp.IsOpen;

    private void Open()
    {
        if (!CanOpen) return;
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

    // 앱을 끝내지 않고 뒤로 보낸다(홈 버튼과 같다). Unity 문서가 Application.Quit보다 권하는 방식이고, 돌아오면 하던 판이 남아 있다.
    // 에디터에서는 아무 일도 하지 않는다.
    private static void LeaveApp()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            activity.Call<bool>("moveTaskToBack", true);
#endif
    }
}
