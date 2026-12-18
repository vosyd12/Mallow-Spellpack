# 2026-12-18 초원 가림·덤불·경험치 Trail 조정

사용자가 먼저 적용해 달라고 지정한 세 항목을 Unity MCP에서 에셋 설정으로 반영했다. 작업 범위는 [현 프로젝트 문제점](2026-12-18-PROJECT-ISSUES.md)의 나무 가림과 덤불 반응, [경험치 구슬 후속 기록](2026-12-15-EXP-ORB-FEEDBACK.md#후속-수정사항)의 흡수 Trail이다.

| 편집 위치 | 변경 전 → 후 | 적용 근거 |
| --- | --- | --- |
| [MeadowOak.mat](../../Assets/Materials/Effects/MeadowOak.mat) | `_CutoutRadius` 0.6 → 1.0, `_CutoutOffsetY` 0.03 → 0.35 | 현 마법사 프리팹의 크기와 본편 배율을 참고해 가림 원 중심을 몸통 쪽으로 올리고 반지름을 넓혔다. 경계 폭 0.48, 중심 알파 0을 사용한다. |
| [MeadowThicket.prefab](../../Assets/Prefab/Environment/MeadowThicket.prefab) · `Visual/SpriteRenderer` | 공용 `MeadowGrass` → [MeadowThicket.mat](../../Assets/Materials/Effects/MeadowThicket.mat) | 이전 통과 비교의 시범값을 옮겼다. `_PlayerBend` 0.42 → 0.085, `_RootLock` 0.035 → 0.23, `_WindStrength` 0.1 → 0.035. |
| [ExperienceOrb.prefab](../../Assets/Prefab/Effects/ExperienceOrb.prefab) · `TrailRenderer` | `Time` 0.22초 → 0.32초 | 흡수 궤적을 0.10초 더 남긴다. 공용 VFX의 기본값과 구슬 보상·수명·흡수 조건은 기존 값을 사용한다. |

Unity MCP로 세 에셋의 저장값과 참조를 다시 조회했고, 에디터 창을 캡처해 각 에셋의 선택 상태를 확인했다. Play Mode는 실행하지 않았다. 재생 확인 범위는 나무 뒤 모자·발끝과 수관 경계, 덤불의 가로·세로·대각 통과와 복원, 구슬 흡수 직후 Trail 소멸과 풀 재사용이다.

저장 직후 SHA-256 앞 16자리는 `MeadowOak.mat` `3F4BEC09992B6D5A`, `MeadowThicket.mat` `A022FA507221874F`, `MeadowThicket.prefab` `0F9D8AF6DF87AA9D`, `ExperienceOrb.prefab` `854A3EAA141026E1`이다.
