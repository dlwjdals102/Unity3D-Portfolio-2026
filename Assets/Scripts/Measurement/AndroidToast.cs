using UnityEngine;

// 안드로이드 토스트(화면 아래에 잠깐 뜨는 시스템 알림)를 띄운다.
// Unity 가 그리는 화면이 아니라 시스템이 그리므로 Canvas 나 드로우콜이 추가되지 않는다.
// 에디터에서는 콘솔 로그로 대신한다.
public static class AndroidToast
{
    public static void Show(string message)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            // 토스트는 안드로이드 UI 스레드에서만 띄울 수 있다. Unity 스크립트는 다른 스레드에서 돈다.
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                using (var toastClass = new AndroidJavaClass("android.widget.Toast"))
                using (AndroidJavaObject toast = toastClass.CallStatic<AndroidJavaObject>(
                           "makeText", activity, message, toastClass.GetStatic<int>("LENGTH_SHORT")))
                {
                    toast.Call("show");
                }
            }));
        }
#else
        Debug.Log($"[Toast] {message}");
#endif
    }
}
