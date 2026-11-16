# 02. 기준 버전 측정

원본 `measurements/02_baseline/`

## 가설

숫자를 보기 전에 적는다. 아래 물음에 답하는 형태로 적으면 해석 단계에서 비교하기 쉽다.

- 평균 fps와 하위 1% fps는 어느 정도로 예상하는가
- `main_ms`, `render_ms`, `gpu_ms` 중 어느 쪽이 가장 클 것으로 보는가, 그 근거는 무엇인가
- 0.5초마다 타깃 탐색이 한 프레임에 몰리는 것이 프레임 튐으로 보일 것인가
- 300초 동안 온도와 열 여유가 어떻게 변할 것인가

(작성 전)

## 조건

- MEASUREMENT.md 조건, 릴리스 빌드
- 씬: `Assets/Scenes/Battle.unity`, '전투 측정 시나리오' 그대로 (500마리 유지, 시드 12345)
- 모델: KayKit 캐릭터 3종 (Knight, Barbarian, Ranger). 캐릭터 하나가 SkinnedMeshRenderer 7~9개, 삼각형 5,800~8,900개
- 화면의 SkinnedMeshRenderer 약 4,000개, Animator 500개
- 300초 × 3회

## 결과

(측정 후)

## 해석

(측정 후)

## 결정

(측정 후)

## 틀린 점과 남은 의문

(측정 후)
