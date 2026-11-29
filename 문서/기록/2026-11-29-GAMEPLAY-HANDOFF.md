# 모바일 UI와 한 판 진행 인수인계

2026-11-28~29에 진행한 작업을 현재 씬·C#·기획과 대조했다. 사용자가 타이틀, 앱 복귀, 점수 집계와 저장의 C#을 작성했고, 에이전트는 Unity 씬·공용 UI·연출과 버튼 이벤트를 연결했다. 이번 갱신은 문서와 파일 대조를 진행했다.

## 구현과 검증 범위

| 작업 | 적용 상태 | 확인한 범위 |
| --- | --- | --- |
| HUD와 Safe Area | `IngameScene`의 `HUDCanvas`는 `Screen Space - Overlay`다. `SafeAreaLayout`이 기기 안전 영역을 앵커로 변환하고, 상대 배치와 배율은 RectTransform·Canvas Scaler가 맡는다. 현재 씬은 `Scale With Screen Size`, 기준 `1080×1920`, `Match Width Or Height`의 Width 기준이다. | 11월 28일 당시 에디터에서 세 가지 Free Aspect와 상단 인셋이 있는 시뮬레이터로 스탯 창 HP 툴팁의 상대 배치와 입력을 확인했다. 현재 스케일러 설정으로 다시 재생한 기록과 실기기 확인은 남았다. [11월 28일 기록](../../CHANGELOG.md#2026-11-28) |
| 타이틀과 앱 복귀 | 빌드 시작은 `TitleScene`이며 `PLAY`로 `IngameScene`을 연다. 타이틀과 인게임은 공용 `SettingsPanel`을 사용한다. `AppLifecycle`은 씬 전환에도 유지되고 앱 복귀 시점에 30초 유예를 판단한다. 프로세스 종료는 OS가 관리한다. | Unity 6000.5.10f1 복제 프로젝트에서 씬 이동과 설정창, 복귀 콜백의 10초·31초 경로를 확인했다. 홈 제스처와 OS 종료 후 재실행은 실기기 확인이 남았다. [타이틀과 앱 복귀](../2026-11-29-TITLE-AND-APP-LIFECYCLE.md) |
| 사망 정산과 재도전 | 사망 → 위에서 아래로 암전 → 정산 → 확인 버튼의 파티클과 페이드 아웃 → 타이틀이 아래에서 위로 공개된다. 배점은 소·중·대 1·2·3, 보스와 스테이지 클리어는 각각 10점이다. 사용자 지정 시범식은 `max(1, 총점 / 100)`의 정수 나눗셈이다. | 격리된 Windows Play Mode 540×960에서 46점·1포인트 저장, 확인 버튼 입력·파티클, 타이틀 역방향 공개를 확인했다. 전체 스테이지 주행, 실기기, 포인트 사용처는 미확인이다. [사망 정산 씬 연결](../기능/보상전리품/기록/2026-11-29-RUN-RESULT-SCENE.md) |
| 일반 슬라임 공격 | 크기별 Attack 클립과 속성 Variant 상속, 첫 착지의 타격·효과 호출을 확인했다. 준비 자세·착지 효과 보강과 착지 위치 예고는 검토 중이다. | 파일 참조와 시간 값만 확인했다. 공격의 인게임 가독성과 타이밍은 재생 확인이 남았다. [일반 슬라임 공격 검토](../기능/자동전투/기록/2026-11-29-SLIME-ATTACK-REVIEW.md) |

타이틀 작업에서 프로젝트 C# 40개와 자체 셰이더 2개에 주석을 보강했다. 당시 추가한 주석 줄을 제외한 바이트 일치를 확인했고, 이후 사망 정산 에디터 작업에서 기존 C# 변경 없이 씬과 에셋을 연결했다. [주석과 씬 연결 기록](../2026-11-29-TITLE-AND-APP-LIFECYCLE.md)

## 관련 코드와 남은 문제

- **타이틀·복귀** — `TitleMenu.Play()`가 전투 씬을 열고 `AppLifecycle.OnApplicationPause()`가 유예 시간을 계산한다. [TitleMenu](../../Assets/TitleScripts/TitleMenu.cs) · [AppLifecycle](../../Assets/Scripts/AppLifecycle.cs) · [공용 설정 패널](../../Assets/Prefab/UI/SettingsPanel.prefab)
- **정산·복귀** — `Enemy.Die()` → `Stage.RegisterEnemyKill()`로 처치를 기록하고 `Stage.CompleteStage()`에서 클리어를 집계한다. `Stage.GameOver()`가 정산을 한 번 시작해 `PermanentUpgradePoints`에 저장한다. `RunResultPanel`의 확인 Timeline이 `ScreenTransition.ReturnToTitle()`을 호출한다. [Stage](../../Assets/Scripts/Stage/Stage.cs) · [포인트 저장](../../Assets/Scripts/Stage/PermanentUpgradePoints.cs) · [정산 패널](../../Assets/Prefab/UI/RunResultPanel.prefab) · [화면 전환](../../Assets/Scripts/Stage/ScreenTransition.cs)
- **기존 문제** — 씬 해제 중 `PlayerMotion.OnDisable()`에서 비활성 Animator 경고가 기록됐다. 11월 28일 SOLID 검토의 전환 실패 복구는 현행 보스 타임아웃 경로에 해당하고, 보스 HUD의 `showingBossHealth` 전달 누락도 현재 코드에서 확인된다. SOLID 구조 개편은 검토 항목이다. [SOLID 검토](../2026-11-28-SOLID-CODE-REVIEW.md)

## 현재 파일 기준

`main`의 HEAD는 `a0d2d16`이다. 다음 SHA-256 앞 16자리는 11월 29일 문서화 시점의 작업 트리 대조값이다. 앞선 Play Mode의 전체 검증본과 동일한지 판단하려면 각 상세 기록의 검증 범위를 함께 확인한다.

| 파일 | SHA-256 앞 16자리 |
| --- | --- |
| `ProjectSettings/EditorBuildSettings.asset` | `9127931ce8e16d40` |
| `Assets/Scenes/TitleScene.unity` | `f824efa8bce17df2` |
| `Assets/Scenes/IngameScene.unity` | `bfb3b8eb8ec2c217` |
| `Assets/Scripts/AppLifecycle.cs` | `123a4469d2da10af` |
| `Assets/Scripts/UI/SafeAreaLayout.cs` | `d184460d3514b100` |
| `Assets/Scripts/Stage/Stage.cs` | `db3c59f7102645d3` |
| `Assets/Prefab/UI/RunResultPanel.prefab` | `c3db16918a5654c2` |
| `Assets/Animations/RunResult/ResultConfirm.playable` | `0982310396db2233` |
| `Assets/Animations/ScreenTransition/RevealUp.anim` | `d3228ea0cc4c4bc4` |
| `Assets/Scripts/Enemy/SlimeMotion.cs` | `d3e6a1e24d436eee` |
| `Assets/Prefab/Stage.prefab` | `b56ee2ad3bd675de` |
| `Assets/Prefab/Slimes/StageBossSlime.prefab` | `4e206e1570df69b6` |
| `Assets/Animations/Slime/SlimeAttackSmall.anim` | `bcd0d5494a8ec290` |
| `Assets/Animations/Slime/SlimeAttackMedium.anim` | `8febffa9ce951428` |
| `Assets/Animations/Slime/SlimeAttackLarge.anim` | `9a975f24be097e3d` |

## 다음 작업 인수인계

- **결정** — **확정** 모바일 타이틀의 `PLAY`·`SETTINGS`와 사망 정산 후 타이틀 복귀. 30초 유예와 100점 환산은 현재 적용 중인 시범값이다. **검토 중** 일반 슬라임 공격 표현과 Stage 5 최종 클리어 정산. **보류** 정식 환생·스킬 트리 등 5스테이지 검증 이후 과제. [현행 기획](../../GAME_DESIGN.md)
- **적용** — 타이틀에서 한 판을 시작하고 사망 정산 뒤 다시 타이틀에서 시작할 수 있다. 포인트 저장까지 연결됐으며 영구 강화에 소비하는 경로는 남았다. [구현 상태](../../MILESTONES.md#2026-11-25-신규-속성-스킬과-5스테이지-마일스톤)
- **검증** — 앱 복귀와 사망 정산은 위 표의 선행 Play Mode 범위에서 확인했다. 최신 씬과 슬라임 공격은 문서 갱신 시 파일을 대조했다.
- **다음 작업** — 승인된 실행 확인을 재개하면 변경된 작업본을 먼저 대조한다. 사용자가 지적한 일반 슬라임의 일반 도약과 공격을 세 크기에서 비교한다. 종료 흐름은 타이틀 → 전투 → 사망 정산 → 타이틀 → 재시작 순서로 확인하고, 모바일에서는 Safe Area와 30초 전후 홈 복귀를 확인한다. 공격 표현 선택과 Stage 5 최종 결과 처리에는 사용자 결정이 남아 있다.
- **공유 기준** — 로컬에 기록된 `origin/main`은 `a0d2d16`이다. 타이틀·사망 정산의 씬·프리팹·애니메이션·사용자 C# 및 이번 문서 갱신은 로컬 작업 트리에 있다. 새 환경에서는 이 기록과 현재 파일 상태를 대조한다.
