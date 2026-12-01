# 자동전투

## 현행 `IngameScene` 기준 · 2026-12-01

`Stage.prefab`에서 일반 슬라임 6속성 × 3크기와 왕관 보스를 연결한다. 공격 클립은 이륙 직후와 착지 직전의 몸체 변형을 강조한다. `SlimeMotion`은 첫 공격 착지에서 타격·먼지·충격파를 한 번 처리한 뒤 짧은 자세 고정, 착지 반동, 제자리 대기를 순서대로 적용한다. 생존 피격은 현재 도약과 몸체 재생을 잠시 멈추며, 정지 중 추가 피해는 타이머를 갱신하지 않는다. [현행 규칙과 시범값](../../../GAME_DESIGN.md#2026-11-30-슬라임-공격과-피격-정지) · [대화·분석·결정 기록](기록/2026-12-01-SLIME-MOTION-DECISIONS.md) · [검증 범위](VALIDATION.md)

플레이어가 사망하면 정산 팝업을 열고 확인 후 타이틀로 돌아간다. 보스 시간 초과 시 같은 스테이지를 재개한다. [사망 정산과 복귀](../보상전리품/README.md) · [작업 인수인계](../../기록/2026-11-29-GAMEPLAY-HANDOFF.md)

### 씬과 코드 연결

| 위치 | 역할 |
| --- | --- |
| [씬](../../../Assets/Scenes/IngameScene.unity) · [스테이지 프리팹](../../../Assets/Prefab/Stage.prefab) · [EnemySpawner](../../../Assets/Scripts/Enemy/EnemySpawner.cs) | 일반 적과 보스 프리팹을 등록하고, 등장한 적에 플레이어와 스테이지를 전달한다. |
| [SlimeMotion](../../../Assets/Scripts/Enemy/SlimeMotion.cs) · [공격 클립](../../../Assets/Animations/Slime) | 일반 도약과 공격을 나누고 이동·Animator·착지 판정을 맞춘다. 공격 클립 18%에서 이륙하고 68% 첫 착지에서 판정한다. 왕관 보스는 대형 공격 클립을 공유한다. |
| [Enemy](../../../Assets/Scripts/Enemy/Enemy.cs) · [착지 효과 풀](../../../Assets/Scripts/Effects/LandingDustPool.cs) | 피해와 색상 반응 후 생존한 적에만 피격 정지를 요청한다. 공격 충격파는 명중과 빗나감 모두에 표시한다. |
| [소형](../../../Assets/Prefab/SlimeSmall.prefab) · [중형](../../../Assets/Prefab/SlimeMedium.prefab) · [대형](../../../Assets/Prefab/SlimeLarge.prefab) | `Stop Duration` 0.18초를 세 기본 프리팹에서 설정한다. 이 값은 공격 클립 재생에 더하는 시간이며, 자세 고정 0.05초와 반동 뒤 대기 0.13초로 쓰인다. 속성 변형과 보스는 이를 상속한다. |

## 이전 프로토타입 기록

2026-11-05 [고블린·분홍 슬라임 펫](../장비배낭/기록/2026-11-05-BUILD_ITEMS_AND_GOBLIN.md): PetCompanion에 정의별 외형/배율/공격 간격과 고블린 접근·곤봉 근접 타격을 연결했다. 슬라임 펫만 분홍색이며 일반 적·보스 색상/모션은 유지한다. ActorShape의 몸체/스킬 렌더링 경계를 유지했고 새 전투·혼합 표시의 실행 검증은 남아 있다.

현재 렌더링: [몸체 왜곡 수정·렌더링 분리](기록/2026-11-04-RENDERING_ISOLATION_FIX.md). 몸체/스킬 스프라이트/스킬 선을 별도 머터리얼과 생성 API로 분리했다. MCP에서 같은 프레임의 셰이더 전후 비교와 최종 코드의 기본/합체 스킬·보스·펫 표시를 확인했다. 모바일 빌드·전체 회귀·사용자 최종 평가는 남아 있다. 관련 코드: `PrototypeVisuals.cs`, `PlayerAgent.cs`, `SlimeEnemy.cs`, `PetCompanion.cs`, `MallowPrototype*.cs`, `SpellBolt.cs`, `Assets/Resources/Rendering/`. [공통 구조](../../공통/렌더링/README.md). 아래 선행 기록은 당시 상태다.

선행 수정: [툴팁·슬라임 원형 메시](../../기록/2026-11-04-INVENTORY_TOOLTIP_AND_SLIME_MESH.md). `PrototypeVisuals.cs`의 공유 원형 스프라이트를 FullRect로 생성했지만 위 화염 장벽 결함은 해결되지 않았다. 탄성/공격/저장은 유지한다.

선행 문제 관찰: [슬라임 비대칭/쐐기형 실루엣](기록/2026-11-04-SLIME_SILHOUETTE_REPORT.md)을 R-06 범위에 포함했다. 사용자 이미지의 촬영 버전은 미확인이지만 최신 FullRect 코드에서도 위 화염 장벽 진단으로 현상을 재현했다.

현재 수정: [탄성 슬라임·펫 표시 분산·전기 물방울 속도](../../기록/2026-11-04-ELASTIC_SLIME_PET_SPACING_AND_ORB_SPEED.md). 속도 강화와 저장 9를 연결했고 정적 컴파일만 확인했다. 선행 MCP 결과는 수정 전 코드 기준이다.

최신 실행 확인: [8099 MCP 검증](../../기록/2026-11-04-MCP_LIVE_VALIDATION_RESULTS.md). 격리 Play에서 빌드/드래그 유지·물방울 크기·다중 펫·거절/복원을 확인했다. 슬라임 변형 중첩·펫 착지 겹침을 기록했으며 수정하지 않았다. 아래 이전 미실행/연결 실패는 당시 상태다.

[실행 검증 연결 시도·슬라임 변형 분석](../../기록/2026-11-04-MCP_VALIDATION_AND_SLIME_REVIEW.md): 재연결도 HTTP 404로 실패해 직접 실행은 미확인이다. 변형 구조/개선안만 정적으로 기록했고 코드는 수정하지 않았다.

[활성/대기 풀 계층 분리](../../기록/2026-11-04-RUNTIME_POOL_HIERARCHY.md): 활성 적/탄환과 비활성 대기 풀을 분리하고 대기 탄환 최대 64개를 보관한다. 정적 컴파일만 확인했다.

현재 수정 기준: [Ground·10종 강화·재클릭 구매](../../기록/2026-11-04-GROUND_AND_STAT_REVISIONS.md). 저장 형식 8/내용 2026-11-04.2이며 아래 5종/형식 7 설명은 선행 구현이다. 후보는 숙련/지속력/유대와 촉매 한정 공명을 실제 적용했다.

[Ground 개선 R-14](../../기록/2026-11-04-GAMEPLAY_UI_REVISION_REQUESTS.md): 시작 시 개별 타일 생성 대신 환경 프리팹 관리를 검토한다. Tilemap/단일 배경 방식은 미정이며 아직 구현하지 않았다.

갱신일: 2026-11-04. 현재 구현·수치·설계·확인은 [일반 적 3종·착지 공격·풀](기록/2026-11-03-ENEMY_VARIETY_AND_LEAP.md), 파일 기준은 [증거](기록/2026-11-03-ENEMY_VARIETY_EVIDENCE.json)를 따른다. [현행 규칙](../../../GAME_DESIGN.md#3-자동-전투와-hp-0-처리)과 [마일스톤](../../../MILESTONES.md#p1-자동-전투--구현-완료)을 구분한다.

## 확장 전투 스탯 — 구현

P1의 물리/마법 범위 피해·타격별 치명타·기본 공속·방어 감소율/고정 차감을 [기본 능력치 강화](../영구강화/기록/2026-11-04-ATTRIBUTE_UPGRADE_IMPLEMENTATION.md)에 연결했다. 펫 공속은 독립이며 현재 적/보스의 도약은 물리다. 수치/방어 상수는 임시값이고 최종 피해 최소 1은 유지한다. 실행/밸런스 검사는 하지 않았다.

## 현재 구현과 사용

기본 실행의 일반 전투에서 일반·군집·대형 슬라임이 맵 가장자리에서 혼합 등장한다. 활성 상한은 40이며 군집도 빈자리만큼 생성한다. 종류별 크기·장식·HP/공격/속도·공격 시간·보상은 외부 데이터에 연결했다. 종류와 속성은 별개이고 보스도 [공통 점프 공격](../보스/기록/2026-11-03-BOSS_SHARED_LEAP.md)을 사용한다.

플레이어는 자동 이동·탐지·기본 투사체 공격을 이어간다. 일반 적은 점프로 접근하고 공격 준비→높은 도약→착지 1회 타격→후딜을 반복한다. 도약 시작 목표를 고정하고 착지 범위를 벗어나면 빗나간다. 공중에도 스킬로 피해를 받을 수 있으며 지면 위치로 판정한다. 몸 눌림·높이·그림자·공격 예고·착지 표현을 연결했다.

기본 슬라임 경험치 10을 유지하고 군집/대형은 종류별 값을 사용한다. 군집도 개체당 기존 RecordKill 순서대로 집계한다. 사망한 적은 한 번 보상 후 비활성화하고 안전한 경계에서 풀로 회수한다. 전투 전환 제거에는 보상을 지급하지 않는다. HP 0은 기존 같은 스테이지 최대 HP/보스 게이지 0 재시작을 유지한다.

## 코드·데이터·연결

- [PlayerAgent](../../../Assets/Scripts/Prototype/PlayerAgent.cs): 탐지·자동 이동·공격·플레이어 피격 보호.
- [SlimeEnemy](../../../Assets/Scripts/Prototype/SlimeEnemy.cs): 종류별 지면 반경·공격 상태/잔여 시간·시각 표현·사망 비활성화.
- [등장·풀](../../../Assets/Scripts/Prototype/MallowPrototype.Enemies.cs): 그룹 가중 추첨·초기 예열·종류별 풀·SpawnId·반환 경계.
- [MallowPrototype](../../../Assets/Scripts/Prototype/MallowPrototype.cs): Update·처치 순서·보스/사망/스테이지 전환 정리.
- [SpellBolt](../../../Assets/Scripts/Prototype/SpellBolt.cs)·[연쇄 번개](../../../Assets/Scripts/Prototype/MallowPrototype.ElementalSkills.cs): 등장 ID 기반 타격 이력. 장수 공격 중 같은 오브젝트가 재등장해도 별도 적으로 처리.
- [StageRules](../../../Assets/Scripts/Prototype/StageRules.cs)·[데이터 안내](../../../GameData/README.md): 기준 수치·종류/스테이지 배율·종류별 경험치·엑셀 3개 시트와 DTO.

수치 형식 2·내용 버전 2026-11-03.3이며 개인 저장 payload 4는 유지한다. 카드/보스 정지에서 공격 상태를 보존하고 사망/전환에서는 취소한다. 재분배는 기존대로 적을 제거하지 않고 카드 선택 전투 정지를 따른다.

## 확인과 남은 범위

런타임 22개/Editor 3개 정적 컴파일 오류 0·기존 경고 10개와 활성 엑셀 파싱/검사·생성 데이터 대조를 확인했다. 전투·풀 검사는 정의만 보강했고 이번에는 Play·화면·저장 회귀 35개·실기기·성능을 실행하지 않았다. [확인 목록](VALIDATION.md)을 따른다. 경험치 6/25와 비중/군집 수·공격 수치는 에이전트 임시값이며 실제 사용감/최종 밸런스는 미확인이다.

예열은 14개이며 종류별 최고 수요에 따라 현재 3종+보스 최대 121개까지 보유할 수 있다. 활성 40과 비활성 풀 메모리를 구분한다. 풀 부족 시 생성·피격 FlashAt·기존 저장/다른 효과 비용은 남아 있으며 FPS 개선을 측정한 것은 아니다. [C-004 효과 풀](../../../MILESTONES.md#3-추가개선-후보)·[C-001 AI](../../../MILESTONES.md#3-추가개선-후보)·C-031 카드 지연은 후속 후보다.

## 선행 기록

[기본 5종](../스킬/기록/2026-11-03-FIVE_SKILL_EFFECTS.md)·[합체 2종](../스킬/기록/2026-11-03-FUSION_IMPLEMENTATION.md)·[쿨다운/UI 확인](../../기록/2026-11-01-IMPLEMENTATION_AUDIT.md)·[성능 조사](기록/2026-11-01-FOCUSED_PERFORMANCE_RECHECK.md)·[공통 사망 재시작](../보스/기록/2026-10-30-UNIFIED_DEATH_RESTART.md). 과거 실행 결과는 당시 코드 결과이며 최신 몬스터 변경으로 소급하지 않는다.

[보상](../보상전리품/README.md)·[보스](../보스/README.md)·[스킬](../스킬/README.md)·[저장](../저장오프라인/README.md)의 연결 경계를 함께 확인한다. Notion·MCP는 이번 작업에서 사용하지 않았다.
