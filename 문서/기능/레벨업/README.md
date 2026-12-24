# 레벨업

## 구현 현황

- [x] 적이 사망하면 [Stage](../../../Assets/Scripts/Stage/Stage.cs)가 경험치 구슬을 생성한다. [ExperienceOrb](../../../Assets/Scripts/Exp/ExperienceOrb.cs)는 흡수 범위 안에서 플레이어에게 이동하고 수집 성공 시 한 번만 경험치를 지급한다.
- [x] [IngameScene](../../../Assets/Scenes/IngameScene.unity)의 구슬 상한은 100개, 흡수 전 대기 수명은 5초다. 카드가 열리거나 게임 시간이 멈추면 수명이 줄지 않는다.
- [x] 경험치 바를 갱신하고 레벨업에 쓴 양만 차감한다. 획득량·흡수 범위는 로비 카드 보너스를 반영한다. 구슬 획득 연출에는 [전용 Local Volume](../../../Assets/Settings/ImpactVolumes/ExperiencePickup.asset)을 연결했다. 최대 비중 0.32, 지속 시간 0.3초의 밝기는 확인 대기다.
- [x] [스킬](../스킬/README.md) 후보를 중복 없이 먼저 뽑고 3장 중 빈칸은 점수 카드로 채운다. 후보가 없으면 점수 카드 3장을 제시한다. 한 장을 확정하면 이번 판에 100점을 더하고 스킬 슬롯은 사용하지 않는다. 사용자가 점수 카드 선택과 정산을 확인했다.
- [x] 첫 선택은 카드를 상단 중앙으로 뒤집어 효과와 적용 전후 기본 수치를 보여준다. 다른 후보를 눌러 비교하거나 상단 카드를 다시 눌러 확정한다. 이동 중 다른 후보는 눌림 연출만 재생한다.
- [x] 확정한 아이콘은 신규 획득 시 빈 슬롯으로, 강화 시 기존 슬롯으로 이동한다. 도착할 때 슬롯 표시를 갱신한다. 사용자가 카드와 아이콘 이동 연출의 속도 조정을 확인했다.

**사용자 확인 완료** — [보스 구슬 수집과 구역 전환](../보스/README.md#구현-현황)이 겹치는 조건은 보스 문서에서 관리한다.

## 플레이 피드백

- **선택 시간 제안** — 스킬 선택에 제한 시간을 두고 만료 시 후보 하나를 자동으로 확정한다. 제한 시간과 자동 선택 기준은 미정이다.
- **Lv.25 이후 성장 제안** — 후보 소진 후에도 점수 카드로 레벨업을 이어간다. [슬롯 교체와 합성](../스킬/README.md#플레이-피드백)은 제안 단계다.

## 수정 안내

[경험치 성장 카드](../영구강화/기록/2026-12-22-LOBBY-STAT-DATA.md#성장-카드-17종과-픽셀-아이콘)는 `ExperienceOrb.Initialize`에서 흡수 반경을, `Player.GainExperience`에서 획득량을 보정한다. 소수점 이월과 레벨업 시점은 플레이 확인 대기다.

[LevelUpCardPanel](../../../Assets/Scripts/Effects/LevelUpCardPanel.cs)의 PrepareCards가 [PlayerSkill](../../../Assets/Scripts/Effects/PlayerSkill.cs)의 후보를 카드에 연결한다. 등장 조건은 GetCardCandidates와 CanOfferCard에서, 카드별 표시와 입력은 `_cardLabels`·`_cardIcons`·`_cardButtons`에서 수정한다. 세 배열의 인덱스를 맞춘다.

ConfirmSelection에서 선택에 성공해야 확인 연출로 넘어간다. 애니메이션 이벤트 FinishOpening과 FinishConfirmation을 유지한다. 마지막 이벤트로 창을 닫을 때 열기 전 시간 배율이 복구된다.

[경험치와 스킬](../../../GAME_DESIGN.md#경험치와-스킬) · [카드 처리](../../../Assets/Scripts/Effects/LevelUpCardPanel.cs) · [스킬 현황](../스킬/README.md). 이전 P3 체크와 수동 재분배 설명은 현행 동작의 검증 근거로 사용하지 않는다.

## 후속 확인

선택 화면의 [상단 상세 표시 기준](../../../GAME_DESIGN.md#2026-11-22-레벨업-카드-연출)을 참고한다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy)
