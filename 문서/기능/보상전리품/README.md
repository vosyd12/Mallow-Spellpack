# 보상전리품

## 수정 안내

[Stage](../../../Assets/Scripts/Stage/Stage.cs)의 ShowRunResult에서 처치·클리어 점수를 집계하고 PermanentUpgradePoints.Add로 포인트를 지급한다. Stage의 `_smallSlimePoints`·`_mediumSlimePoints`·`_largeSlimePoints`·`_bossPoints`·`_stageClearPoints`를 바꾸면 정산과 로비 잔액에 영향을 준다.

[RunResultPanel](../../../Assets/Scripts/UI/RunResultPanel.cs)의 Show는 표시를 담당한다. 줄 간격 시간은 `_rowInterval`, 숫자 증가 시간은 `_countDuration`에서 조절한다. 창을 다시 열 때 보상이 중복되지 않도록 지급 처리는 Stage에 둔다.

2026-12-16 [정산 검증](../모바일UI/기록/2026-12-16-BOSS-HUD.md)에서 시간 초과 정산 후 로비 복귀와 보상 중복 방지를 확인했다. [포인트 사용과 저장](../영구강화/README.md)

## 이전 정산 경위

2026-12-08 사망 정산 후 목적지를 `LobbyScene`으로 정했다. 공유 전 원격 코드는 타이틀을 로드한다. 현재 로컬 코드의 로드 대상은 로비이며, 로컬 빌드 씬 목록에도 로비가 등록돼 있다. 로비에서는 정산 포인트를 직접 강화와 성장 카드 뽑기에 사용할 예정이다. [최신 로컬 상태와 성장 규칙](../영구강화/기록/구현기록.md#d1208-4)

2026-11-29 현재 플레이어가 사망하면 처치·클리어 점수를 정산하고 영구 강화 포인트를 저장한다. `Stage.ShowRunResult()`가 점수와 지급량을 계산하고, 팝업의 확인 버튼은 Timeline 신호로 `ScreenTransition.ReturnToTitle()`을 호출한다. [정산 규칙](../../../GAME_DESIGN.md#2026-11-29-사망-정산과-로비-복귀) · [연출 연결과 확인](기록/구현기록.md#d1129-1)

11월 30일 당시 적용 범위는 지급·저장과 타이틀 복귀까지다. 11월 30일 Play Mode에서 사망을 유도해 418점·4포인트 저장과 새 판 초기화를 확인했다. 포인트 사용처와 Stage 5 최종 클리어 흐름은 남았다. [플레이테스트 결과](../../기록/전투와성장.md#d1130-2-1)

## 후속 확인

전투 중 예상 획득 포인트의 표시 범위는 [인게임 HUD 후속 검토](../../기록/2026-12-18-PROJECT-ISSUES.md#조작과-전투-hud)를 따른다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy) · [본편 구현 경위](기록/구현기록.md)
