# 슬라임 공격 준비 자세와 착지 충격파

2026-11-30 · Unity `6000.5.10f1` · `IngameScene`

사용자는 일반 슬라임과 왕관 보스의 공격을 일반 도약과 쉽게 구분할 수 있도록 요청했다. 착지와 생존 피격 시 0.5초 정지는 사용자 작성 코드에 이미 반영돼 있었다. 이번 작업에서 에이전트는 Unity MCP로 준비·착지 자세를 보강하고 첫 착지에 Shuriken 충격파를 연결했다. [현행 기획](../../../../GAME_DESIGN.md#2026-11-30-슬라임-공격과-피격-정지) · [이전 공격 검토](2026-11-29-SLIME-ATTACK-REVIEW.md)

## 변경 내용

- 소·중·대형 `SlimeAttack` 클립의 `BodyMotion` X·Y 스케일을 준비 구간 10%·18%와 첫 착지 68%에서 조정했다. 몸을 더 낮고 넓게 만들어 공격 준비와 착지를 읽기 쉽게 했다. 왕관 보스는 대형 클립을 공유한다. 클립 길이와 이동·타격 기준인 이륙 18%, 착지 68%는 유지했다.
- `SlimeAttackImpact` 프리팹에 기존 `LandingRipple` 머터리얼을 쓰는 단발 Shuriken 링을 만들었다. 0.24초 동안 바닥에서 바깥으로 퍼지며 사라진다. 첫 착지의 판정 위치에서 재생하고 `_attackHitRange`에 따라 크기를 조절한다. 일반 도약에는 기존 속성별 먼지가 나온다.
- `LandingDustPool`의 기존 재사용·스테이지 초기화 경로에 충격파 프리팹을 연결했다. `SlimeMotion`의 첫 착지 분기에서 판정, 속성 먼지, 충격파를 처리한 뒤 기존 정지 코드를 실행한다. 피해량, 사거리, 피격 정지 코드와 머터리얼 원본은 보존했다.

## 확인 결과

- Unity MCP로 세 클립이 1초이며 18%·68% 키를 유지하는지, 충격파가 단발·0.24초·자동 재생 꺼짐·확대와 페이드 상태인지 확인했다. `IngameScene` 변경은 착지 효과 풀의 프리팹 참조 한 줄이다. 프로젝트 스크립트 컴파일과 도메인 리로드가 완료됐다. Console에는 Unity AI Assistant 패키지의 구독 오류가 표시됐다.
- Play Mode는 실행하지 않았다. 다음 재생 확인에서는 같은 시야에서 일반 도약과 공격의 착지를 비교하고, 링이 타격과 동시에 보이는지 및 보스도 0.5초 정지 후 자연스럽게 이어지는지 본다. 작업 당시 기록에 남은 체력 1에서는 생존 피격을 확인하기 어려웠다. 공유 직전의 프리팹 수치는 [현재 작업 현황](../../../기록/2026-11-30-FIRST-GOAL-STATUS.md)을 따른다.

## 사용자 피드백 반영

- 콘솔 캡처와 로컬 에디터 로그에서 `Particle Velocity curves must all be in the same mode`를 확인했다. 기존 `LandingDust`가 X·Y만 범위값으로 설정해 단일값인 Z와 모드가 달랐다. 먼지는 모듈을 잠시 끈 상태에서 X·Y·Z를 모두 `TwoConstants`로 맞춘다. 충격파는 `PlayBurst()`로 발사해 프리팹의 속도 모듈을 끈 채 기존 확대·페이드만 사용한다. 두 효과의 풀 반환 경로는 유지했다.
- 사용자는 공격 모션의 힘과 착지가 약하다고 했다. 첫 보강에서는 압축의 크기 위주로 변경해 기존 도약의 박자가 유지됐다. 세 공격 클립에서 이륙 직전의 낮은 자세를 한 박자 유지하고, 이륙 직후 몸이 빠르게 늘어나도록 키를 다시 잡았다. 정점에서 몸을 모은 뒤 발이 닿는 순간 넓고 낮게 눌리게 했으며, 0.5초 정지에서 풀린 뒤에는 높은 재도약 대신 짧은 반동으로 자세를 회복한다. 그림자는 착지에 맞춰 넓어지고 HP바와 속성 표시가 몸을 따라가도록 곡선을 맞췄다.
- Unity MCP에서 저장된 세 클립의 길이 1초, 이륙 18%·첫 착지 68%의 바닥 높이, 몸·HP바와 몸·속성 표시의 곡선 일치를 확인했다. 충격파 프리팹의 속도 모듈이 꺼져 있고 크기 모듈은 켜져 있음을 확인했다. C# 재컴파일과 도메인 리로드 후 `PlayBurst()`가 로드됐으며 C# 컴파일 오류가 없었다. 수정 후 Play Mode에서 오류 재발 여부와 시각적 체감은 아직 확인하지 않았다. 캡처의 비활성 Animator 경고는 기존 플레이어 씬 해제 경로의 별도 기록을 참고한다. [기존 경고 기록](../../../기록/2026-11-29-GAMEPLAY-HANDOFF.md#관련-코드와-남은-문제)

## 파일 기준

로컬 폴더에서 Git 커밋을 확인할 수 없어 변경 파일의 SHA-256 앞 16자리를 기록한다.

| 파일 | SHA-256 앞 16자리 |
| --- | --- |
| `Assets/Scripts/Effects/LandingDust.cs` | `6f98eb622474372c` |
| `Assets/Scripts/Effects/LandingDustPool.cs` | `599a6a906842420d` |
| `Assets/Scripts/Enemy/SlimeMotion.cs` | `a254304e4e5ae138` |
| `Assets/Scenes/IngameScene.unity` | `c686f6353a096b2c` |
| `Assets/Prefab/Effects/SlimeAttackImpact.prefab` | `41b360f12795d542` |
| `Assets/Animations/Slime/SlimeAttackSmall.anim` | `54887c561b96ec10` |
| `Assets/Animations/Slime/SlimeAttackMedium.anim` | `c781549f4bdaaea3` |
| `Assets/Animations/Slime/SlimeAttackLarge.anim` | `f131df352db48551` |
