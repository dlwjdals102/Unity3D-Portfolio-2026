using System;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

// 측정용 기록기.
// 프레임마다 실제 프레임 간격과 CPU/GPU 시간을, 몇 초마다 기기 온도 상태를 미리 잡아 둔 배열에 쌓고,
// 지정 시간이 지나면 CSV로 저장한 뒤 앱을 종료한다.
// 뒤로가기 버튼을 누르거나 앱이 백그라운드로 가면 그때까지의 기록을 저장한다.
// 측정 도중에는 메모리 할당과 파일 쓰기를 하지 않고, 화면에도 아무것도 그리지 않는다.
public class FrameTimeRecorder : MonoBehaviour
{
    [SerializeField] private float durationSeconds = 600f;

    // 120Hz 화면에서도 배열이 넘치지 않도록 잡은 여유분.
    private const int MaxFramesPerSecond = 120;

    // FrameTimingManager에서 한 번에 받아오는 최대 프레임 수.
    // 보통은 프레임마다 새 기록이 1개씩 나오지만, 밀렸을 때 놓치지 않도록 여유를 둔다.
    private const int TimingBufferSize = 4;

    // 온도는 천천히 변하고 JNI 호출마다 할당이 생기므로 몇 초에 한 번만 읽는다.
    private const float ThermalIntervalSeconds = 5f;

    // 저장 완료 토스트를 읽을 시간을 준 뒤 앱을 종료한다.
    private const float QuitDelaySeconds = 2f;

    private struct ThermalSample
    {
        public float timeSec;        // Start 이후 경과 시간. 프레임 기록과 기준점이 몇 프레임 어긋나지만 5초 간격에서는 무시할 수준
        public float batteryTempC;
        public int thermalStatus;
        public float thermalHeadroom;
    }

    private struct Sample
    {
        public float timeSec;        // 첫 프레임 시작 후 경과 시간
        public float intervalMs;     // 직전 프레임 시작 → 이 프레임 시작. 사용자가 체감하는 프레임 간격
        public float mainThreadMs;
        public float renderThreadMs;
        public float gpuMs;
        public float presentWaitMs;  // 메인 스레드가 화면 표시(Present)를 기다린 시간. `main_ms`에 일한 시간과 기다린 시간이 섞였는지 가르기 위해 남긴다
    }

    private readonly FrameTiming[] timings = new FrameTiming[TimingBufferSize];
    private Sample[] samples;
    private int count;
    private ulong firstFrameStart;
    private ulong lastFrameStart;
    private double msPerTick;
    private float stopAt;
    private bool finished;
    private float quitAt;

    private ThermalSample[] thermalSamples;
    private int thermalCount;
    private float startRealtime;
    private float nextThermalAt;

    private void Start()
    {
        samples = new Sample[Mathf.CeilToInt(durationSeconds * MaxFramesPerSecond)];
        msPerTick = 1000.0 / FrameTimingManager.GetCpuTimerFrequency();
        startRealtime = Time.realtimeSinceStartup;
        stopAt = startRealtime + durationSeconds;

        AndroidThermal.Init();
        thermalSamples = new ThermalSample[Mathf.CeilToInt(durationSeconds / ThermalIntervalSeconds) + 1];
        nextThermalAt = startRealtime; // 시작 시점 온도부터 기록

        AndroidToast.Show($"측정 시작: {durationSeconds:F0}초. 뒤로가기로 중단");
    }

    private void Update()
    {
        if (finished)
        {
            if (Time.realtimeSinceStartup >= quitAt)
                Application.Quit(); // 에디터에서는 아무 일도 하지 않는다
            return;
        }

        FrameTimingManager.CaptureFrameTimings();
        uint received = FrameTimingManager.GetLatestTimings(TimingBufferSize, timings);

        // timings[0]이 가장 최근 프레임이다.
        // 오래된 것부터 처리하고, 이미 기록한 프레임은 시작 시각으로 걸러낸다.
        for (int i = (int)received - 1; i >= 0; i--)
        {
            ulong frameStart = timings[i].frameStartTimestamp;
            if (frameStart <= lastFrameStart) continue;

            if (lastFrameStart == 0)
            {
                // 첫 프레임은 직전 프레임이 없어 간격을 낼 수 없으므로 기준점으로만 쓴다.
                firstFrameStart = frameStart;
            }
            else if (count < samples.Length)
            {
                samples[count++] = new Sample
                {
                    timeSec = (float)((frameStart - firstFrameStart) * msPerTick / 1000.0),
                    intervalMs = (float)((frameStart - lastFrameStart) * msPerTick),
                    mainThreadMs = (float)timings[i].cpuMainThreadFrameTime,
                    renderThreadMs = (float)timings[i].cpuRenderThreadFrameTime,
                    gpuMs = (float)timings[i].gpuFrameTime,
                    presentWaitMs = (float)timings[i].cpuMainThreadPresentWaitTime,
                };
            }

            lastFrameStart = frameStart;
        }

        float now = Time.realtimeSinceStartup;
        if (now >= nextThermalAt && thermalCount < thermalSamples.Length)
        {
            thermalSamples[thermalCount++] = new ThermalSample
            {
                timeSec = now - startRealtime,
                batteryTempC = AndroidThermal.BatteryTemperature(),
                thermalStatus = AndroidThermal.ThermalStatus(),
                thermalHeadroom = AndroidThermal.ThermalHeadroom(),
            };
            nextThermalAt += ThermalIntervalSeconds;
        }

        // 안드로이드 뒤로가기 버튼은 Input System에서 Escape 키로 들어온다.
        bool backPressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;

        if (now >= stopAt || count == samples.Length || backPressed)
            Finish();
    }

    // 홈 버튼이나 최근 앱 화면으로 나가면 그 뒤의 측정은 무효이므로, 그때까지의 기록을 저장한다.
    // 최근 앱 화면에서 강제 종료할 때도 먼저 이 호출을 거치므로 기록이 사라지지 않는다.
    private void OnApplicationPause(bool paused)
    {
        if (paused && !finished)
            Finish();
    }

    private void Finish()
    {
        finished = true;

        // 여기서부터는 측정이 끝난 뒤라 할당과 파일 쓰기를 해도 된다.
        var csv = new StringBuilder(64 + count * 48);
        csv.AppendLine("time_s,interval_ms,main_ms,render_ms,gpu_ms,present_wait_ms");
        CultureInfo inv = CultureInfo.InvariantCulture;
        for (int i = 0; i < count; i++)
        {
            Sample s = samples[i];
            csv.Append(s.timeSec.ToString("F3", inv)).Append(',')
               .Append(s.intervalMs.ToString("F3", inv)).Append(',')
               .Append(s.mainThreadMs.ToString("F3", inv)).Append(',')
               .Append(s.renderThreadMs.ToString("F3", inv)).Append(',')
               .Append(s.gpuMs.ToString("F3", inv)).Append(',')
               .Append(s.presentWaitMs.ToString("F3", inv)).Append('\n');
        }

        var thermalCsv = new StringBuilder(64 + thermalCount * 32);
        thermalCsv.AppendLine("time_s,battery_c,thermal_status,headroom");
        for (int i = 0; i < thermalCount; i++)
        {
            ThermalSample t = thermalSamples[i];
            thermalCsv.Append(t.timeSec.ToString("F3", inv)).Append(',')
                      .Append(t.batteryTempC.ToString("F1", inv)).Append(',')
                      .Append(t.thermalStatus.ToString(inv)).Append(',')
                      .Append(t.thermalHeadroom.ToString("F3", inv)).Append('\n');
        }

        // 두 파일을 같은 시각 문자열로 묶어 한 세션임을 알 수 있게 한다.
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string framePath = Path.Combine(Application.persistentDataPath, $"frametime_{stamp}.csv");
        string thermalPath = Path.Combine(Application.persistentDataPath, $"thermal_{stamp}.csv");
        File.WriteAllText(framePath, csv.ToString());
        File.WriteAllText(thermalPath, thermalCsv.ToString());
        Debug.Log($"[FrameTimeRecorder] {count} frames, {thermalCount} thermal samples -> {framePath}");

        AndroidToast.Show($"저장 완료: {count}프레임");
        quitAt = Time.realtimeSinceStartup + QuitDelaySeconds;
    }
}
