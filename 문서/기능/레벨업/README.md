# 레벨업

## 수정 안내

[경험치 성장 카드](../영구강화/기록/2026-12-22-LOBBY-STAT-DATA.md#성장-카드-17종과-픽셀-아이콘)는 `ExperienceOrb.Initialize`에서 흡수 반경을, `Player.GainExperience`에서 획득량을 보정한다. 소수점 이월과 레벨업 시점은 플레이 확인 대기다.

[LevelUpCardPanel](../../../Assets/Scripts/Effects/LevelUpCardPanel.cs)의 PrepareCards가 [PlayerSkill](../../../Assets/Scripts/Effects/PlayerSkill.cs)의 후보를 카드에 연결한다. 등장 조건은 GetCardCandidates와 CanOfferCard에서, 카드별 표시와 입력은 `_cardLabels`·`_cardIcons`·`_cardButtons`에서 수정한다. 세 배열의 인덱스를 맞춘다.

ConfirmSelection에서 선택에 성공해야 확인 연출로 넘어간다. 애니메이션 이벤트 FinishOpening과 FinishConfirmation을 유지한다. 마지막 이벤트로 창을 닫을 때 열기 전 시간 배율이 복구된다.

[경험치와 스킬](../../../GAME_DESIGN.md#경험치와-스킬) · [카드 처리](../../../Assets/Scripts/Effects/LevelUpCardPanel.cs) · [스킬 현황](../스킬/README.md). 이전 P3 체크와 수동 재분배 설명은 현행 동작의 검증 근거로 사용하지 않는다.

## 후속 확인

- [카드 선택 상단의 스킬과 강화 수치 표시](../../../GAME_DESIGN.md#2026-11-22-레벨업-카드-연출)는 개선 대기다. [보스 구슬 레벨업과 전환 중첩](../../../BUG_REPORT.md#보스-경험치-레벨업과-스테이지-전환-중첩)은 사용자 보고를 바탕으로 재현한다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy)
