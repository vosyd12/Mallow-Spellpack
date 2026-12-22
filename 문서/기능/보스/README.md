# 보스

새 판은 Lv.0에서 시작하고 10레벨마다 카드 선택을 마친 뒤 보스가 등장한다. 구역별 처치 목표는 `Stage`의 `Boss Kills Per Area`에서 조절한다. [상단 레벨과 경험치 바](../모바일UI/기록/2026-12-22-LEVEL-EXP-HUD.md) 적용 후 상단 보스 체력과 회중시계는 표시하지 않는다. 30초 제한과 마지막 5초 중앙 카운트다운은 유지한다. [왼쪽 등장 게이지 제거](기록/2026-12-22-BOSS-APPROACH-GAUGE-REMOVAL.md)

[연속 사냥과 동시 몬스터 상한](기록/2026-12-21-CONTINUOUS-HUNT-LIMIT.md) · 일반 적 300마리와 보스 한 자리를 분리해 센다. 보스 등장 시 일반 적을 유지한다.

[왕관 보스 도트 외형과 사망 표정](기록/2026-12-21-BOSS-PIXEL-SPRITES.md) · `StageBossSlime`이 보라색 도트 몸체와 둥근 눈을 사용한다. 사망 시 같은 도트 스타일의 감긴 눈과 입을 표시한다.

## 수정 안내

[Stage](../../../Assets/Scripts/Stage/Stage.cs)의 `BossLevelInterval`이 등장 레벨의 간격이고 `_bossFightDuration`은 전투 제한 시간(초)이다. [EnemySpawner](../../../Assets/Scripts/Enemy/EnemySpawner.cs)의 `TrySpawnBoss`는 `_bossMinDistance`와 `_bossMaxDistance` 사이에서 생성 위치를 찾는다.

[EnemyPathfinder](../../../Assets/Scripts/Enemy/EnemyPathfinder.cs)는 직선 이동이 막힐 때 격자의 상하좌우를 탐색한다. 목표 쪽 칸과 우회할 칸을 두 큐에 나눠 가까워지는 경로를 먼저 시도하고 부모 인덱스로 경로를 복원한다. SearchLimit을 늘리면 복잡한 장애물을 돌아갈 여지가 늘지만 한 번에 처리할 탐색량도 커진다.

2026-12-16 [왕관 보스 생성·우회와 위치 안내](기록/2026-12-16-BOSS-NAVIGATION.md) · 플레이어 주변 생성, 나무 우회 도약, 화면 밖 왕관을 연결했다. 정적 컴파일을 확인했고 실제 플레이는 미확인이다.

2026-12-16 [보스전 HUD와 정산 검증](../모바일UI/기록/2026-12-16-BOSS-HUD.md) · 등장 2초와 제한 시간 30초를 유지한다. Stage에서 보스 처치가 확정되면 타이머를 취소하고, 시간 초과 시 TIME UP 후 회차를 정산한다.

## 후속 확인

- [연속 사냥의 보스 보상·실패 처리](../../../GAME_DESIGN.md#연속-사냥과-보스-규칙-검토)는 결정과 적용이 남았다. [구슬 레벨업과 전환 중첩](../../../BUG_REPORT.md#보스-경험치-레벨업과-스테이지-전환-중첩)은 새 구역 전환에서도 확인한다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy)
