# 2026-12-16 왕관 보스 생성·이동과 방향 표시

[보스](../README.md) · [초원 조사 기록](../../../기록/2026-12-15-MAP-BOSS-FOLLOW-UP.md) · [스테이지 규칙](../../../../GAME_DESIGN.md)

## 문제와 수정 근거

| 문제 | 확인한 원인과 적용한 변경 |
| --- | --- |
| 맵 끝에서 보스까지 이동 시간이 길어짐 | 기존 생성 코드는 플레이어 반대 사분면의 고정 좌표를 선택했다. 맵 확대에 따라 거리가 늘어나는 구조를 플레이어 기준 거리 추첨으로 변경했다. |
| 나무 앞에서 보스가 계속 직진함 | 프리팹의 기본 이동은 꺼져 있었고 실제 도약은 SlimeMotion에서 플레이어를 바로 향했다. 추적 경유지와 공격 착지 한계를 분리했다. 실제 끼임의 원인과 해소 여부는 플레이 확인이 필요하다. |
| 카메라 복귀 후 화면 밖 보스의 방향을 알기 어려움 | 실제 카메라에 투영한 보스 중심을 기준으로 화면 밖에서만 왕관을 표시한다. [기존 스킬 슬롯](../../모바일UI/기록/2026-12-16-BOSS-HUD.md)의 160×160 크기는 유지한다. |

## 적용 범위

이번 요청에서 직접 C#을 수정한 범위는 왕관 보스다. 일반 적의 화면 밖 생성 조건과 도약, 보스의 전투 시간·피해·보상은 유지한다. 씬과 프리팹을 저장할 필요 없이 기존 참조로 연결된다.

- EnemySpawner는 일반 적과 원형 띠 후보 생성을 공유한다. 보스는 등장 줌이 있어 화면 안도 허용한다. Inspector의 Boss Min Distance와 Boss Max Distance는 에이전트가 정한 시험값 7~10 월드 유닛이다. 최소 거리는 Player Safe Distance 이상이다. 나무와 벽을 확인한 뒤 직선 접근이 가장 쉬운 후보를 사용한다. 안전한 후보가 없으면 일반 적을 유지하고 0.5초 뒤 다시 시도한다.
- StageScenery가 모은 나무 뿌리와 보스의 BoxCollider2D를 EnemyNavigationGrid에 반영한다. EnemyPathfinder는 직선이 막힐 때 4방향 A*를 사용하고 경로에서 보이는 지점까지 직진한다. SlimeMotion은 IEnemyNavigation을 통해 도약 목표와 공격 이동 한계만 받는다. 기존 Enemy.Target과 착지 피해, 넉백 합산은 유지한다.
- Stage에서 카메라 복귀 후 StageInfo에 대상을 전달한다. HUDCanvas/SafeArea 아래 BossDirectionIndicator를 한 번 생성한다. BossCrownGraphic은 [Xbox 대비 지침](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/102)을 참고해 밝은 금색에 짙은 외곽선을 사용한다. Boss Crown Size는 슬롯 한 변의 절반인 80이다. 상단 300과 하단 205 UI 단위를 기준으로 공간을 비우고 터치 입력을 받지 않는다. 보스 중심이 화면 안으로 들어오거나 보스전이 끝나면 숨긴다.

## 정적 확인과 한계

Windows 로컬 작업본에서 Unity 6000.7.0f1의 Roslyn과 Assembly-CSharp 응답 파일에 신규 소스를 포함해 별도 출력으로 컴파일했다. 오류 0건, 기존 AppLifecycle·LandingDustPool·DamageNumberDisplay·DamageNumberVisual에서 정적 필드 관련 경고 8건이다. IngameScene의 Overlay·SafeArea 계층, 보스 원본의 이동·충돌체, 나무 4종의 원형 충돌체와 신규 GUID를 대조했다.

원형 뿌리는 외접 사각형으로 넉넉하게 검사한다. 좁은 틈이나 플레이어만 들어가는 구역에서는 최단 접근이 어려울 수 있다. 격자 간격은 0.4, 탐색 한도는 4,096회다. 생성 시 경로 전체의 도달 가능성까지 보장하지 않는다. Unity 실행, 기존 끼임 재현, 모서리·넉백·연속 전투, 실제 모바일 표시와 성능은 미확인이다.

## 플레이 확인 순서와 문제가 남을 때의 수정안

아래 항목은 실행 승인 후 확인한다. 수정안은 재현 결과에 따라 선택한다.

1. 맵 중앙과 네 모서리에서 생성 순간의 두 중심 사이 거리를 측정한다. 생성 대기가 반복되면 경계·나무·몸체 검사별 탈락 횟수를 먼저 확인한다. 안전한 후보가 고립된 경우에는 생성 확정 전에 접근 경로 검사 추가를 검토한다.
2. 나무 한 그루 뒤와 좁은 틈으로 이동하고 도약 중 넉백을 준다. 반복 정지 시 실제 충돌체와 막힌 격자를 겹쳐 보고, 모서리를 과도하게 막으면 원형 뿌리와 사각 몸체의 교차 검사로 정밀화한다.
3. 화면 네 방향으로 보스를 벗어나게 한 뒤 다시 진입한다. 왕관이 HUD를 가리면 SafeArea 기준 여백을 조정한다. 보스 처치·시간 초과·플레이어 사망·다음 전투에서 이전 표시가 남지 않는지도 확인한다.

## 코드 기준

Git 이력이 없는 작업본의 SHA-256이다.

```text
31724e5b05228d7dfb763786406b025b50ba3a5f0bc01ddb054d8e2d49a10509  Assets/Scripts/Enemy/EnemyNavigationGrid.cs
22924ac77c17f5d36d4fd4eb54a84cd120470d8cc7936e743d91642258b91a15  Assets/Scripts/Enemy/EnemyPathfinder.cs
b9e4337325cfb3c087d2e422804f624290e2e770a298ea9f8877da13db78a8c9  Assets/Scripts/Enemy/EnemySpawner.cs
cff0d679a35e443f02f323578ee06b2cd57d8a9e85cd84f8a1287012e27ef75a  Assets/Scripts/Enemy/IEnemyNavigation.cs
0d880473606e4f29f2fafdd333ae1ba03b20414cab7ce1ae2ffc54a033bc6b5c  Assets/Scripts/Enemy/SlimeMotion.cs
60648ed35efcd116d2f4c6d82168aac86f4afcbc77301b7bef23fc014dd885b3  Assets/Scripts/Stage/Stage.cs
1d41455b5182b51d6f86f3c6adbd20908a9689a7b90d68906fca7c19e154ca0f  Assets/Scripts/Stage/StageScenery.cs
61131a3d93c714cd2084eee8257a2a6b0c4b442d979be6314ddccf919170b85c  Assets/Scripts/UI/BossCrownGraphic.cs
8267a3a621175fe0aa07582832e8624db06f6200f9f9454df867a011bef9e76f  Assets/Scripts/UI/BossDirectionIndicator.cs
d8b6a39791d6793a13fd81d7ec7c39acb7f2407136875d625e0284e4c884ddc4  Assets/Scripts/UI/StageInfo.cs
```
