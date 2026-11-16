"""
FrameTimeRecorder가 남긴 CSV를 요약해 마크다운 표로 출력한다.

사용법:
    python tools/analyze_frametime.py measurements/frametime_A.csv [measurements/frametime_B.csv ...] [--skip 10] [--until 120] [--plot]

- 같은 폴더에 같은 시각 문자열의 thermal_*.csv가 있으면 함께 읽는다.
- 세션을 둘 이상 넣으면 세션 간 편차(측정 잡음) 표도 출력한다.
- 표 계산은 표준 라이브러리만 쓴다. --plot을 줄 때만 matplotlib이 필요하다.
"""
import argparse
import csv
import math
import os
import statistics
import sys

# present_wait_ms는 2026-11-17에 추가한 열이라 그 전 CSV에는 없다. 없는 열은 건너뛴다.
FRAME_COLUMNS = ("interval_ms", "main_ms", "render_ms", "gpu_ms", "present_wait_ms")

# 그래프 세로축 상한 기본값. 세션마다 축이 바뀌면 전후 그래프를 눈으로 비교할 수 없어서 고정한다.
# 부하가 큰 실험은 --ymax로 올리되, 서로 비교하는 그래프끼리는 같은 값을 쓴다.
DEFAULT_PLOT_MAX_MS = 50.0


def percentile(sorted_values, p):
    # nearest-rank: 값 사이를 보간하지 않고 실제로 측정된 값 하나를 고른다.
    rank = max(1, math.ceil(p / 100 * len(sorted_values)))
    return sorted_values[rank - 1]


def read_rows(path):
    with open(path, newline="", encoding="utf-8") as f:
        return [{k: float(v) for k, v in row.items()} for row in csv.DictReader(f)]


def in_window(rows, skip_s, until_s):
    return [r for r in rows if r["time_s"] >= skip_s and (until_s is None or r["time_s"] < until_s)]


def summarize_frames(rows, skip_s, until_s):
    rows = in_window(rows, skip_s, until_s)
    s = {"frames": len(rows), "duration_s": rows[-1]["time_s"] - rows[0]["time_s"]}
    for col in FRAME_COLUMNS:
        if col not in rows[0]:
            continue
        # GPU 시간이 비어(0) 있는 프레임이 있으므로 gpu_ms는 0을 통계에서 뺀다.
        # 기다림 시간의 0은 '기다리지 않았다'는 실제 값이라 그대로 둔다.
        values = sorted(r[col] for r in rows if col != "gpu_ms" or r[col] > 0)
        s[col] = {"median": statistics.median(values), "p99": percentile(values, 99)}
        s[col + "_missing"] = len(rows) - len(values)
    s["avg_fps"] = 1000 / statistics.fmean(r["interval_ms"] for r in rows)
    # 하위 1% fps: 가장 느린 1% 프레임의 경계(99번째 백분위 간격)를 fps로 바꾼 값.
    s["low1_fps"] = 1000 / s["interval_ms"]["p99"]
    return s


def summarize_thermal(rows):
    if not rows:
        return None
    return {
        "battery_start": rows[0]["battery_c"],
        "battery_end": rows[-1]["battery_c"],
        "status_max": max(r["thermal_status"] for r in rows),
        "headroom_start": rows[0]["headroom"],
        "headroom_end": rows[-1]["headroom"],
    }


def thermal_path_for(frame_path):
    folder, name = os.path.split(frame_path)
    return os.path.join(folder, name.replace("frametime_", "thermal_", 1))


def per_second(rows, col, reduce):
    buckets = {}
    for r in rows:
        if r[col] > 0:
            buckets.setdefault(int(r["time_s"]), []).append(r[col])
    seconds = sorted(buckets)
    return seconds, [reduce(buckets[s]) for s in seconds]


def plot_session(frame_path, frame_rows, thermal_rows, skip_s, until_s, max_ms):
    # --plot을 줄 때만 불러온다. 표만 볼 때는 matplotlib이 없어도 돈다.
    import matplotlib
    matplotlib.use("Agg")  # 창을 띄우지 않고 파일로만 저장
    import matplotlib.pyplot as plt
    plt.rcParams["font.family"] = "Malgun Gothic"  # 윈도우 기본 한글 글꼴
    plt.rcParams["axes.unicode_minus"] = False

    rows = in_window(frame_rows, skip_s, until_s)
    fig, (ax_frame, ax_temp) = plt.subplots(2, 1, figsize=(12, 7), sharex=True)

    # 10분이면 3만 개가 넘는 점이라 그대로는 읽을 수 없다. 1초 단위 중앙값으로 묶는다.
    for col, label in (("interval_ms", "프레임 간격"), ("main_ms", "메인 스레드"),
                       ("render_ms", "렌더 스레드"), ("gpu_ms", "GPU")):
        seconds, values = per_second(rows, col, statistics.median)
        ax_frame.plot(seconds, values, linewidth=1, label=f"{label} (1초 중앙값)")

    # 중앙값은 순간적인 튐을 가리므로, 1초 안에서 가장 긴 프레임 간격을 옅게 함께 그린다.
    seconds, spikes = per_second(rows, "interval_ms", max)
    ax_frame.plot(seconds, spikes, color="gray", alpha=0.4, linewidth=0.8, label="프레임 간격 (1초 최대)")
    ax_frame.axhline(1000 / 60, color="black", linestyle="--", linewidth=0.8, label="60fps (16.7ms)")
    ax_frame.set_ylim(0, max_ms)
    off_scale = sum(1 for v in spikes if v > max_ms)
    if off_scale:
        ax_frame.text(0.01, 0.95, f"{max_ms:g}ms를 넘는 튐이 있는 초: {off_scale}",
                      transform=ax_frame.transAxes, fontsize=8, va="top")
    ax_frame.set_ylabel("ms")
    ax_frame.legend(loc="upper right", fontsize=8)

    if thermal_rows:
        times = [r["time_s"] for r in thermal_rows]
        ax_temp.plot(times, [r["battery_c"] for r in thermal_rows], color="tab:red", label="배터리 온도 (°C)")
        ax_temp.set_ylabel("°C")
        # 축을 자동으로 두면 0.1°C 변화도 크게 부풀려 보이므로 범위를 고정한다.
        ax_temp.set_ylim(25, max(50, max(r["battery_c"] for r in thermal_rows) + 1))
        ax_headroom = ax_temp.twinx()
        ax_headroom.plot(times, [r["headroom"] for r in thermal_rows], color="tab:purple",
                         label="열 여유 (1.0 = SEVERE)")
        ax_headroom.set_ylabel("열 여유")
        ax_headroom.set_ylim(0, 1.1)
        lines = ax_temp.get_lines() + ax_headroom.get_lines()
        ax_temp.legend(lines, [line.get_label() for line in lines], loc="upper left", fontsize=8)
    else:
        ax_temp.text(0.5, 0.5, "온도 기록 없음", transform=ax_temp.transAxes, ha="center")
    ax_temp.set_xlabel("시간 (초)")

    fig.suptitle(os.path.basename(frame_path))
    fig.tight_layout()
    out_path = os.path.splitext(frame_path)[0] + ".png"
    fig.savefig(out_path, dpi=120)
    plt.close(fig)
    return out_path


def print_session(name, f, t):
    print(f"### {name}")
    print()
    print(f"- 분석 구간: {f['duration_s']:.1f}초, {f['frames']}프레임")
    print(f"- 평균 {f['avg_fps']:.1f} fps, 하위 1% {f['low1_fps']:.1f} fps")
    print()
    print("| 항목 | 중앙값 (ms) | 99번째 백분위 (ms) | 빈 값 |")
    print("|---|---|---|---|")
    for col in FRAME_COLUMNS:
        if col in f:
            print(f"| {col} | {f[col]['median']:.2f} | {f[col]['p99']:.2f} | {f[col + '_missing']} |")
    print()
    if t:
        print(f"- 배터리 온도: {t['battery_start']:.1f} → {t['battery_end']:.1f} °C")
        print(f"- 열 상태 최대: {t['status_max']:.0f}")
        print(f"- 열 여유: {t['headroom_start']:.3f} → {t['headroom_end']:.3f}")
    else:
        print("- 온도 기록 없음")
    print()


def print_spread(summaries):
    metrics = [
        ("평균 fps", lambda f: f["avg_fps"]),
        ("하위 1% fps", lambda f: f["low1_fps"]),
        ("interval 중앙값 (ms)", lambda f: f["interval_ms"]["median"]),
        ("interval 99% (ms)", lambda f: f["interval_ms"]["p99"]),
        ("main 중앙값 (ms)", lambda f: f["main_ms"]["median"]),
        ("render 중앙값 (ms)", lambda f: f["render_ms"]["median"]),
        ("gpu 중앙값 (ms)", lambda f: f["gpu_ms"]["median"]),
    ]
    if all("present_wait_ms" in f for f in summaries):
        metrics.append(("present_wait 중앙값 (ms)", lambda f: f["present_wait_ms"]["median"]))
    print(f"### 세션 간 편차 ({len(summaries)}회)")
    print()
    print("| 항목 | 평균 | 최소 | 최대 | 편차 (최대-최소) |")
    print("|---|---|---|---|---|")
    for label, get in metrics:
        values = [get(f) for f in summaries]
        print(f"| {label} | {statistics.fmean(values):.2f} | {min(values):.2f} | "
              f"{max(values):.2f} | {max(values) - min(values):.2f} |")
    print()


def main():
    parser = argparse.ArgumentParser(description="FrameTimeRecorder CSV 요약")
    parser.add_argument("frametime_csv", nargs="+")
    parser.add_argument("--skip", type=float, default=10.0,
                        help="앞에서 제외할 초 (기본 10, MEASUREMENT.md 기준)")
    parser.add_argument("--until", type=float, default=None,
                        help="이 초까지만 분석. 같은 데이터를 잘라 길이별 편차를 비교할 때 쓴다")
    parser.add_argument("--ymax", type=float, default=DEFAULT_PLOT_MAX_MS,
                        help="그래프 세로축 상한(ms). 비교하는 그래프끼리는 같은 값을 쓴다")
    parser.add_argument("--plot", action="store_true",
                        help="세션마다 CSV 옆에 같은 이름의 PNG 그래프를 저장")
    args = parser.parse_args()

    # 윈도우 기본 인코딩(cp949) 대신 UTF-8로 출력해 Git Bash와 .md 파일 저장에서 한글이 깨지지 않게 한다.
    sys.stdout.reconfigure(encoding="utf-8")

    window_end = "끝" if args.until is None else f"{args.until:g}초"
    print(f"분석 구간: {args.skip:g}초 ~ {window_end}")
    print()
    summaries = []
    for path in args.frametime_csv:
        frame_rows = read_rows(path)
        tpath = thermal_path_for(path)
        thermal_rows = read_rows(tpath) if os.path.exists(tpath) else []

        f = summarize_frames(frame_rows, args.skip, args.until)
        print_session(os.path.basename(path), f, summarize_thermal(thermal_rows))
        if args.plot:
            print(f"- 그래프: {plot_session(path, frame_rows, thermal_rows, args.skip, args.until, args.ymax)}")
            print()
        summaries.append(f)

    if len(summaries) > 1:
        print_spread(summaries)


if __name__ == "__main__":
    main()
