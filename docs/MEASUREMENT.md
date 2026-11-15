# 측정 조건과 절차

모든 성능 수치는 이 문서의 조건으로 잰다. 조건을 바꾸면 이전 데이터와 비교하지 않는다.

## 기기

- Galaxy S21+ 국내판 (SM-G996N, Exynos 2100, Mali-G78 MP14), Vulkan

## 측정 조건 (2026-11-10 확정)

| 항목 | 조건 |
|---|---|
| 빌드 | 10분 기록: 릴리스 빌드 / 프로파일러 진단: Development Build |
| 화면 주사율 | 표준 60Hz |
| 화면 밝기 | 자동 밝기 끔, 50% 고정 |
| 케이블, 충전 | 측정 중 분리. 측정 사이에도 충전하지 않는다. 충전했다면 시작 배터리 온도가 직전 회차 시작 온도 ±1°C 안으로 내려올 때까지 식힌다 |
| Wi-Fi | 켬. 모든 측정에서 동일하게 유지. 자동 업데이트·백업 등 큰 다운로드가 없을 것 |
| 절전 모드, 배터리 | 절전 모드 끔, 잔량 50% 이상에서 시작 |
| 개발자 옵션 | 측정 세션에만 켬. 하위 설정은 모두 기본값 |
| 측정 시간 (비교) | 300초. 분석 시 앞 10초 제외 (근거는 아래 기준값 절) |
| 측정 시간 (지속 성능·발열) | 미정. 기준 버전 완성 후 15~20분을 한 번 재고, 클럭 하락이 언제 시작·안정되는지 보고 정한다 |
| 반복 | 같은 조건 3회 |
| 측정 간 냉각 | 그 전까지는 30분. 기준 버전 장시간 측정 결과로 다시 정한다 |
| 비교 규칙 | 길이가 같은 측정끼리만 비교한다 |
| 전투 시드 | 측정 시나리오를 만들 때 정한다. 대칭 전투의 순서 효과(DESIGN.md)와 500마리 부하 유지 방법을 함께 검토한다 |

## 10분 기록 절차

1. 개발자 옵션과 USB 디버깅을 켜고 케이블을 연결한다.
2. 릴리스 빌드로 Build And Run 해서 설치한다.
3. 케이블을 뺀다.
4. 앱을 실행한다. "측정 시작" 토스트를 확인한다.
5. `FrameTimeRecorder` 의 `durationSeconds` 만큼 지나면 "저장 완료" 토스트가 뜨고 앱이 종료된다. 중간에 끝내려면 뒤로가기.
6. 케이블을 연결하고 CSV만 실험별 폴더로 가져온다. `DEST` 는 실험마다 바꾼다.

```bash
DEST=measurements/01_empty_scene
ADB="/c/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
DIR=/storage/emulated/0/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files
mkdir -p "$DEST"
for f in $(MSYS_NO_PATHCONV=1 "$ADB" shell "ls $DIR/*.csv" | tr -d '\r'); do MSYS_NO_PATHCONV=1 "$ADB" pull "$f" "$DEST/"; done
```

7. 가져온 것을 확인한 뒤 휴대폰의 CSV를 지운다. 다음 실험과 섞이지 않게 하기 위해서다.

```bash
MSYS_NO_PATHCONV=1 "$ADB" shell "rm $DIR/*.csv"
```

8. 개발자 옵션을 끈다.

## 프로파일러 진단 절차

1. Development Build 로 Build And Run 한다.
2. 앱이 실행된 뒤 Profiler 창의 연결 대상 드롭다운에서 기기(`Samsung_SM G996N@ADB:...`)를 직접 선택한다.
   - `Play Mode` 로 둔 채 Autoconnect 에 기대면 몇 초 뒤 연결이 끊긴다. (2026-11-10 확인)
3. 프로파일러 창은 최근 프레임만 보관하므로 짧은 진단에만 쓴다. 장시간 수치는 10분 기록으로 잰다.

## 기록 파일

`measurements/<번호>_<실험 이름>/` 에 둔다. 이 폴더는 저장소에 올리지 않는다(.gitignore).
분석은 `python tools/analyze_frametime.py measurements/<폴더>/frametime_*.csv --plot`.

- `frametime_<시각>.csv`: `time_s, interval_ms, main_ms, render_ms, gpu_ms` (프레임마다)
- `thermal_<시각>.csv`: `time_s, battery_c, thermal_status, headroom` (5초마다)

## 기준값

### 빈 씬 측정 (2026-11-16, `measurements/01_empty_scene/`)

- 300초 × 3회. 열 상태는 세 회차 모두 0.
- **2회차 제외.** 1회차 뒤 충전해 시작 배터리 온도가 37.4°C 로 다른 회차(33.3, 34.6°C)보다 3~4°C 높았다.
  2회차를 넣으면 main 중앙값의 회차 간 편차가 0.35ms, 빼면 0.05ms 로 7배 차이가 났다.
  이 일로 "측정 사이 충전 금지" 조건을 추가했다.

### 비교 측정 길이: 300초

1·3회차를 앞부분만 잘라 회차 간 편차(최대-최소)를 비교했다.

| 분석 길이 | main 중앙값 | gpu 중앙값 | interval 99% | 하위 1% fps |
|---|---|---|---|---|
| 1분 | 0.26 | 0.56 | 0.53 | 1.12 |
| 2분 | 0.06 | 0.23 | 0.47 | 1.01 |
| 3분 | 0.04 | 0.15 | 0.34 | 0.73 |
| 약 5분 | 0.05 | 0.09 | 0.23 | 0.49 |

main 은 2분부터 안정되지만 gpu 와 꼬리 지표(99%, 하위 1%)는 5분까지 계속 줄어든다.
측정 비용은 실행 시간보다 냉각 시간이 크므로 300초를 유지한다.

### 측정 잡음 기준 (잠정)

300초 1·3회차 편차의 약 2배를 올림한 값. 두 회차만으로 낸 편차는 실제보다 작게 나오기 쉬워서 여유를 둔다.
기준 버전을 3회 측정하면 실제 게임 부하에서 다시 정한다.

| 지표 | 빈 씬 편차 | 이보다 작은 차이는 잡음으로 본다 |
|---|---|---|
| main 중앙값 | 0.05ms | 0.1ms |
| render 중앙값 | 0.00ms | 0.05ms |
| gpu 중앙값 | 0.09ms | 0.2ms |
| interval 99% | 0.23ms | 0.5ms |
| 하위 1% fps | 0.49 | 1 fps |

주의:
- 60fps 상한 때문에 작업이 16.7ms 안에 끝나는 한 평균 fps 와 interval 중앙값은 16.7ms 에 붙어 움직이지 않는다.
  이 구간의 전후 비교는 main / render / gpu 시간으로 한다.
- 모바일 GPU 는 할 일이 적으면 클럭을 낮춰 천천히 처리한다. 빈 씬의 gpu 14.6ms 는 GPU 가 바쁘다는 뜻이 아닐 수 있다.

### 미정

- 지속 성능 측정 길이, 냉각 시간: 기준 버전 장시간 측정 후
