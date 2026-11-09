using UnityEngine;

// 게임 시작 시 씬 로드 전에 한 번 실행되는 전역 설정.
public static class GameBootstrap
{
    private const int TargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        // 모바일은 targetFrameRate 가 기본값(-1)이면 30fps 로 제한된다.
        Application.targetFrameRate = TargetFrameRate;
    }
}
