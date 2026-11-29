# 인게임 SOLID 검토와 수정 순서

2026-11-28. 현재 작업 폴더의 프로젝트 C# 38개를 읽고, `IngameScene`의 주요 프리팹 참조와 카드·공격 애니메이션 이벤트를 대조했다. 재시작 실패 복구와 보스 HUD 상태 전달을 먼저 수정하고, 스킬 공개 API와 연출 코드의 책임을 정리한다. [11월 26일 인게임 코드 구조 검토](2026-11-26-INGAME-CODE-REVIEW.md)

2026-11-29 대조 결과, 사망 경로는 정산 후 타이틀 복귀로 변경됐다. 아래 같은 스테이지 재개 검사는 당시 사망 경로를 설명하며, 현행 `RestartRoutine()`의 전환 실패 복구 문제는 보스 타임아웃 경로에 남아 있다. [현재 코드와 검증 범위](기록/2026-11-29-GAMEPLAY-HANDOFF.md)

## 먼저 수정할 동작

| 우선순위 | 현재 코드와 영향 | 수정 방향 |
| --- | --- | --- |
| 1. 스테이지 재시작 | `Stage.RestartRoutine()`이 `Cover()` 또는 `Reveal()` 실패 시 `_isRestarting`을 해제하기 전에 종료한다. `Cover()` 실패 시 스테이지 초기화도 건너뛰며, `Reveal()` 실패 시 암전이 남을 수 있다. 이 상태에서는 전투와 일반 적 스폰이 막힌다. | 암전 실패 시에도 스테이지 초기화를 진행한다. 화면 복구 실패 시 전환 표시를 강제로 정리하고 재시작 상태를 해제한다. [Stage.RestartRoutine](../Assets/Scripts/Stage/Stage.cs#L287) · [ScreenTransition.PlayTransition](../Assets/Scripts/Stage/ScreenTransition.cs#L35) |
| 2. 보스 HUD | `Stage`가 계산한 `showingBossHealth`를 `SetInfo()`에 전달하지 않는다. 기본값이 `false`여서 보스 체력 100%도 처치 진행도 100%로 처리한다. 현재 씬에서는 안내 텍스트 컴포넌트가 비활성 상태다. | `showingBossHealth` 기본값을 제거하고 호출부에서 명시적으로 전달한다. [Stage.RefreshStageInfo](../Assets/Scripts/Stage/Stage.cs#L223) · [StageInfo.SetInfo](../Assets/Scripts/UI/StageInfo.cs#L29) · [씬의 텍스트 설정](../Assets/Scenes/IngameScene.unity#L19439) |

## SOLID 기준으로 확인한 구조

| 원칙 | 현재 구조와 수정 후보 |
| --- | --- |
| S · 단일 책임 | `Stage`는 전투 순서와 보스 카메라 이동·줌·복구를 함께 제어한다. 카메라 연출을 컴포넌트로 옮기고 `Stage`가 전투·타이머 시작 시점을 결정하도록 한다. `Player`는 보호막 부여·차단·만료 판정을 맡고, 프리팹 생성 및 Animator 제어를 표시 컴포넌트로 옮길 수 있다. [Stage](../Assets/Scripts/Stage/Stage.cs#L126) · [Player](../Assets/Scripts/Player/Player.cs#L391) |
| O · 개방-폐쇄 | 스킬 6종은 Inspector 등록을 통해 기존 카드 로직으로 편입된다. `StageScenery`는 장식 종류를 추가할 때마다 필드와 배치 호출이 늘어난다. 새 장식이 추가될 때 프리팹·배치 지점·수량을 담는 목록으로 바꾸는 것을 검토한다. [PlayerSkill](../Assets/Scripts/Effects/PlayerSkill.cs#L13) · [StageScenery](../Assets/Scripts/Stage/StageScenery.cs#L56) |
| L · 리스코프 치환 | 여섯 구현의 현재 자동 시전 호출은 성공 여부를 반환하고 `TryAutoCast()`가 성공 시에만 쿨다운을 시작한다. 해당 경로에서 치환 위반은 확인되지 않았다. 공개 `TryCast()`를 `protected`로 좁혀 획득·쿨다운 검사를 공통 진입점에서 보장한다. 획득은 `PlayerSkill.TryChooseSkill()`을 통해 스킬 상태와 슬롯 등록을 함께 처리하도록 공개 범위를 검토한다. [SkillBehaviour](../Assets/Scripts/Skill/SkillBehaviour.cs#L19) · [PlayerSkill](../Assets/Scripts/Effects/PlayerSkill.cs#L67) |
| I · 인터페이스 분리 | 보호막·화염 장판·무속성 흔적은 공통 시전 인자의 `EnemySpawner`를 사용하지 않는다. 조회 방식이 늘어날 때 워터볼·번개 연쇄·바람 돌풍에 필요한 적 조회 기능만 전달하는 방안을 검토한다. 슬롯 UI에는 아이콘과 쿨다운의 읽기 값만 전달할 수 있다. [EarthShieldSkill](../Assets/Scripts/Skill/EarthShieldSkill.cs#L22) · [SkillSlotUI](../Assets/Scripts/UI/SkillSlotUI.cs#L35) |
| D · 의존성 역전 | `WindPulseSkill`이 `SlimeMotion`을 직접 찾아 넉백을 적용한다. 다른 이동 방식의 적을 추가할 때 좁은 넉백 인터페이스를 검토한다. `Enemy.Die()`가 직접 지급하는 경험치·골드와 보스 진행도를 사망 신호를 받는 쪽으로 옮기면 적 코드에서 게임 모드 규칙을 분리할 수 있다. [WindPulseSkill](../Assets/Scripts/Skill/WindPulseSkill.cs#L50) · [Enemy.Die](../Assets/Scripts/Enemy/Enemy.cs#L147) |

## 수정 후 Play Mode 확인

- **재시작** — 정상 전환과 `Cover`·`Reveal` 실패를 따로 확인한다. 사망 시 시작 위치와 HP가 복구되고, 보스 타임아웃 시 살아 있는 플레이어의 HP가 유지되는지 확인한다. 두 경우 모두 같은 스테이지에서 암전이 해제되고 일반 스폰·전투가 재개돼야 한다. [타임아웃 기존 동작](2026-11-25-SURVIVORS-HANDOFF.md)
- **보스 HUD** — 처치 진행도 100%와 보스 체력 100%에서 게이지 모드와 안내 표시가 구분되는지 확인한다. 보스 안내 텍스트를 검사할 때는 테스트 중에 해당 컴포넌트를 활성화한다.
- **카드·시전** — 다섯 번째 스킬을 얻은 뒤 기존 스킬 강화만 제시되는지, 보유 스킬이 모두 최대 레벨이면 경험치가 보존되는지 확인한다. 미획득 스킬·쿨다운 중인 스킬은 시전되지 않고, 시전 조건이 맞지 않으면 쿨다운을 소비하지 않아야 한다.
- **연출 분리 후** — 카메라 연출 종료·중단 시 추적과 줌이 복구되고, 보스 타이머는 전투 시작과 맞물려야 한다. 보호막 차단·자연 만료·사망 시 판정과 표시가 함께 정리되는지 확인한다.

## 다음 작업 인수인계

- **결정** — **확정** 11월 28일에는 검토를 기록하고 코드 수정은 다음 작업에서 진행한다. **검토 중** 카메라·보호막 표시 분리 범위, 스킬 API 변경 범위. **보류** 적 조회·넉백 추상화와 장식 목록 전환은 관련 확장 시 검토한다.
- **적용** — 수정 순서와 재검증 기준을 기록했다.
- **검증** — 현재 로컬 소스 38개와 `IngameScene`의 관련 참조를 정적으로 대조했다. 전환 실패와 카드 5슬롯 경계 사례는 수정 후 최신 씬에서 Play Mode로 재검증한다.
- **다음 작업** — `Stage.RestartRoutine()` 복구 경로부터 수정하고 보스 HUD 인자를 연결한다. 이어서 스킬 공개 API를 좁힌 뒤 연출 분리 범위를 정한다.
- **공유 기준** — 로컬에서 마지막으로 확인한 `origin/main`은 `a0d2d16`이다. 이번 문서와 기존 인게임 씬·Safe Area 설정·로컬 C# 변경은 작업 폴더에 있다. 다른 환경에서 이어갈 때는 브랜치와 작업 트리를 먼저 대조한다.
