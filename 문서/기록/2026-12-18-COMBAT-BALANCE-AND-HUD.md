# 2026-12-18 전투 밸런스·HUD·스테이지 개선 요청

사용자가 남긴 10건의 작업 범위다. 코드와 저장된 씬을 대조해 현행 동작을 확인했다. 이번 반영은 문서 갱신이며 Unity 실행 및 증상 재현은 하지 않았다. 앞서 정리한 외형·식생 등의 범위는 [사용자 메모 12건](2026-12-18-PROJECT-ISSUES.md)에서 추적한다.

| 번호 | 과제 | 상태 및 기준 |
| --- | --- | --- |
| 1 | 광역기·단일기 피해 조정 | 방향 확정, 수치 미정. [피해 조정 방향](../../GAME_DESIGN.md#2026-12-18-전투-피해와-체력-밸런스) |
| 2 | 스킬 선택창 상단 상세 표시 | 개선 대기. [선택 스킬과 강화 수치 표시](../../GAME_DESIGN.md#2026-11-22-레벨업-카드-연출) |
| 3 | EXP 바와 보스 게이지 가독성 | 개선 대기. [레벨 패널과 왕관 패널 배치](../../GAME_DESIGN.md#2026-12-18-인게임-hud-가독성) |
| 4 | 스테이지별 적 수와 크기 구성 | 시범안, 미적용. [200마리 기준과 스테이지별 구성](../../GAME_DESIGN.md#2026-12-18-스테이지별-적-구성과-보스-등장-목표) |
| 5 | 플레이어·보스·일반 적 전투 밸런스 | 조정 대기. [시연용 수치 재검토](../../GAME_DESIGN.md#2026-12-18-전투-피해와-체력-밸런스) |
| 6 | 로비 스탯·장착 카드 미반영 | 사용자 보고, 재현과 원인 조사 대기. [로비 적용 경로](../../BUG_REPORT.md#로비-스탯과-장착-카드의-출전-적용-누락) |
| 7 | HitStop 피드백 강화 | 수치 조정 대기. [전투 밸런스와 피격 연출](#전투-밸런스와-피격-연출) |
| 8 | 보스 EXP 레벨업과 스테이지 전환 중첩 | 사용자 보고, 처리 순서 조사 대기. [보스 경험치와 전환 경로](../../BUG_REPORT.md#보스-경험치-레벨업과-스테이지-전환-중첩) |
| 9 | 인게임 스킬창 표시 토글 | 개선 대기, 표시 범위 미정. [스킬창 토글 방향](../../GAME_DESIGN.md#2026-12-18-인게임-hud-가독성) |
| 10 | 연쇄 번개 발동 횟수 성장 | 구현 적용, 사용자 플레이 확인 완료. [발동 횟수와 연쇄별 대상 상한](../../GAME_DESIGN.md#연쇄-번개-발동-횟수) |

## 전투 밸런스와 피격 연출

- 피해 기준은 `SkillData.GetDamage`와 각 스킬의 타격 횟수·대상 수를 함께 본다. `PlayerHitDamage.Resolve`에서 보정된 실전 피해를 확인한다. 연쇄 번개는 발동 횟수 추가 후 같은 시간 동안의 총피해도 확인한다. [스킬 수치](../../Assets/Scripts/DTO/SkillData.cs) · [보정 계산](../../Assets/Scripts/Player/PlayerHitDamage.cs) · [연쇄 번개](../../Assets/Scripts/Skill/LightningChainSkill.cs)
- 체력 조정 시 로비 기본 HP와 출전 강화 효과, 크기별 적 프리팹과 보스 프리팹 수치를 확인한다. `LobbyScene`에 저장된 로비 기본 HP는 100이다. [로비 기본 HP](../../Assets/Scenes/LobbyScene.unity#L8999) · [적 설정](../../Assets/Scripts/Enemy/Enemy.cs)
- HitStop은 `PlayerMotion`과 `SlimeMotion`으로 나뉜다. 코드 기준 시간은 플레이어 0.08초, 일반 적 기본 0.06초·치명타 0.09초, 보스 치명타 0.07초이며 적의 재발동 제한 기본값은 0.2초다. 씬과 프리팹의 직렬화 값을 대조한 뒤 같은 타격 조건에서 피드백과 동작 복귀를 비교한다. [플레이어 피격](../../Assets/Scripts/Player/PlayerMotion.cs#L45) · [슬라임 피격](../../Assets/Scripts/Enemy/SlimeMotion.cs#L85)

## 카드와 인게임 HUD

- `LevelUpCardPanel.ConfirmSelection`은 현재 선택 입력에서 스킬을 적용하고 확정 연출을 시작한다. 상단 상세를 연결할 때 첫 획득과 강화 수치가 각각 읽히는지, 기존 확정 흐름과 맞는지 확인한다. [카드 적용 흐름](../../Assets/Scripts/Effects/LevelUpCardPanel.cs#L99)
- `PlayerInfo`는 EXP와 레벨을, `StageInfo`는 보스 게이지를 갱신한다. 씬의 `ExpBar`, `BossGauge`, `SkillDisplay`에서 배치와 토글 적용 범위를 확인한다. [EXP 바](../../Assets/Scenes/IngameScene.unity#L9607) · [보스 게이지](../../Assets/Scenes/IngameScene.unity#L21533) · [스킬 표시](../../Assets/Scenes/IngameScene.unity#L22137) · [플레이어 HUD](../../Assets/Scripts/UI/PlayerInfo.cs) · [스테이지 HUD](../../Assets/Scripts/UI/StageInfo.cs)

## 스테이지의 두 카운터

- 현행 `IngameScene`의 `_killsForBoss`는 30, `EnemySpawner._stageSpawnerEnemyCount`는 29다. 전자는 일반 적을 처치할 때 누적되고, 후자는 현재 적 목록의 수를 비교해 추가 생성을 제한한다. 이번 기록은 요청의 30을 처치 목표로 잠정 연결했다. [처치 목표](../../Assets/Scenes/IngameScene.unity#L18669) · [동시 생성 상한](../../Assets/Scenes/IngameScene.unity#L18733) · [생성 조건](../../Assets/Scripts/Enemy/EnemySpawner.cs#L94)
- 새 처치 목표를 연결할 때 `CompleteStage`의 기존 +1과 최대 100 제한을 함께 검토한다. 적 크기는 현재 `Spawn`에서 스테이지 구분 없이 무작위로 정한다. 작업 후 스테이지별 허용 크기, 목표 도달 시 보스 등장, 소요 시간과 화면 밀도를 확인한다. [기존 목표 증가](../../Assets/Scripts/Stage/Stage.cs#L492) · [크기 선택](../../Assets/Scripts/Enemy/EnemySpawner.cs#L123)

정적 확인 기준은 `1d09326`과 기존 미커밋 변경이 포함된 작업 트리다. 확인 당시 Git blob은 `IngameScene.unity` `4745b2641c49efc2c4472f4ce430b4f4ecb5bf87`, `Player.cs` `7873c605b65aa027fdab7d338b75cb46aca9c589`다.
