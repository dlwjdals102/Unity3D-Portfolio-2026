using UnityEngine;

// 안드로이드 기기의 온도 상태를 읽는다.
// JNI 호출마다 작은 GC 할당이 생기므로 프레임마다 부르지 말고 몇 초에 한 번만 부른다.
// 에디터와 다른 플랫폼에서는 값이 없음을 뜻하는 NaN / -1 을 돌려준다.
public static class AndroidThermal
{
#if UNITY_ANDROID && !UNITY_EDITOR
    private static AndroidJavaObject activity;
    private static AndroidJavaObject powerManager;
    private static AndroidJavaObject batteryFilter;

    public static void Init()
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        powerManager = activity.Call<AndroidJavaObject>("getSystemService", "power");
        batteryFilter = new AndroidJavaObject("android.content.IntentFilter",
            "android.intent.action.BATTERY_CHANGED");
    }

    // 배터리 온도(°C). 칩 온도를 늦게 따라가는 간접 지표다.
    public static float BatteryTemperature()
    {
        // 리시버 없이 등록하면 마지막 배터리 상태(sticky intent)만 돌려받는다.
        using (AndroidJavaObject intent = activity.Call<AndroidJavaObject>("registerReceiver", null, batteryFilter))
            return intent.Call<int>("getIntExtra", "temperature", 0) / 10f;
    }

    // 0 NONE, 1 LIGHT, 2 MODERATE, 3 SEVERE, 4 CRITICAL, 5 EMERGENCY, 6 SHUTDOWN (API 29+)
    public static int ThermalStatus()
    {
        return powerManager.Call<int>("getCurrentThermalStatus");
    }

    // 1.0 이 SEVERE 단계에 해당하는 여유 지표 (API 30+). 기기가 지원하지 않으면 NaN.
    public static float ThermalHeadroom()
    {
        return powerManager.Call<float>("getThermalHeadroom", 0);
    }
#else
    public static void Init() { }
    public static float BatteryTemperature() => float.NaN;
    public static int ThermalStatus() => -1;
    public static float ThermalHeadroom() => float.NaN;
#endif
}
