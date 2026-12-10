using UnityEngine;

// 게임 시작 시 씬 로드 전에 한 번 실행되는 전역 설정.
public static class GameBootstrap
{
    private const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // 모바일은 targetFrameRate가 기본값(-1)이면 30fps로 제한된다.
        Application.targetFrameRate = TargetFrameRate;

        // Unity 기본값은 시스템 화면 꺼짐 시간을 따른다. 그대로 두면 화면을 만지지 않는 측정 도중에
        // 화면이 꺼지고, 기록도 그 시점에 끝난다.
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }
}
