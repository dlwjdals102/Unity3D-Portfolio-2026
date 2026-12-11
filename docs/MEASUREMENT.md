# 측정 원칙, 조건, 절차

모든 성능 수치는 이 문서의 조건으로 잰다. 조건을 바꾸면 이전 데이터와 비교하지 않는다.
실험별 결과는 [experiments/](experiments/)에 둔다.

## 기기

Galaxy S21+ 국내판 (SM-G996N, Exynos 2100, Mali-G78 MP14), Vulkan

## 측정 원칙

1. 에디터 수치는 성능 판단에 쓰지 않는다. 모든 수치는 실기기에서 잰다.
   작은 작업은 예외로, 실기기에서 잴 만한지 에디터에서 먼저 거를 수 있다 (2026-11-30, [14](experiments/14_mobile_ui.md)).
   같은 플레이 안에서 번갈아 재어 이득이나 비용의 크기를 어림하고, 판단 기준에 크게 못 미치면 실기기 측정을 생략한다. 생략한 이유와 대가를 실험 문서에 적고, 에디터 수치를 성능 주장으로 쓰지 않는다.
   GPU 비용, 발열, 유닛 수백 마리의 부하처럼 에디터와 휴대폰이 크게 다른 것은 거르지 않고 실기기에서 잰다.
2. 한 번에 변수 하나만 바꾼다.
   2026-11-10 프로파일러 연결 문제를 찾을 때, 기록기를 끈 것과 연결 대상 선택 방식을 함께 바꿔서 원인을 기록기로 잘못 짚었다.
3. 판단 기준과 가설은 숫자를 보기 전에 적는다.
4. 길이와 조건이 같은 측정끼리만 비교한다.
5. 비교는 분포(중앙값, 99번째 백분위, 하위 1%)로 한다. 한 번의 순간 수치를 쓰지 않는다.

## 측정 조건 (2026-11-10 확정, 이후 보강)

| 항목 | 조건 |
|---|---|
| 빌드 | 기록 측정: 릴리스 빌드. 프로파일러 진단: Development Build |
| 화면 주사율 | 표준 60Hz |
| 화면 밝기 | 자동 밝기 끔, 50% 고정 |
| 케이블, 충전 | 측정 중 분리. 측정 사이에도 충전하지 않는다. 충전했다면 시작 배터리 온도가 직전 회차 시작 온도 ±1°C 안으로 내려올 때까지 식힌다 (2026-11-16 추가) |
| Wi-Fi | 켬. 모든 측정에서 같게 유지한다. 자동 업데이트, 사진 백업 같은 큰 다운로드가 없어야 한다 |
| 절전 모드, 배터리 | 절전 모드 끔, 잔량 50% 이상에서 시작 |
| 개발자 옵션 | 측정 세션에만 켬. 하위 설정은 모두 기본값 |
| 측정 시간 (비교) | 300초. 분석할 때 앞 10초를 뺀다 (근거: [01 빈 씬 측정](experiments/01_empty_scene.md)) |
| 측정 시간 (지속 성능, 발열) | 1,200초(20분) × 1회. 기록기의 `durationSeconds`를 측정 동안만 1200으로 바꾼다. 약 13분에 발열과 클럭이 안정 상태에 들어가 15분은 부족할 수 있다. GPU 일이 크게 바뀐 뒤에 다시 잰다 (2026-11-24, 근거: [10 지속 성능](experiments/10_sustained.md)) |
| 반복 | 같은 조건 3회 |
| 측정 사이 냉각 | 30분 |
| 회차 유효성 | 첫 열 여유 기록이 0.66을 넘으면 칩이 덜 식은 것으로 보고 그 회차를 다시 잰다 (2026-11-17 추가, 근거: [02 기준 버전 측정](experiments/02_baseline.md)) |
| 전투 시드 | 12345 |

## 빌드할 씬

실험마다 빌드 목록에서 측정할 씬 하나만 켜고, 실험 문서에 어느 씬인지 적는다. 저장소의 기본값은 게임 본편인 서바이벌 씬(`Assets/Scenes/Survival.unity`)만 켜져 있다 (2026-11-30, 전에는 둘 다 켜져 있었다). Battle을 재기 전에는 Survival을 끄고 `Assets/Scenes/Battle.unity`만 켠다. 재고 나면 기본값으로 되돌린다.

| 실험 | 씬 |
|---|---|
| 빈 씬 측정 | `Assets/Scenes/SampleScene.unity` |
| 전투 측정 | `Assets/Scenes/Battle.unity` |
| 모바일 UI 확인 | `Assets/Scenes/Survival.unity` |
| 서바이벌의 가장 바쁜 순간 | `Assets/Scenes/Survival.unity`. 씬의 `PeakBenchmark`를 켜고 빌드하고, 재고 나면 끈다 ([17](experiments/17_survival_peak.md)) |

## 전투 측정 시나리오 (2026-11-16 확정)

- 화면: 가로 고정 (좌우 가로 회전 허용). 비슷한 군단 자동 전투 게임들이 가로를 쓰고, 전선이 화면의 긴 쪽을 따라 펼쳐진다.
- 유닛: 진영당 250마리 (합계 500), 25열 × 10행 대형. 탱커, 근접, 원거리를 순서대로 섞는다.
- 부하 유지: 유닛이 죽으면 같은 종류를 그 진영 대형 맨 뒤 줄에 바로 보충한다. 살아 있는 유닛은 항상 500마리다.
  이동, 탐색, 공격, 죽음, 투사체가 계속 섞여 실제 전투와 가장 비슷하고, 생성과 파괴 비용도 함께 잰다.
- 시드: 12345. 시작 위치에 ±0.3 흔들림을 주고, 보충 위치도 같은 난수에서 뽑는다.
  시작 조건은 매번 같지만, 실기기는 프레임 시간이 매번 달라서 전투의 세부 진행은 회차마다 갈라진다.
- 카메라: 고정. 500마리가 모두 화면 안에 들어온다 (에디터 16:9에서 확인. S21+ 는 20:9라 가로가 더 넓다).
- 기록기: Battle 씬에 배치, 300초.
- 대칭 전투의 순서 효과(DESIGN.md)는 보충 때문에 한쪽이 전멸하지 않으므로 부하 유지에 영향이 없다.

## 기록 절차

1. 개발자 옵션과 USB 디버깅을 켜고 케이블을 연결한다.
2. 릴리스 빌드로 Build And Run 해서 설치한다. Build Profiles에서 Development Build와 Autoconnect Profiler가 꺼져 있는지 확인한다.
3. Build And Run 직후 자동으로 켜진 앱은 측정에 쓰지 않는다. 뒤로가기로 끄고 케이블을 뺀다. 그대로 두면 케이블이 꽂힌 채 덜 식은 상태로 기록된다 (2026-11-19, [06](experiments/06_gpu_breakdown.md) 변형 A 첫 회차).
4. 앱을 다시 실행하고 "측정 시작" 토스트를 확인한다.
5. `FrameTimeRecorder`의 `durationSeconds` 만큼 지나면 "저장 완료" 토스트가 뜨고 앱이 종료된다. 중간에 끝내려면 뒤로가기를 누른다.
6. 케이블을 연결하고 CSV만 실험 폴더로 가져온다. `DEST`는 실험마다 바꾼다.

```bash
DEST=measurements/02_baseline
ADB="/c/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
DIR=/storage/emulated/0/Android/data/com.jm3d.mobile/files
mkdir -p "$DEST"
for f in $(MSYS_NO_PATHCONV=1 "$ADB" shell "ls $DIR/*.csv" | tr -d '\r'); do MSYS_NO_PATHCONV=1 "$ADB" pull "$f" "$DEST/"; done
```

패키지 이름은 2026-12-11에 Unity 템플릿 기본값(`com.UnityTechnologies.com.unity.template.urpblank`)에서 `com.jm3d.mobile`로 바꿨다. 그 전 빌드의 기록은 기본값 이름의 폴더에 저장됐다.

7. 가져온 파일을 확인하고 휴대폰의 CSV를 지운다. 다음 실험과 섞이지 않게 하기 위해서다.

```bash
MSYS_NO_PATHCONV=1 "$ADB" shell "rm $DIR/*.csv"
```

8. 개발자 옵션을 끈다.

## 프로파일러 진단 절차

1. Development Build로 Build And Run한다.
2. 앱이 실행되면 Profiler 창의 연결 대상 드롭다운에서 기기(`Samsung_SM G996N@ADB:...`)를 직접 고른다.
   `Play Mode`로 둔 채 Autoconnect에 기대면 몇 초 뒤 연결이 끊긴다 (2026-11-10 확인).
3. 프로파일러 창은 최근 프레임만 보관하므로 짧은 진단에만 쓴다. 긴 구간의 수치는 기록 측정으로 잰다.
4. 녹화를 멈추고 창 오른쪽 위의 저장 아이콘을 누른다. Unity 6는 파일 저장 창 없이 프로젝트의 `ProfilerCaptures/`에 저장하고 왼쪽 Captures List에 보여 준다.
   파일이 수백 MB라 저장소에 올리지 않는다 (`.gitignore`). 실험 문서에는 파일 이름을 적는다.
5. 프레임 하나를 골라 캡처하지 않는다. 고르는 사람의 판단이 들어가기 때문이다. 대신 Profile Analyzer(Window → Analysis → Profile Analyzer)로 기록 전체의 항목별 중앙값을 낸다.
   Single 탭 → Pull Data → 필요하면 앞쪽 프레임을 뺀 범위 선택 → Export → Marker table로 `measurements/NN_<이름>/main_thread.csv`를 저장한다.
   Filters의 Thread → Select에서 Render Thread로 바꾸고 Analyze를 다시 누른 뒤 `render_thread.csv`도 저장한다.
   Timeline 캡처가 필요하면 Frame Summary의 중앙값 프레임으로 이동해서 찍는다.
6. Development Build 수치는 릴리스보다 크다. 절대값이 아니라 항목 사이의 비율로 판단한다.

## 기록 파일

`measurements/NN_<실험 이름>/`에 둔다. 이 폴더는 저장소에 올리지 않는다 (`.gitignore`).

- `frametime_<시각>.csv`: `time_s, interval_ms, main_ms, render_ms, gpu_ms, present_wait_ms` (프레임마다)
  - `present_wait_ms`는 메인 스레드가 화면 표시(Present)를 기다린 시간이다. 2026-11-17에 추가해서 02 실험까지의 CSV에는 없다.
- `thermal_<시각>.csv`: `time_s, battery_c, thermal_status, headroom` (5초마다)

분석:

```bash
python tools/analyze_frametime.py measurements/<폴더>/frametime_*.csv --plot
```

## 지표 설명

### 한 프레임을 만드는 세 단계

메인 스레드가 게임 로직을 계산하고, 렌더 스레드가 그것을 GPU 명령으로 바꾸고, GPU가 실제로 그린다.
세 단계는 서로 다른 프레임을 동시에 처리한다 (메인 스레드가 프레임 4를 계산하는 동안 GPU는 프레임 3을 그린다).
그래서 프레임 간격은 세 시간의 합이 아니라 가장 느린 단계(병목)의 시간에 가깝다.

### 프레임 지표 (`frametime_*.csv`)

| 지표 | 뜻 |
|---|---|
| `interval_ms` | 이전 프레임 시작부터 이번 프레임 시작까지. 사용자가 느끼는 프레임 간격이고 fps의 근거다 |
| `main_ms` | 메인 스레드가 프레임 시작부터 일을 마칠 때까지 걸린 시간. 스크립트, 이동, 탐색, Animator 갱신 준비, 그릴 대상 정리가 들어간다. 기다린 시간이 섞일 수 있다 |
| `render_ms` | 렌더 스레드가 GPU 명령(드로우콜)을 만들어 넘기는 데 걸린 시간 |
| `gpu_ms` | GPU가 그리는 데 걸린 시간. 삼각형, 그림자, 스키닝이 들어간다 |
| `present_wait_ms` | 메인 스레드가 화면 표시(Present)를 기다린 시간. 앞선 프레임을 GPU나 렌더 스레드가 다 처리할 때까지 멈춰 있던 시간이다 |

### 통계

| 지표 | 뜻 |
|---|---|
| 평균 fps | 1000 ÷ 평균 `interval_ms` |
| 중앙값 | 값을 줄 세웠을 때 가운데 값. 가끔 튀는 프레임에 휘둘리지 않는 '보통 프레임' |
| 99번째 백분위 | 가장 느린 1% 프레임이 시작되는 경계 |
| 하위 1% fps | 99번째 백분위 간격을 fps로 바꾼 값. 끊김을 얼마나 느끼는지를 나타낸다 |
| 회차 간 편차 | 같은 조건 회차들의 최댓값 - 최솟값. 측정 잡음의 크기 |

### 온도 지표 (`thermal_*.csv`)

| 지표 | 뜻 | 주의 |
|---|---|---|
| `battery_c` | 배터리 온도(°C) | 칩과 떨어져 있어 칩 온도를 늦게 따라온다 |
| `thermal_status` | 안드로이드가 판단한 열 단계. 0 정상, 1 LIGHT, 2 MODERATE, 3 SEVERE, 4 CRITICAL, 5 EMERGENCY, 6 SHUTDOWN | 단계가 오르면 OS가 클럭을 낮춘다 |
| `headroom` | 심각 단계까지 남은 여유의 예측값. 1.0이 SEVERE 단계다 | 연속값이라 추세를 보기 좋다. 1.0에 닿으면 곧 클럭이 떨어진다 |

### 지표를 읽을 때

- 병목은 `main_ms`, `render_ms`, `gpu_ms` 중 가장 큰 쪽이다. 병목이 아닌 쪽을 빠르게 해도 프레임 간격은 거의 줄지 않는다.
- `main_ms`가 크면 `present_wait_ms`를 함께 본다. 기다림이 작으면 메인 스레드가 실제로 바쁜 것이고, 기다림이 크면 병목은 GPU나 렌더 스레드다.
- 60fps 상한 때문에 작업이 16.7ms 안에 끝나는 동안 평균 fps와 `interval_ms` 중앙값은 16.7ms에 붙어 움직이지 않는다. 이 구간의 전후 비교는 `main_ms`, `render_ms`, `gpu_ms`로 한다. 이때 생기는 기다림은 비용이 아니라 여유다.
- 모바일 GPU는 할 일이 적으면 클럭을 낮춰 천천히 처리한다. `gpu_ms`가 크다고 GPU가 바쁘다고 볼 수 없다.
- `gpu_ms`는 한 프레임의 GPU 작업이 시작해서 끝날 때까지의 시간이다. 앞뒤 프레임의 작업이 겹쳐 처리되므로 GPU가 바쁜 시간과 같지 않고, 프레임 간격보다 길 수 있다. GPU 일이 늘고 준 방향을 비교하는 데 쓴다 (근거: [06 GPU 비용 나누기](experiments/06_gpu_breakdown.md)).
- 프레임 페이싱 때문에 프레임 간격은 화면 주기(16.7ms)의 배수(약 17, 33, 50ms)로 나뉜다. 그래서 `interval_ms` 중앙값은 계단처럼 움직인다. 목표(60fps)에 얼마나 가까운지는 평균 fps와 '약 17ms로 나온 프레임의 비율'로 본다. 분포는 프레임마다 가장 가까운 화면 주기 배수로 나눠 센다. 25ms 미만이 '약 17ms', 25~42ms가 '약 33ms', 42~58ms가 '약 50ms'다 (2026-11-23, [07](experiments/07_bone_texture.md)). 06까지는 2ms 단위로 묶어 셌다.
- GPU 클럭과 사용률은 루팅 없이 adb로 읽을 수 있다 (`bash tools/log_gpu_clock.sh <출력 CSV>`, 0.5초 간격). 케이블이 필요해 진단용 회차에만 쓴다.
- 열 여유가 1.0 근처에 닿은 뒤 모든 시간이 함께 늘어나면, 코드가 아니라 발열로 클럭이 떨어진 것이다.

## 현재 기준값

### 측정 잡음 기준 (잠정)

이 값보다 작은 차이는 잡음으로 본다. 조건을 지킨 회차 편차의 약 2배를 올림한 값이다.
전후를 비교할 때는 두 측정 중 부하가 큰 쪽에 해당하는 열을 쓴다.

| 지표 | 빈 씬 (2026-11-16) | 부하 상태 (2026-11-18 갱신) |
|---|---|---|
| `main_ms` 중앙값 | 0.1ms | 3ms |
| `render_ms` 중앙값 | 0.05ms | 2ms |
| `gpu_ms` 중앙값 | 0.2ms | 3ms |
| `interval_ms` 중앙값 | | 4ms |
| `interval_ms` 99번째 백분위 | 0.5ms | 45ms |
| 하위 1% fps | 1fps | 3fps |

출처: [01 빈 씬 측정](experiments/01_empty_scene.md) 1·3회차.
부하 상태는 [02 기준 버전 측정](experiments/02_baseline.md) 1·3회차와 [04 공간 격자](experiments/04_spatial_grid.md) 세 회차 중 편차가 큰 쪽을 썼다. `main_ms`는 02, 나머지는 04에서 왔다.
02에서 처음 정한 값(`render_ms` 0.3ms, `gpu_ms` 0.5ms, `interval_ms` 중앙값 1ms, 99% 5ms, 하위 1% 0.2fps)은 조건을 지킨 회차가 둘뿐이라 잡음을 작게 봤다. 99번째 백분위와 하위 1% fps는 GPU가 느린 구간이 회차마다 다른 때에 생겨 크게 흔들린다.
02의 2회차는 냉각 조건을 어겨 잡음 기준 계산에서 뺐다.

## 미정

없음 (2026-11-24, 지속 성능 측정 길이를 정했다).
