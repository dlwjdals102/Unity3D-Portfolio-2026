#!/bin/bash
# 측정 중인 기기의 GPU 클럭과 사용률을 0.5초마다 기록한다 (experiments/06).
# Exynos 기기는 루팅 없이 /sys/kernel/gpu/ 의 값을 읽을 수 있다. 케이블이 꽂혀 있어야 하므로 진단용 회차에만 쓴다.
# 사용: bash tools/log_gpu_clock.sh <출력 CSV> [초, 기본 330]
#   time_s: 기기 시각(유닉스 초). 기록기 CSV와는 파일 이름의 저장 시각으로 맞춘다.
#   clock_mhz: GPU 클럭, busy_pct: GPU 사용률
OUT="$1"
SECONDS_TO_LOG="${2:-330}"
ADB="/c/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"

echo "time_s,clock_mhz,busy_pct" > "$OUT"
# 기기 안에서 반복해 adb 왕복 지연이 간격에 섞이지 않게 한다.
MSYS_NO_PATHCONV=1 "$ADB" shell "end=\$((\$(date +%s) + $SECONDS_TO_LOG)); while [ \$(date +%s) -lt \$end ]; do
  t=\$(date +%s.%N); c=\$(cat /sys/kernel/gpu/gpu_clock); b=\$(cat /sys/kernel/gpu/gpu_busy);
  echo \"\$t,\$((c / 1000)),\${b%\\%}\"; sleep 0.5; done" | tr -d '\r ' >> "$OUT"
echo "saved $OUT ($(($(wc -l < "$OUT") - 1)) rows)"
