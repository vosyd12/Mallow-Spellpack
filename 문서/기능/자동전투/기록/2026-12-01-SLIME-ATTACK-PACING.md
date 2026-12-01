# 슬라임 공격 모션 보강과 착지 후 대기

2026-12-01 · Unity `6000.5.10f1` · `IngameScene`

사용자는 슬라임 공격 모션의 힘이 약하다고 보고했고, 이륙과 착지 직전 클립을 보강하고 착지 후 대기를 줄이는 방향으로 Unity MCP에서 수정·검증해 달라고 요청했다. [현행 규칙](../../../../GAME_DESIGN.md#2026-11-30-슬라임-공격과-피격-정지) · [수정 전 실측](2026-12-01-SLIME-MOTION-PLAY-VALIDATION.md)

## 변경

- `SlimeAttackSmall.anim`·`SlimeAttackMedium.anim`·`SlimeAttackLarge.anim`의 `BodyMotion` X·Y 스케일 키를 조정했다. 이륙 직후 세로로 가장 길어지는 시점은 클립 22.6%에서 21.6%로 앞당겼고, 세로 배율은 1.51에서 1.58로 올렸다. 착지 직전 66.5% 지점의 세로 배율은 1.33에서 1.48로, 가로 배율은 0.77에서 0.70으로 조정했다. 이륙 18%, 첫 착지 68%, 땅에 닿는 높이와 착지 압축 자세를 유지했다. 왕관 보스는 대형 클립을 사용한다.
- 소·중·대형 기본 프리팹의 `SlimeMotion._stopDuration`을 0.50초에서 0.18초로 조정했다. 착지 자세 고정 0.05초를 유지하고, 반동 뒤 대기는 0.45초에서 0.13초로 줄였다. 수치는 첫 비교를 위해 에이전트가 정한 임시값이다. 속성 변형 18종과 왕관 보스가 바뀐 값을 상속한다. 기존 직렬화 필드로 조정할 수 있어 C#과 씬은 편집하지 않았다.

## 정상 속도 Play Mode

로컬 Unity MCP로 기본 스폰을 확인하고, Play Mode 안에서 검증 위치와 피해 조건을 조정했다. 시간은 게임 시간이며 프레임별 샘플로 측정했다.

| 상황 | 결과 |
| --- | --- |
| 소·중·대형과 왕관 보스 | 네 개체 모두 클립 68%에서 착지 자세와 충격파를 확인했다. 반동 후 몸의 세로 배율은 1.00으로 돌아왔다. 착지부터 다음 준비까지 소형 0.48초, 중형 0.51초, 대형과 보스 0.55초를 관측했다. |
| 명중과 빗나감 | 동시 공격 장면에서 플레이어 피해 이벤트와 충격파를 확인했다. 중형 단독 시험에서 착지점과 플레이어를 2.10 유닛 떨어뜨리자 피해 0회, 충격파 1회, 지면 위치 변화 0.0000 유닛을 확인했다. 이때 착지부터 다음 준비까지 약 0.50초였고 이후 일반 점프 착지도 재생됐다. |
| 공중 생존 피격 | 정지 중 두 번 더 피해를 적용했을 때 HP는 줄었고 정지 타이머와 Animator 진행 위치는 유지됐다. 적용 간격이 지난 뒤 다음 피격에 0.06초 정지가 다시 걸렸다. |

이전 실측에서 중형이 착지 후 준비까지 약 0.82초였고, 이번 정상 속도 시험에서는 약 0.50초였다. 차이는 프리팹에서 줄인 대기 시간 0.32초와 일치한다. 시험 중 오류·경고가 없었으며 플레이를 종료했다. 정식 밸런스 평가, 모바일 실기기, 보스 등장 연출부터의 전체 흐름은 확인하지 않았다.

## 검증본 식별

2026-12-01 문서 정리 중 현재 로컬 파일의 SHA-256 앞 16자리를 기록했다. 로컬 작업본에서 Git 커밋을 확인할 수 없으므로 다음 파일로 대조한다. 씬과 C#은 공격 보강 전후에도 동일하다.

`SlimeMotion.cs`의 표 값은 로컬 CRLF 기준이다. Git 저장용 LF로 바꾼 같은 내용의 SHA-256 앞 16자리는 `3fae7954229b6895`다.

| 파일 | SHA-256 앞 16자리 |
| --- | --- |
| `Assets/Scenes/IngameScene.unity` | `c686f6353a096b2c` |
| `Assets/Prefab/Stage.prefab` | `b56ee2ad3bd675de` |
| `Assets/Scripts/Enemy/EnemySpawner.cs` | `e9db36afc5a5c40f` |
| `Assets/Scripts/Enemy/Enemy.cs` | `2a28f943efe5ce0f` |
| `Assets/Scripts/Enemy/SlimeMotion.cs` | `c78337cca8472ff7` |
| `Assets/Scripts/Effects/LandingDustPool.cs` | `599a6a906842420d` |
| `Assets/Prefab/Effects/SlimeAttackImpact.prefab` | `41b360f12795d542` |
| `Assets/Prefab/SlimeSmall.prefab` | `44cac4209a05ccfb` |
| `Assets/Prefab/SlimeMedium.prefab` | `ae1b7bff9da80b7b` |
| `Assets/Prefab/SlimeLarge.prefab` | `25708547aab59162` |
| `Assets/Prefab/Slimes/StageBossSlime.prefab` | `31f3e1572f52837e` |
| `Assets/Animations/Slime/SlimeAttackSmall.anim` | `59494dd89306079b` |
| `Assets/Animations/Slime/SlimeAttackMedium.anim` | `69c6ea2c9eadc3f8` |
| `Assets/Animations/Slime/SlimeAttackLarge.anim` | `708cf7ae07744ed2` |
