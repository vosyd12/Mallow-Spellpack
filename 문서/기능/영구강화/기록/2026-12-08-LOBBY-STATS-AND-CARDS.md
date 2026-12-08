# 로비 스탯과 성장 카드

2026-12-08 · 초기 로비 성장과 `PlayerState` 전환. 현행 규칙은 [게임 기획](../../../../GAME_DESIGN.md#2026-12-08-로비-진입과-영구-성장)을 따르며, 최초 로비 구상은 [이전 기록](../../../기록/2026-12-08-LOBBY-PROGRESSION.md)에 있다.

## 사용자 결정과 초기값

- 로비 진입은 공통으로 마법책 펼침, 인게임 출전은 책 덮기로 연출한다. 두 연출의 구현은 후순위다. 초기에는 정산 포인트 사용과 다음 판 적용을 먼저 연결한다.
- 힘·민첩·지능 같은 간접 능력치를 줄이고, 최대 체력·이동 속도·스킬 피해·치명타처럼 효과가 바로 드러나는 스탯을 사용한다. 카드에는 공통 스킬 피해·치명타 확률·치명타 피해·속성별 피해를 둔다.
- 직접 강화는 10포인트, 뽑기는 5포인트다. 직접 강화 상승량은 최대 체력 +10, 치명타 확률 +1%, 치명타 피해 +5%, 그 외 +5다. 성장 카드 상승량은 초기형에서 모두 +1%다. 사용자는 작은 증가량도 다회차에서 카드 성장이 쌓이면 체감할 수 있다고 보았다.
- 로비 성장 카드는 최대 3장을 장착한다. 중복 획득은 같은 카드의 수치와 레벨만 최대 Lv.10까지 올린다. 장착 상태와 카드 수는 그대로다. 기존 인게임 스킬 카드는 재선택 시 해당 판의 보유 스킬을 강화한다.
- 로비에서 기본 스탯, 직접 강화, 장착 카드의 효과와 중복 성장분 순으로 출전 값을 계산한다. 인게임에서는 이 값으로 현재 HP와 한 판의 레벨·경험치 등 진행 상태를 시작한다.
- 치명타는 피해 적용 직전에 타격마다 판정한다. 화염 장판의 연속 타격도 각각 판정한다.

## 구현 전에 정할 항목

- 공통·속성 피해 보너스의 합산 방식, 스킬 피해·이동 속도 +5의 적용 단위와 피해의 정수 변환 시점, 치명타 확률·배율의 %와 %p 기준을 확정해야 한다. 같은 계열 비율을 합산하고 마지막에 정수로 변환하는 방식은 에이전트 제안이다.
- 최대 체력 100과 이동 속도 6은 예전 씬·코드의 동작을 보존하는 기준이다. 치명타 확률 5%와 피해 150%는 에이전트 제안값이다. 첫 카드의 레벨별 누적 방식과 최대 레벨 카드가 다시 추첨될 때의 처리, 기존 처치 골드와 인게임 골드 강화의 유지 여부도 미정이다.
- 책의 페이지 배치와 전환 타이밍은 후순위 연출 범위에서 정한다.

## 현재 코드와 권장 전환 순서

정적 확인 당시 `PlayerState`는 새 필드와 `Point`를 사용하지만 `Player` 일부와 UI·기본 공격은 기존 필드를 참조한다. 기존 Unity 로그에서 멤버 누락(`CS1061`), enum 항목 누락(`CS0117`), 제거된 필드 이름 참조(`CS0103`)를 확인했다.

| 순서 | 관련 파일 | 수정 검토 범위 |
| --- | --- | --- |
| 1. 컴파일 복구 | [PlayerState.cs](../../../../Assets/Scripts/DTO/PlayerState.cs) · [Player.cs](../../../../Assets/Scripts/Player/Player.cs) · [PlayerStatsPanel.cs](../../../../Assets/Scripts/PlayerStatsPanel.cs) · [IngameScene.unity](../../../../Assets/Scenes/IngameScene.unity) | 첫 분석에서는 기존 필드와 enum 숫자 0~8을 잠시 복구하는 방안을 제시했다. 최신 스냅샷에서는 `Gold`가 `Point`로 바뀌고 `_maxHP`·`_maxMP`가 제거된 상태다. 새 최대 HP·이동 속도로 호출부를 마이그레이션하고, 스탯창을 함께 정리할 경우 씬의 기존 enum 바인딩을 확인한다. |
| 2. 로비 출전·저장 | [LobbyScene.unity](../../../../Assets/Scenes/LobbyScene.unity) · [빌드 씬 목록](../../../../ProjectSettings/EditorBuildSettings.asset) · [PermanentUpgradePoints.cs](../../../../Assets/Scripts/Stage/PermanentUpgradePoints.cs) · [Stage.cs](../../../../Assets/Scripts/Stage/Stage.cs) | 로컬 빌드 목록의 로비 등록은 확인했다. 로비 씬에는 현재 카메라만 있다. 출전 버튼과 스탯 전달 경로를 만들고, 기존 정산 포인트 잔액을 기반으로 구매·카드 레벨·장착을 저장한다. 기존 포인트 잔액과 처치 골드의 용도를 구분한다. |
| 3. 타격 적용 | [PlayerAttack.cs](../../../../Assets/Scripts/Player/PlayerAttack.cs) · [SkillData.cs](../../../../Assets/Scripts/DTO/SkillData.cs) · [Bullet.cs](../../../../Assets/Scripts/Bullet.cs) · [FireArea.cs](../../../../Assets/Scripts/Skill/FireArea.cs) · [LightningChainSkill.cs](../../../../Assets/Scripts/Skill/LightningChainSkill.cs) · [PureTrailMark.cs](../../../../Assets/Scripts/Skill/PureTrailMark.cs) | 기본 마법탄의 기존 `INT` 참조를 옮길 때 초기 피해 범위 10~15를 보존한다. 스킬의 기본 피해·레벨에 공통과 속성 보너스를 반영하고 각 피해 전달 지점에서 치명타를 판정한다. |

정적 확인 기준 SHA-256 앞 16자리는 `PlayerState.cs` `4DEB1BC1C193E49B`, `Player.cs` `59CB13936EE36AA0`, `PlayerStatsPanel.cs` `BBA5A95A700D6821`, `PlayerAttack.cs` `2EA6FC122E365CFD`, `EditorBuildSettings.asset` `AF89F1D56FA0BD1D`이다. 이번 작업은 문서 갱신이며 컴파일 복구, 출전·구매·카드 연결, Unity 실행 검증은 남아 있다.
