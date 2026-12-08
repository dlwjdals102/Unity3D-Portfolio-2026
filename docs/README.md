# 문서 목차

| 문서 | 담는 것 | 담지 않는 것 |
|---|---|---|
| [SCOPE.md](SCOPE.md) | 목적, 범위, 뺀 것, 판단 기준, 결정 기록 | 측정 수치 |
| [DESIGN.md](DESIGN.md) | 설계 원칙, 게임 규칙(조준, 구슬, 적, 스테이지 수치, 데이터 표, 타격감 연출), 알려진 동작 | 측정 절차 |
| [MEASUREMENT.md](MEASUREMENT.md) | 측정 원칙, 조건, 절차, 지표 설명, 현재 적용하는 기준값 | 실험별 결과 |
| [experiments/](experiments/) | 실험 하나당 문서 하나 (가설, 조건, 결과, 해석, 결정) | 측정 조건의 정의 |
| [WRITING.md](WRITING.md) | 문서 작성 규칙, 문서 틀 | |

## 읽는 순서

1. SCOPE.md로 무엇을 증명하려는지 본다.
2. MEASUREMENT.md로 수치를 어떤 조건에서 쟀는지 본다.
3. experiments/를 번호 순서로 읽는다.

## 실험 목록

| 번호 | 실험 | 상태 |
|---|---|---|
| 01 | [빈 씬 측정](experiments/01_empty_scene.md) | 완료 |
| 02 | [기준 버전 측정](experiments/02_baseline.md) | 완료 |
| 03 | [기준 버전 프로파일러 진단](experiments/03_profiler.md) | 완료 |
| 04 | [공간 격자](experiments/04_spatial_grid.md) | 완료 |
| 05 | [캐릭터 부위 합치기](experiments/05_merge_parts.md) | 완료 |
| 06 | [GPU 비용 나누기](experiments/06_gpu_breakdown.md) | 완료 |
| 07 | [뼈 애니메이션 텍스처](experiments/07_bone_texture.md) | 완료 |
| 08 | [공격 유지 거리 (히스테리시스)](experiments/08_attack_hysteresis.md) | 완료 (실기기 측정 생략) |
| 09 | [블롭 그림자](experiments/09_blob_shadow.md) | 완료 |
| 10 | [지속 성능 (20분)](experiments/10_sustained.md) | 완료 |
| 11 | [메시 LOD](experiments/11_mesh_lod.md) | 완료 |
| 12 | [스킬과 이펙트](experiments/12_skills.md) | 완료 |
| 13 | [이펙트 모습과 오버드로우](experiments/13_effects.md) | 완료 (실기기 측정 생략) |
| 14 | [모바일 UI](experiments/14_mobile_ui.md) | 완료 |
| 17 | [서바이벌의 가장 바쁜 순간](experiments/17_survival_peak.md) | 완료 |
| 18 | [쓰지 않는 AI 패키지 정리](experiments/18_remove_ai_package.md) | 완료 |
| 19 | [타격감 연출](experiments/19_hit_feel.md) | 완료 |

번호는 작업 묶음 번호와 같다. 15(데이터 테이블)와 16(스테이지 난이도)은 휴대폰 측정이 없는 게임 작업이라 실험 문서 없이 [DESIGN.md](DESIGN.md)에 기록했다. 그 안의 '16-6' 같은 번호는 16번 묶음의 여섯째 조각이다.

## 원본 데이터

측정 원본 CSV는 `measurements/NN_<이름>/`에 두고 저장소에 올리지 않는다.
문서에는 `tools/analyze_frametime.py`로 만든 요약 표와 그래프만 싣는다.
