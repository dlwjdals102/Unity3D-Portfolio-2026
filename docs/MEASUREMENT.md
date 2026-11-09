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
| 케이블 | 측정 중 분리 (충전 열 배제) |
| Wi-Fi | 켬. 모든 측정에서 동일하게 유지. 자동 업데이트·백업 등 큰 다운로드가 없을 것 |
| 절전 모드, 배터리 | 절전 모드 끔, 잔량 50% 이상에서 시작 |
| 개발자 옵션 | 측정 세션에만 켬. 하위 설정은 모두 기본값 |
| 측정 시간 | 600초. 분석 시 앞 10초 제외 |
| 반복 | 같은 조건 3회 |
| 측정 간 냉각 | 1회차 후 30분. 이후는 잡음·온도 곡선 측정 결과로 다시 정한다 |
| 전투 시드 | 전투 구현 후 정한다 |

## 10분 기록 절차

1. 개발자 옵션과 USB 디버깅을 켜고 케이블을 연결한다.
2. 릴리스 빌드로 Build And Run 해서 설치한다.
3. 케이블을 뺀다.
4. 앱을 실행한다. "측정 시작" 토스트를 확인한다.
5. 600초 뒤 "저장 완료" 토스트가 뜨고 앱이 종료된다. 중간에 끝내려면 뒤로가기.
6. 케이블을 연결하고 CSV를 가져온다.

```bash
MSYS_NO_PATHCONV=1 "/c/Program Files/Unity/Hub/Editor/6000.3.9f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe" pull /storage/emulated/0/Android/data/com.UnityTechnologies.com.unity.template.urpblank/files/ ./measurements/
```

7. 개발자 옵션을 끈다.

## 프로파일러 진단 절차

1. Development Build 로 Build And Run 한다.
2. 앱이 실행된 뒤 Profiler 창의 연결 대상 드롭다운에서 기기(`Samsung_SM G996N@ADB:...`)를 직접 선택한다.
   - `Play Mode` 로 둔 채 Autoconnect 에 기대면 몇 초 뒤 연결이 끊긴다. (2026-11-10 확인)
3. 프로파일러 창은 최근 프레임만 보관하므로 짧은 진단에만 쓴다. 장시간 수치는 10분 기록으로 잰다.

## 기록 파일

- `frametime_<시각>.csv`: `time_s, interval_ms, main_ms, render_ms, gpu_ms` (프레임마다)
- `thermal_<시각>.csv`: `time_s, battery_c, thermal_status, headroom` (5초마다)

## 기준값 (측정 후 기록)

- 측정 잡음: 미정 (빈 씬 3회 측정 후)
- 냉각 시간: 미정 (온도 곡선 확인 후)
