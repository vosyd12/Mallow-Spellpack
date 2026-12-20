# 보스

## 수정 안내

[Stage](../../../Assets/Scripts/Stage/Stage.cs)의 `_killsForBoss`가 등장 기준이고 `_bossFightDuration`은 전투 제한 시간(초)이다. 다음 스테이지에서 처치 목표가 늘어나므로 초기값과 증가 상한을 함께 확인한다. [EnemySpawner](../../../Assets/Scripts/Enemy/EnemySpawner.cs)의 TrySpawnBoss는 `_bossMinDistance`와 `_bossMaxDistance` 사이에서 생성 위치를 찾는다.

[EnemyPathfinder](../../../Assets/Scripts/Enemy/EnemyPathfinder.cs)는 직선 이동이 막힐 때 격자의 상하좌우를 탐색한다. 목표 쪽 칸과 우회할 칸을 두 큐에 나눠 가까워지는 경로를 먼저 시도하고 부모 인덱스로 경로를 복원한다. SearchLimit을 늘리면 복잡한 장애물을 돌아갈 여지가 늘지만 한 번에 처리할 탐색량도 커진다.

2026-12-16 [왕관 보스 생성·우회와 위치 안내](기록/2026-12-16-BOSS-NAVIGATION.md) · 플레이어 주변 생성, 나무 우회 도약, 화면 밖 왕관을 연결했다. 정적 컴파일을 확인했고 실제 플레이는 미확인이다.

2026-12-16 [보스전 HUD와 정산 검증](../모바일UI/기록/2026-12-16-BOSS-HUD.md) · 등장 2초와 제한 시간 30초를 유지한다. Stage에서 보스 처치가 확정되면 타이머를 취소하고, 시간 초과 시 TIME UP 후 회차를 정산한다.

## 후속 확인

- 2026-12-18 [스테이지별 적 구성과 보스 등장 목표](../../../GAME_DESIGN.md#2026-12-18-스테이지별-적-구성과-보스-등장-목표)는 시범안으로 미적용이다. [보스 구슬 레벨업과 전환 중첩](../../../BUG_REPORT.md#보스-경험치-레벨업과-스테이지-전환-중첩)은 재현을 기다린다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy)
