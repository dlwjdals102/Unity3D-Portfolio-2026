# Unity3D-Portfolio-2026

몰려오는 적 수백 마리를 메이지 하나로 물리치는 모바일 3D 서바이벌 게임이다.

다수 유닛 최적화를 휴대폰에서 재고, 고치고, 다시 잰 과정을 보여 주려고 1인으로 만들었다.

- 포트폴리오 설명(노션): [유니티3D 모바일 포트폴리오 - JM3D](https://cookie-lock-dbc.notion.site/3D-JM3D-43187bfb396080399d96e3306b286e6a)
- 실행 빌드(Android): [GitHub Releases](https://github.com/dlwjdals102/Unity3D-Portfolio-2026/releases/latest)
- 상세 기록: [docs/](docs/README.md)
- 다른 프로젝트: [Unity2D-Portfolio-2026](https://github.com/dlwjdals102/Unity2D-Portfolio-2026)

## 핵심 결과

모두 Galaxy S21+(Exynos 2100, Mali-G78)에서 릴리스 빌드로 쟀다. 조건은 [MEASUREMENT.md](docs/MEASUREMENT.md)에 있다.

| 항목 | 결과 | 기록 |
|---|---|---|
| 500마리 전투 평균 fps | 약 11fps → 약 59.6fps (300초 × 3회) | [02](docs/experiments/02_baseline.md), [11](docs/experiments/11_mesh_lod.md) |
| 500마리 전투 20분 지속 | 60fps를 13분 50초 유지 (목표 10분) | [11](docs/experiments/11_mesh_lod.md) |
| 게임의 가장 바쁜 순간 20분 지속 | 20분 내내 60fps, 열 상태 0 | [17](docs/experiments/17_survival_peak.md) |
| 앱 크기 | APK 44.8MB → 38.8MB (쓰지 않는 패키지 셰이더를 덜어 냄) | [18](docs/experiments/18_remove_ai_package.md) |

500마리 전투(Battle 씬)는 이렇게 올렸다. 단계마다 병목을 진단하고 다음 일을 골랐다.

| 단계 | 바꾼 것 | 평균 fps |
|---|---|---|
| [02](docs/experiments/02_baseline.md) | 기준 버전 (SkinnedMeshRenderer + Animator) | 약 11.0 |
| [04](docs/experiments/04_spatial_grid.md) | 공간 격자로 탐색과 밀어내기 | 약 11.4 |
| [05](docs/experiments/05_merge_parts.md) | 캐릭터 부위 합치기 | 약 22.7 |
| [07](docs/experiments/07_bone_texture.md) | 뼈 애니메이션 텍스처 (셰이더 스키닝) | 약 37.0 |
| [09](docs/experiments/09_blob_shadow.md) | 실시간 그림자 → 블롭 그림자 | 약 50.1 |
| [11](docs/experiments/11_mesh_lod.md) | 메시 LOD | 약 59.6 |

- 04에서 CPU 시간을 줄였는데 fps가 거의 오르지 않은 것처럼, 틀린 가설도 실험 문서에 그대로 남겼다.
- 02의 값은 냉각 조건을 지킨 1·3회차다. 조건을 어긴 2회차를 넣으면 약 9.9fps다.

## 핵심 코드 위치

| 내용 | 파일 | 기록 |
|---|---|---|
| 공간 격자 (밀어내기, 타깃 탐색, 스킬 범위 판정) | [`Assets/Scripts/Units/SpatialGrid.cs`](Assets/Scripts/Units/SpatialGrid.cs) | [04](docs/experiments/04_spatial_grid.md) |
| 캐릭터 부위를 SkinnedMeshRenderer 하나로 합치기 | [`Assets/Scripts/Editor/SkinnedMeshMerger.cs`](Assets/Scripts/Editor/SkinnedMeshMerger.cs) | [05](docs/experiments/05_merge_parts.md) |
| 뼈 행렬을 텍스처에 굽기 | [`Assets/Scripts/Editor/BoneAnimationBaker.cs`](Assets/Scripts/Editor/BoneAnimationBaker.cs) | [07](docs/experiments/07_bone_texture.md) |
| 굽힌 텍스처로 정점 셰이더에서 스키닝 | [`Assets/Shaders/BoneAnimSkinning.hlsl`](Assets/Shaders/BoneAnimSkinning.hlsl) | [07](docs/experiments/07_bone_texture.md) |
| 프레임 시간, 열 상태 기록기 | [`Assets/Scripts/Measurement/FrameTimeRecorder.cs`](Assets/Scripts/Measurement/FrameTimeRecorder.cs) | [MEASUREMENT.md](docs/MEASUREMENT.md) |
| 기록 분석 (요약 표, 그래프) | [`tools/analyze_frametime.py`](tools/analyze_frametime.py) | [MEASUREMENT.md](docs/MEASUREMENT.md) |
| CSV 수치표 → ScriptableObject | [`Assets/Scripts/Editor/TableImporter.cs`](Assets/Scripts/Editor/TableImporter.cs) | [DESIGN.md](docs/DESIGN.md) |

## 게임

- 가상 조이스틱으로 움직이고, 공격과 스킬(서리 폭발, 낙뢰, 메테오)은 자동으로 나간다.
- 레벨업마다 무작위 넷 가운데 하나를 골라 스킬과 능력을 키운다.
- 짧은 스테이지 다섯 개(약 4분)를 버티면 이긴다.

게임 규칙과 설계 결정은 [DESIGN.md](docs/DESIGN.md), 범위와 뺀 것은 [SCOPE.md](docs/SCOPE.md)에 있다.

## 환경

- Unity 6000.3.9f1, URP 17.3, Android
- 게임: `Assets/Scenes/Survival.unity`
- 성능 측정용 500마리 전투: `Assets/Scenes/Battle.unity`
- 측정 분석: `tools/analyze_frametime.py`

## 출처

캐릭터 모델과 애니메이션 말고는 UI 그림과 이펙트 텍스처를 모두 직접 만들었다.

| 에셋 | 만든 이 | 라이선스 |
|---|---|---|
| KayKit Adventurers 2.0 | Kay Lousberg, www.kaylousberg.com | CC0 |
| KayKit Character Animations 1.1 | Kay Lousberg, www.kaylousberg.com | CC0 |
| Noto Sans KR | © 2014-2021 Adobe | SIL Open Font License 1.1 |
| Liberation Sans (TextMesh Pro 기본 글꼴) | Red Hat | SIL Open Font License 1.1 |

라이선스 원문은 각 에셋 폴더(`Assets/ThirdParty/KayKit/`, `Assets/Fonts/NotoSansKR/`, `Assets/TextMesh Pro/Fonts/`)에 있다.
