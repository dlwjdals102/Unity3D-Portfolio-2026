# 측정 원칙, 조건, 절차

모든 성능 수치는 이 문서의 조건으로 잰다. 조건을 바꾸면 이전 데이터와 비교하지 않는다.
실험별 결과는 [experiments/](experiments/)에 둔다.

## 기기

Galaxy S21+ 국내판 (SM-G996N, Exynos 2100, Mali-G78 MP14), Vulkan

## 측정 원칙

1. 에디터 수치는 성능 판단에 쓰지 않는다. 모든 수치는 실기기에서 잰다.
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
| 측정 시간 (지속 성능, 발열) | 미정. 프레임이 목표 근처까지 올라온 뒤 15~20분을 한 번 재고 정한다. 발열은 부하에 따라 달라서 지금 부하로 정하지 않는다 (2026-11-17) |
| 반복 | 같은 조건 3회 |
| 측정 사이 냉각 | 30분 |
| 회차 유효성 | 첫 열 여유 기록이 0.66을 넘으면 칩이 덜 식은 것으로 보고 그 회차를 다시 잰다 (2026-11-17 추가, 근거: [02 기준 버전 측정](experiments/02_baseline.md)) |
| 전투 시드 | 12345 |

## 빌드할 씬

실험마다 빌드 목록에 씬을 하나만 넣고, 실험 문서에 어느 씬인지 적는다.

| 실험 | 씬 |
|---|---|
| 빈 씬 측정 | `Assets/Scenes/SampleScene.unity` |
| 전투 측정 | `Assets/Scenes/Battle.unity` |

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
3. 케이블을 뺀다.
4. 앱을 실행하고 "측정 시작" 토스트를 확인한다.
5. `FrameTimeRecorder`의 `durationSeconds` 만큼 지나면 "저장 완료" 토스트가 뜨고 앱이 종료된다. 중간에 끝내려면 뒤로가기를 누른다.
6. 케이블을 연결하고 CSV만 실험 폴더로 가져온다. `DEST`는 실험마다 바꾼다.

```bash
DEST=measurements/02_baseline
ADB="/c/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe"
DIR=/storage/emulated/0/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files
mkdir -p "$DEST"
for f in $(MSYS_NO_PATHCONV=1 "$ADB" shell "ls $DIR/*.csv" | tr -d '\r'); do MSYS_NO_PATHCONV=1 "$ADB" pull "$f" "$DEST/"; done
```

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

## 기록 파일

`measurements/NN_<실험 이름>/`에 둔다. 이 폴더는 저장소에 올리지 않는다 (`.gitignore`).

- `frametime_<시각>.csv`: `time_s, interval_ms, main_ms, render_ms, gpu_ms` (프레임마다)
- `thermal_<시각>.csv`: `time_s, battery_c, thermal_status, headroom` (5초마다)

분석:

```bash
python tools/analyze_frametime.py measurements/<폴더>/frametime_*.csv --plot
```

## 현재 기준값

### 측정 잡음 기준 (잠정)

이 값보다 작은 차이는 잡음으로 본다. 두 기준 모두 조건을 지킨 회차 편차의 약 2배를 올림한 값이다.
전후를 비교할 때는 두 측정 중 부하가 큰 쪽에 해당하는 열을 쓴다.

| 지표 | 빈 씬 (2026-11-16) | 기준 버전 부하 (2026-11-17) |
|---|---|---|
| `main_ms` 중앙값 | 0.1ms | 3ms |
| `render_ms` 중앙값 | 0.05ms | 0.3ms |
| `gpu_ms` 중앙값 | 0.2ms | 0.5ms |
| `interval_ms` 중앙값 | | 1ms |
| `interval_ms` 99번째 백분위 | 0.5ms | 5ms |
| 하위 1% fps | 1fps | 0.2fps |

출처: [01 빈 씬 측정](experiments/01_empty_scene.md) 1·3회차, [02 기준 버전 측정](experiments/02_baseline.md) 1·3회차.
02의 2회차는 냉각 조건을 어겨 잡음 기준 계산에서 뺐다.

### 지표를 읽을 때

- 60fps 상한 때문에 작업이 16.7ms 안에 끝나는 동안 평균 fps와 `interval_ms` 중앙값은 16.7ms에 붙어 움직이지 않는다. 이 구간의 전후 비교는 `main_ms`, `render_ms`, `gpu_ms`로 한다.
- 모바일 GPU는 할 일이 적으면 클럭을 낮춰 천천히 처리한다. `gpu_ms`가 크다고 GPU가 바쁘다고 볼 수 없다.

## 미정

- 지속 성능 측정 길이: 프레임이 목표 근처까지 올라온 뒤
