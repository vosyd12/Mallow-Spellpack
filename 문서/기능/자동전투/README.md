# 자동전투

## 구현 현황

- [x] 키보드·가상 조이스틱 이동과 기본 공격 자동 발사, 적 추적·도약과 일반 슬라임의 접촉 피해를 연결했다.
- [x] 기본 공격과 물방울은 발사자별로 `Bullet`을 최대 16개씩 대기시킨다. 동시 발사 수는 제한하지 않는다. 적중·표적 소멸·수명 종료·전투 정리 시 표적과 콜백을 비우고 반환한다.
- [x] 도약 중에는 `SlimeMotion`에 이동을 맡긴다. 정지 중에는 웅덩이 감속 조회를 생략하며, 나무 충돌 검사는 `StageScenery`의 줄기 목록과 같은 대상을 집합으로 조회한다.
- [x] 일반 공격 적중에 [전용 Local Volume](../../../Assets/Settings/ImpactVolumes/BasicAttackHit.asset)을 연결했다. 물방울은 스킬 전용 효과를 유지한다. 최대 비중 0.42, 지속 시간 0.23초의 밝기는 확인 대기다.
- [x] [PlayerHitDamage](../../../Assets/Scripts/Player/PlayerHitDamage.cs)에서 기본 피해 10~15에 공격력의 2/3(버림)~전부를 각각 더한다. 공격력 15는 치명타 전 20~30이며 표시값은 적의 남은 HP를 넘지 않는다. 변경 후 플레이 확인 대기다.
- [x] [EnemySpawner](../../../Assets/Scripts/Enemy/EnemySpawner.cs)는 일반 슬라임 6속성 × 3크기를 사용한다. 화면 밖 생성 위치를 찾고 일반 적 상한과 [보스 자리](../보스/README.md)를 별도로 계산한다.
- [x] [플레이어 타격](../../../Assets/Scripts/Enemy/Enemy.cs)은 공격 보정 후 실제 HP 손실을 기준으로 생명력을 흡수한다. 방어·회피·재생과 보호막은 [Player](../../../Assets/Scripts/Player/Player.cs)에서 처리한다.
- [x] 피격 정지, 체력바·피해 숫자, [경험치 구슬](../레벨업/README.md), 슬라임 착지와 식생 반응을 연결했다.
- [x] Android·iOS에서 HP가 줄면 [모바일 피격 진동](모바일-피격-진동.md)을 요청한다. 사망 타격도 포함하며 회피·보호막 차단은 제외한다. 최초 값은 `Player`의 `Vibrate On Damage`를 따른다. [인게임 설정창](../모바일UI/README.md#구현-현황)에서 선택하면 `PlayerPrefs`의 `Mallow.Settings.VibrateOnDamage`에 저장한다. 실기기 진동과 재실행 후 복원은 확인 대기다.
- [ ] 자동 공격의 표적 선택과 적의 거리 유지·도약 전환을 다듬는다.
- [ ] 광역·단일 공격 피해, 플레이어·적·보스 전투 수치와 HitStop 조정이 남았다.

**사용자 확인 완료** — 크기별 착지 후 대기와 화면 비율별 모서리 생성 위치를 확인했다. 슬라임 주변 풀 반응이 약한 문제는 남아 있다.

[전투 최적화 전후 비교](기록/2026-12-27-전투-최적화-검증.md)에서 300마리의 에디터 평균은 118.5 → 138.9 FPS였다. 150마리에서는 하락했다. 보스 포함 301마리와 반복 처치를 확인했다. [첫 측정](기록/2026-12-27-SPAWN-PERFORMANCE.md)과 [코드 분리 직후](기록/2026-12-27-REFACTOR.md)의 에디터 실행 조건에 따른 편차가 크며 모바일 실기기 성능은 미확인이다.

2026-12-21 [크기별 착지 후 대기](기록/2026-12-21-SLIME-LANDING-DELAY.md) · 소·중·대 기본 프리팹의 `SlimeMotion > Post Landing Delay`에서 일반 착지 뒤 대기 시간을 조절한다.

2026-12-21 [슬라임 착지 효과](기록/2026-12-21-SLIME-LANDING-VFX.md#크기별-착지-이펙트) · `LandingDust` 속성 프리팹에서 지면 애니메이션을, 씬의 `LandingDustPool`에서 소·중·대 배율을 조절한다.

2026-12-21 [경험치 구슬 Bloom](기록/2026-12-21-EXPERIENCE-ORB-BLOOM.md) · `ExperienceCore.mat`의 `Emission`과 `Core halo`에서 구슬 본체의 발광 색과 후광 강도를 조절한다.

2026-12-21 [기본 공격 투사체 발광](기록/2026-12-21-BASIC-ATTACK-GLOW.md#경험치-구슬과-기본-공격-구분) · 탄환은 연한 주황색 본체, 짧은 주황색 꼬리와 명중 불꽃으로 표시한다. `BulletBody.mat`와 `BulletGlow.mat`에서 본체와 파티클 발광을 각각 조절한다.

2026-12-21 [전투 시인성과 환경 그림자](../../기록/2026-12-21-COMBAT-VISUAL-IMPLEMENTATION.md) · 1차 적용과 검증 기록

## 플레이 피드백

- **성장 제안** — 기본 공격 자체를 강화할 수 있는 선택지를 추가하자는 의견이다. 강화 방식과 수치는 미정이다.

## 수정 안내

[EnemySpawner](../../../Assets/Scripts/Enemy/EnemySpawner.cs)가 Inspector 설정을 [SpawnPoint](../../../Assets/Scripts/Enemy/SpawnPoint.cs)에 전달한다. [EnemyList](../../../Assets/Scripts/Enemy/EnemyList.cs)는 수량과 등록 순서, [EnemySearch](../../../Assets/Scripts/Enemy/EnemySearch.cs)는 일반 공격과 연쇄 번개의 대상을 관리한다. 플레이어와의 거리는 `_playerSafeDistance`와 `_maxSpawnDistance`, 나무·경계 여백은 `_treeSafeDistance`와 `_edgePadding`에서 바꾼다. `_maxSpawnAttempts`를 늘리기 전에 배치 가능한 공간부터 확인한다.

2026-12-18 [경험치 구슬 흡수 Trail 연장](../../기록/2026-12-18-MEADOW-AND-EXP-VISUAL-TUNING.md)

2026-12-18 [슬라임 공격 가독성·발사점 HDR·기본 공격 후속 항목](../../기록/2026-12-18-PROJECT-ISSUES.md#전투-연출)

2026-12-16 [왕관 보스 경로 탐색](../보스/기록/2026-12-16-BOSS-NAVIGATION.md) · 보스 도약에만 A*를 연결했다. 일반 적 이동은 유지하며 실제 끼임 재현과 검증은 남았다.

2026-12-15 [보스 생성·도약과 식생 상호작용 검토](../../기록/2026-12-15-MAP-BOSS-FOLLOW-UP.md#c-후속-작업과-추천-순서)에서 왕관 보스의 실제 이동 경로가 SlimeMotion임을 확인했다. 나무 끼임의 원인은 재현이 필요하다.

2026-12-15 [타격에서 표시까지](../../기록/2026-12-15-COMBAT-STATUS.md#타격에서-표시까지) 대상별 상성, 개별 치명타와 최종 피해 절삭을 연결했다. 치명타가 발생하면 상성 배율은 계산에 유지하고 숫자는 치명타 스타일만 사용한다. 슬라임 반동 컴포넌트의 프리팹 연결과 실전 확인은 남았다.

2026-12-15 [초원 확대와 나무 가림](../../기록/2026-12-15-MEADOW-EXPANSION.md)을 적용했다. 당시에는 보스 우회와 이동 검증이 남았다.

인게임 카메라 직교 크기는 `8`이고 Stage 로컬 크기는 `45 × 56.4`이다. 일반 추적과 보스 등장 줌에 카메라 경계 제한을 적용했다. [초원 규칙](../../../GAME_DESIGN.md#2026-12-11-초원-시야와-맵-경계) · [초원 배치와 후처리 기록](../../기록/2026-12-11-MEADOW-LAYOUT-AND-POST-PROCESSING.md)

일반 슬라임은 맵 내부에서 플레이어와 나무를 피하고 카메라 밖에 생성한다. `MEADOW-EXPANSION` 후속 검토 범위는 화면 비율별 모서리 생성 실패와 나무 주변 우회 이동이다. [초기 논의](../../기록/2026-12-14-MEADOW-FOLLOW-UP.md)

경험치는 [구슬 수집](../../../GAME_DESIGN.md#2026-12-11-경험치-구슬-수명과-exp-바) 시 지급하고 EXP 바를 갱신한다. 현재 구슬 연출은 사용자 승인을 받았다. [EXP 바 추가 강조](../../기록/2026-12-15-EXP-ORB-FEEDBACK.md)는 미적용이다.

## 현행 `IngameScene` 기준 · 2026-12-02

`Stage.prefab`에서 일반 슬라임 6속성 × 3크기와 왕관 보스를 연결한다. `SlimeMotion`은 일반 슬라임의 플레이어 접촉에 개체별 쿨다운을 적용하고, 왕관 보스는 첫 공격 착지에서 타격·먼지·충격파를 처리한다. 생존 피격은 현재 도약과 몸체 재생을 잠시 멈추며, 정지 중 추가 피해는 타이머를 갱신하지 않는다. [현행 규칙과 시범값](../../../GAME_DESIGN.md#2026-11-30-슬라임-공격과-피격-정지) · [검증 범위](VALIDATION.md)

플레이어 사망 시 [정산 후 로비 복귀](../보상전리품/README.md#구현-현황)로 이어진다.

플레이어와 슬라임의 실제 피격은 머리 위 체력바와 피해 숫자에도 반영된다. [피격 표시 연결과 확인 범위](../모바일UI/기록/구현기록.md#d1203-1)

### 씬과 코드 연결

왕관 보스 공격은 깊게 눌린 준비 자세, 빠른 하강과 착지 뒤 반동을 재생한다. 일반 슬라임은 이동 도약과 접촉 피해를 사용한다. [접촉 피해와 사망 외형](../아트표현/기록/2026-12-21-SLIME-PIXEL-SPRITES.md#접촉-피해와-사망-외형)

| 위치 | 역할 |
| --- | --- |
| [씬](../../../Assets/Scenes/IngameScene.unity) · [스테이지 프리팹](../../../Assets/Prefab/Stage.prefab) · [EnemySpawner](../../../Assets/Scripts/Enemy/EnemySpawner.cs) | 일반 적과 보스 프리팹을 등록하고, 등장한 적에 플레이어와 스테이지를 전달한다. |
| [SlimeMotion](../../../Assets/Scripts/Enemy/SlimeMotion.cs) · [공격 클립](../../../Assets/Animations/Slime) | 일반 도약과 공격을 나누고 이동·Animator·착지 판정을 맞춘다. 공격 클립의 소형 22%, 중형 30%, 대형 38%에서 이륙하며 68% 첫 착지에서 판정한다. 왕관 보스는 대형 공격 클립을 공유한다. |
| [Enemy](../../../Assets/Scripts/Enemy/Enemy.cs) · [착지 효과 풀](../../../Assets/Scripts/Effects/LandingDustPool.cs) | 피해와 색상 반응 후 생존한 적에만 피격 정지를 요청한다. 공격 충격파는 명중과 빗나감 모두에 표시한다. |
| [소형](../../../Assets/Prefab/SlimeSmall.prefab) · [중형](../../../Assets/Prefab/SlimeMedium.prefab) · [대형](../../../Assets/Prefab/SlimeLarge.prefab) | `Stop Duration` 0.18초를 세 기본 프리팹에서 설정한다. 이 값은 공격 클립 재생에 더하는 시간이며, 자세 고정 0.05초와 반동 뒤 대기 0.13초로 쓰인다. 속성 변형과 보스는 이를 상속한다. |

## 후속 확인

[전투 수치·HitStop 조정](../../기록/2026-12-18-COMBAT-BALANCE-AND-HUD.md#전투-밸런스와-피격-연출)은 남아 있다. 이전 스테이지별 처치 목표는 [현재 보스 등장 조건](../보스/README.md#구현-현황)으로 대체됐다.
후속 검토 항목은 [CONFIG-VALIDATION · 공통 설정과 연결 검증](../../기록/2026-12-15-CONFIG-VALIDATION.md)을 참고한다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy) · [본편 구현 경위](기록/구현기록.md)
