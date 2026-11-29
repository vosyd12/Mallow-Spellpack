# 일반 슬라임 공격 모션 확인

2026-11-29 일반 슬라임의 공격 모션이 실제 전투 경로에 연결된 상태인지 파일을 대조했다. 사용자는 공격이 밋밋하게 느껴진다고 했고, 에이전트는 참조와 타격 시점 및 연출 보강 후보를 검토했다. [현행 기획](../../../../GAME_DESIGN.md#미정-사항)

## 확인한 연결

| 크기 | `Attack` 상태에서 재생하는 클립 | 프리팹의 공격 지속 / 쿨다운 |
| --- | --- | --- |
| 소형 | 기본 `Slime.controller`의 `SlimeAttackSmall.anim` | 0.9초 / 2초 |
| 중형 | `SlimeMedium.overrideController`의 `SlimeAttackMedium.anim` | 1초 / 2.4초 |
| 대형 | `SlimeLarge.overrideController`의 `SlimeAttackLarge.anim` | 1.1초 / 3초 |

- `Stage.prefab`의 일반 적 목록은 6속성 × 3크기다. 속성 Variant는 해당 크기의 Animator와 공격 설정을 상속한다. 보스도 대형 프리팹을 기반으로 하므로 대형 공용 클립을 바꾸면 보스의 공격 표시에도 영향을 줄 수 있다. [스테이지 프리팹](../../../../Assets/Prefab/Stage.prefab) · [왕관 보스 프리팹](../../../../Assets/Prefab/Slimes/StageBossSlime.prefab)
- `SlimeMotion`은 공격 시작 후 정규화 시간 `0.18`에 이륙하고 `0.68`의 첫 착지에서 `TryHitPlayer()`와 `SpawnLandingDust(true)`를 한 번 호출한다. 세 공격 클립의 이륙·첫 착지 키와 대응한다. 일반 이동도 같은 속성별 먼지 풀을 사용하며 공격 착지에서는 강도·개수·확산을 보정한다. [SlimeMotion](../../../../Assets/Scripts/Enemy/SlimeMotion.cs) · [슬라임 Animator](../../../../Assets/Animations/Slime/Slime.controller)

## 사용자 관찰과 검토 중인 표현

이동과 공격이 같은 계열의 착지 먼지를 사용해 구분이 약해 보일 가능성이 있다. 이번 검토는 Controller·Prefab·C# 참조 확인까지 진행했다. 실제 전투에서 일반 도약과 공격을 나란히 재생해 사용감의 원인을 확인하는 작업이 남았다.

- **준비 자세와 착지 강조** — 공격 직전 몸을 더 눌러 준비 동작을 읽기 쉽게 만들고, 첫 착지에만 짧은 충격파 링을 표시한다. 기존 공격 시간·범위·피해는 그대로 적용하는 연출안이다. 공격 Clip과 Shuriken Particle System을 우선 검토한다.
- **착지 위치 예고** — 도약 전에 착지 지점을 표시해 회피 판단을 돕는다. 화면 정보량과 회피 난이도에 영향을 줄 수 있다. 정확한 위치나 실제 판정 범위를 표시하려면 `SlimeMotion`에서 결정한 착지 목표와 범위를 표시 쪽에 전달하는 연결이 필요할 수 있다.

두 안은 검토 중이며 적용한 연출은 없다. 재생 확인 시 세 크기의 일반 도약과 공격을 비교하고, 착지 판정과 효과 시점이 일치하는지 본다. 대형 공용 에셋을 변경하는 경우 보스 표시도 함께 확인한다. [공격 예고 작업 항목](../../../../MILESTONES.md) · [현재 대조 기준과 인수인계](../../../기록/2026-11-29-GAMEPLAY-HANDOFF.md#현재-파일-기준)
