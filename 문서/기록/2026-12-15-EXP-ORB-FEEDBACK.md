# 2026-12-15 경험치 구슬 연출 피드백

사용자는 현재 구슬 연출의 강도를 적절하다고 평가했다. [수집 및 지급 규칙](../../GAME_DESIGN.md#2026-12-11-경험치-구슬-수명과-exp-바)은 유지한다.

## 수집과 지급

[Stage](../../Assets/Scripts/Stage/Stage.cs)가 처치 지점과 클리어 횟수를 전달한다. [ExperienceReward](../../Assets/Scripts/Exp/ExperienceReward.cs)는 구슬 생성 시점의 보상을 결정한다. [IngameScene](../../Assets/Scenes/IngameScene.unity)에 저장된 값은 소형 5, 중형 7, 대형 10, 보스 30이며 이미 클리어한 스테이지마다 일반 적은 1, 보스는 5를 더한다. 골드는 기존대로 처치 시 지급한다.

[ExperienceOrb](../../Assets/Scripts/Exp/ExperienceOrb.cs)는 짧게 퍼지는 도중에도 범위에 들어오면 곡선을 따라 가속한다. 일시정지와 레벨업 카드 선택 중에는 수명과 이동을 멈춘다. 추적이 시작된 구슬은 만료로 끊기지 않는다. 플레이어가 사망하면 미수집 보상을 지급하지 않는다.

[ExperienceOrbSpawner](../../Assets/Scripts/Exp/ExperienceOrbSpawner.cs)는 초기 30개를 준비하고 활성 구슬 100개를 관리한다. 모두 흡수 중이면 새 생성을 건너뛴다. 보상 지급과 잔상 종료를 분리해 남은 효과가 끝나면 풀로 반환한다. 보스전 진입 시 일괄 삭제하거나 보스 처치 시 일괄 흡수하지 않는다.

## 후속 수정사항

- **EXP-ORB-TRAIL** — [구슬 프리팹](../../Assets/Prefab/Effects/ExperienceOrb.prefab)의 흡수 Trail을 조금 더 길게 남겨 이동 궤적을 알아보기 쉽게 한다.
- **EXP-BAR-PICKUP** — [PlayerInfo](../../Assets/Scripts/UI/PlayerInfo.cs)의 기존 채움 애니메이션과 증가 구간 강조에 더해, 구슬을 획득한 순간이 EXP 바에서도 드러나도록 한다.

- 레벨별 요구 경험치량 재조정은 별도 밸런스 작업으로 보류했다. 위 두 연출의 변경량과 표현 방식도 미정이다.
