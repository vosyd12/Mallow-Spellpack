# 2026-12-15 맵과 보스전 후속 수정사항

**현재 상태** · 가로·세로 1.5배 확대, 식생 재배치와 보스전 30초는 [초원 확대 기록](2026-12-15-MEADOW-EXPANSION.md)에 반영했다. [나무 가림 검증](../기능/아트표현/기록/2026-12-15-TREE-MASK.md)은 사용자 평가 후 종료했다. 시간 초과 시 Game Over로 [규칙](../../GAME_DESIGN.md)을 확정했고 구현은 남았다.

## C# 후속 작업과 추천 순서

2026-12-15 현재 코드와 프리팹을 정적으로 대조했다. 아래 순서는 에이전트의 제안이다. C# 파일 작성과 수정은 사용자가 담당한다. 먼저 종료 조건을 통일하면 타이머와 위치 표시가 사라져야 할 시점을 공유할 수 있다. 생성과 이동은 따로 확인해야 처음부터 나무와 겹친 경우와 추적 도중 막힌 경우를 구분할 수 있다.

| 순서 | 기능과 수정 위치 | 변경 방향과 확인 기준 |
| --- | --- | --- |
| 1 | [Stage.cs](../../Assets/Scripts/Stage/Stage.cs) · `LateUpdate`, `GameOver`, `UpdateBossTimer`, `CanContinueStage`, `ShowRunResult` | 사망과 시간 초과가 공통 종료 절차로 들어가게 한다. 사망·제한 시간·보스 처치가 겹쳐도 정산과 다음 스테이지 진입이 중복되지 않는지 확인한다. |
| 2 | [Stage.cs](../../Assets/Scripts/Stage/Stage.cs) · `TryStartBossIntro`, `BossIntroRoutine`, `ResetBossPresentation` 및 [StageInfo.cs](../../Assets/Scripts/UI/StageInfo.cs) · `ShowBossIntro`, `StartBossTimerAnimation`, `SetBossTimerSeconds`, `HideBossPresentation` | Stage가 시간과 전투 개시를 관리하고 UI가 숫자와 애니메이션을 표시한다. 등장 2초와 제한 30초는 유지한다. 시작 시점과 연출은 미정이며 일시정지·재개 후 표시와 실제 만료 시점을 대조한다. |
| 3 | [EnemySpawner.cs](../../Assets/Scripts/Enemy/EnemySpawner.cs) · `TrySpawnBoss` | 플레이어와의 거리 외에 보스 크기와 나무 뿌리의 겹침을 검사한다. 대체 위치를 찾은 뒤 일반 적을 정리한다. 후보가 모두 막혀도 전투 진행이 멈추지 않아야 한다. |
| 4 | [SlimeMotion.cs](../../Assets/Scripts/Enemy/SlimeMotion.cs) · `FixedUpdate`, `BeginJump`, `SetJumpTrajectory`, `MovePosition` 호출부 | 이동 경로와 착지점의 충돌을 구분하고 필요하면 우회 방향을 선택한다. 일반 도약과 공격 도약을 각각 확인하고 착지 피해와 넉백을 보존한다. |
| 5 | [Stage.cs](../../Assets/Scripts/Stage/Stage.cs) · `_activeBoss`, 보스 생성·사망·종료 처리 및 신규 UI 후보 | 활성 보스의 위치를 HUD에 제공한다. 화면 밖에 있을 때만 방향을 표시하는 안은 제안 단계다. 타깃이 사라지면 표시도 지운다. |
| 6 | [GrassInteraction.cs](../../Assets/Scripts/Stage/GrassInteraction.cs) · `LateUpdate`, `UpdatePlayerInteraction`, `RecordMovementTrail` 및 [MeadowBend.hlsl](../../Assets/Shaders/Effects/MeadowBend.hlsl) | 일반 적과 보스의 이동·착지 반응 범위를 먼저 정한다. 여러 적이 동시에 움직여도 플레이어 위치와 나무 가림 정보가 덮어써지지 않게 한다. |

### 시간 초과가 현재 정산으로 이어지지 않는 이유

`UpdateBossTimer`는 시간이 끝나면 `BeginStageRestart → RestartRoutine → ResetCurrentStage`를 거쳐 같은 스테이지의 일반 전투로 돌아간다. `GameOver`는 살아 있는 플레이어를 만나면 즉시 반환하므로 호출만 바꾸면 시간 초과 정산이 실행되지 않는다.

사망 감지와 회차 종료를 분리하고 공통 절차에서 `_isRunEnding`을 한 번만 설정한다. 이 상태를 전투·스폰 허용 조건에도 반영한다. 기존 보스 UI 종료, 탄환 제거, 미수집 구슬 정리와 정산 저장 경로를 재사용한다. [Player.cs](../../Assets/Scripts/Player/Player.cs)의 `CanAct`는 이미 `Stage.CanFight`를 따른다. 사망 시에만 실행되는 `Die`의 물리 정지나 보호막 정리가 시간 초과에도 필요할 때만 플레이어 쪽 수정을 검토한다.

### 보스 이동 파일 정정

초기 분석은 [Enemy.cs](../../Assets/Scripts/Enemy/Enemy.cs)의 기본 추적을 중심으로 설명했다. [StageBossSlime.prefab](../../Assets/Prefab/Slimes/StageBossSlime.prefab)의 원본 [SlimeLarge.prefab](../../Assets/Prefab/SlimeLarge.prefab)은 `_useDefaultMovement: 0`이다. 이 설정에서는 `Enemy.FixedUpdate`가 기본 이동을 건너뛴다. 실제 도약 방향은 `SlimeMotion.SetJumpTrajectory`에서 정하고 이동과 넉백을 합쳐 물리 위치를 갱신한다.

일반 적 생성은 [StageScenery.cs](../../Assets/Scripts/Stage/StageScenery.cs)의 `IsNearTree`를 호출하지만 보스 생성에는 같은 검사가 없다. `SpawnScenery`가 기록하는 나무 중심점에 실제 충돌 범위를 추가할지는 물리 조회 방식과 비교해 결정한다. `Enemy.cs`는 상태 노출이나 일반 이동 대상 확장이 필요할 때 검토한다. 나무 주변 생성과 직선 도약은 끼임 원인 후보이며 실제 정지 원인은 아직 재현하지 않았다.

### 신규 클래스 분리 제안

| 후보 파일 | 분리할 책임과 적용 조건 |
| --- | --- |
| `RunEndReason.cs` | 사망과 시간 초과를 정산이나 연출에서 구분할 때 종료 원인을 표현한다. |
| `ObstacleAvoidance.cs` | 여러 이동 주체가 같은 장애물 검사·우회 계산을 공유할 때 분리한다. |
| `BossDirectionIndicator.cs` | 월드 좌표를 화면 좌표로 바꾸고 화면 경계와 표시 여부를 관리한다. |
| `VegetationInteractionManager.cs` | 여러 몬스터의 반응 정보를 모아 셰이더에 전달하는 책임을 맡는다. |

위 네 파일은 생성하지 않았다. [덤불 중앙 접힘](../기능/아트표현/기록/2026-12-15-THICKET-MOTION.md)은 기존 머터리얼 값을 조정해 비교한 별도 문제다.

## 최초 요청 당시 기록

아래 7건과 식생 요청은 결정 전 이력이다. 현재 적용 범위와 미정 사항은 위의 정리와 [마일스톤](../../MILESTONES.md)을 따른다.

### 맵과 이동

1. 맵 크기를 현재의 1.5배로 확대한다. 가로·세로 각각 1.5배인지 전체 면적 1.5배인지는 구현 전에 확인한다.
2. 확대된 맵에서 전체 오브젝트 수를 재조정한다. [기존 초원 배치](../기능/아트표현/기록/2026-12-14-MEADOW-BALANCE.md)와 비교해 밀도와 이동 공간을 점검한다. 목표 수량은 미정이다.
3. 일반 적과 보스가 맵 오브젝트에 반응하는 방식을 강화한다. 대상과 반응 방식은 미정이다.
4. 대형 보스가 나무와 충돌한 뒤 움직이지 못하는 현상을 수정한다. 사용자가 보고한 증상으로, 크기와 충돌의 관계는 재현 후 확인한다. 기존 나무 우회 이동 검토와 연결하되 해결 방식은 열어 둔다.

### 보스전

5. 보스전 제한 시간을 15초에서 30초로 연장한다. 등장 시 표시와 실제 제한 시간을 함께 맞춘다.
6. 시간 초과 시 재시작 흐름을 변경한다. 현재 [Stage.cs](../../Assets/Scripts/Stage/Stage.cs)는 제한 시간이 끝나면 같은 스테이지의 일반 전투로 돌려보낸다. 보스전부터 재도전할지 회차 처음부터 시작할지는 확인이 필요하다.
7. 전투 화면에서 보스의 대략적인 위치를 알 수 있도록 표시한다. 표시 방식과 노출 조건은 미정이다.

이번에는 기존 문서와 시간 초과 처리 코드를 읽고 목록만 갱신했다. Unity 실행과 충돌 재현은 진행하지 않았다.

### 식생과 플레이어 가림

등록 당시 `TREE-SOFT-MASK`와 `MEADOW-VARIANTS`는 구현 전이었다.

- 나무와 맵 경계에 남는 원형 테두리를 줄인다. 플레이어 앞에 있는 나무의 실제 렌더링 영역에서만 중심 알파를 0까지 낮추고, 외곽은 smoothstep으로 원래 알파까지 복원한다. 맵과 다른 오브젝트, 플레이어 뒤의 나무는 그대로 유지한다.
- 기존 Tree 셰이더와 가림 판정을 먼저 확인한다. 바람과 플레이어 이동에 따라 변형된 위치를 기준으로 마스크를 계산하고 원래 색상과 텍스처를 보존한다. 반경·최대 투명도·경계 폭·전환 속도를 Inspector에 노출한다. 모바일에서 추가 패스와 텍스처 샘플링을 최소화한다.
- 나무 외형 2종을 추가하고 전체 나무 크기를 1.2배로 확대한다. 뿌리 충돌 범위도 맞추고 대형 보스 통과 여부를 함께 확인한다. 신규 식생은 덤불숲으로 정했다. 덤불숲의 충돌과 별도 게임 효과는 미정이다.
