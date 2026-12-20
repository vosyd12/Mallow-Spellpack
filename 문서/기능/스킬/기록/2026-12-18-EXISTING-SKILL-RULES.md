# 2026-12-18 기존 스킬 성장 규칙 결정

사용자가 물방울 웅덩이의 감속 중첩과 보스 적용, 대지 보호막의 지속·파괴, 바람 장막의 성장 방향을 확정했다. [검토 당시 선택지](../../../기록/2026-12-11-COMBAT-AND-AUDIO-DESIGN.md#스킬별-결정-대기)는 당시 기록이며 [현행 규칙](../../../../GAME_DESIGN.md#2026-12-10-인게임-경험치-수집과-스킬-확장)이 우선한다.

| 항목 | 구현 출발점과 확인할 조건 |
| --- | --- |
| 물방울 | [WaterBall.cs](../../../../Assets/Scripts/Skill/WaterBall.cs)에서 적중 지점의 웅덩이를 연결한다. 일반 적과 보스가 웅덩이 한 개·두 개를 통과할 때 같은 감속을 받고, 겹친 웅덩이 하나가 끝나도 남은 웅덩이 안에서는 감속이 유지되는지 확인한다. |
| 대지 보호막 | [EarthShieldSkill.cs](../../../../Assets/Scripts/Skill/EarthShieldSkill.cs)의 지급 경로와 [Player.cs](../../../../Assets/Scripts/Player/Player.cs)의 피격 처리를 수정 대상으로 본다. 현재 씬의 Lv.1 지속은 2초다. 보호막을 소진시키는 타격, 소진 직후 타격, 시간 만료의 피해와 연출을 각각 확인한다. |
| 바람 장막 | [WindPulseSkill.cs](../../../../Assets/Scripts/Skill/WindPulseSkill.cs)의 고정 넉백 속도에 레벨 성장을 연결한다. 넉백 증가량과 기존 반경 성장의 조정 여부는 밸런스 검토 범위다. |

기획과 구현 현황을 갱신했다. C#·씬·프리팹은 편집하지 않았고 Unity 실행 검증은 대기 중이다.

## 연쇄 번개와 무속성 스킬 변경

- **화염 장판** — 레벨별 피해 범위 성장 규칙을 유지한다.
- **연쇄 번개** — [LightningChainSkill.cs](../../../../Assets/Scripts/Skill/LightningChainSkill.cs)의 고정 대상 상한을 레벨 구간별로 바꾼다. 사용자가 지정한 Lv.1·3·5를 성장 경계로 적용하고 첫 대상을 합산한다. Lv.2·4는 각각 직전 상한을 따른다.
- **마력의 함정** — 플레이어를 따라 흔적을 만들던 `PureTrailSkill.cs`의 무속성 스킬을 대체한다. 발동 시 보이는 화면 안에 소환하고, 적 접촉 시 마법진 하나가 한 번 작동하는지 확인한다. 레벨별 소환 수와 피해 범위·수명은 현행 기획을 따른다.

기존 무속성 스킬의 이름과 동작을 교체하는 결정이다. 새 카드나 추가 슬롯 규칙을 도입하는 범위는 아니며, 코드와 에셋에는 기존 스킬이 남아 있다.

## 피해와 재발동 규칙 보완

- **마력의 함정** — 밟히지 않은 함정은 기존 `PureTrailMark.prefab`의 개별 흔적 수명인 2초를 시범값으로 쓴다. 기존 접촉 반경은 0.5다. 에이전트는 직접 접촉과 주변 폭발을 구분하면서 영향 범위를 가깝게 제한하도록 **폭발 반경 0.8**을 골랐다. 주변 피해는 사용자가 정한 직접 피해의 50%를 적용하며, 직접 맞은 적은 주변 피해에서 제외한다. 사용자가 플레이로 범위를 검토할 예정이다.
- **물방울과 대지 보호막** — 웅덩이가 겹쳐도 감속률은 동일하게 적용한다. 보호막 재발동은 현재 레벨 최대 흡수량과 2초를 새로 적용하며 이전 값을 누적하지 않는다.
- **바람 장막** — 반경과 넉백이 동시에 성장하면 제어력이 크게 올라가므로 스킬 레벨에는 넉백만 연결한다. 기존 Lv.1 반경은 씬에서 2 월드 단위다. 범위 패시브 카드의 추가 여부와 증가량은 검토 중이다.

사용자는 함정 주변 피해의 소수점 이하 절삭과 바람 장막의 고정 반경을 확인했다. 물방울 웅덩이는 적이 이번 물리 프레임에 이동할 변위에 감속 배율을 적용하는 방향으로 구현한다. [Enemy.cs](../../../../Assets/Scripts/Enemy/Enemy.cs)의 기본 이동과 [SlimeMotion.cs](../../../../Assets/Scripts/Enemy/SlimeMotion.cs)의 도약 이동 모두 해당하며, 넉백 변위는 더하기 전에 구분한다. 일반 적과 보스가 웅덩이를 지나며 실제 이동 거리가 줄어드는지, 공격 도약의 착지 타이밍이 어긋나지 않는지 확인한다.

## 연쇄 번개 대상 상한 적용

사용자가 코드 구조를 먼저 검토한 뒤 적용을 지시했다. [LightningChainSkill.cs](../../../../Assets/Scripts/Skill/LightningChainSkill.cs)의 `TryCast`는 기존 카드 레벨을 읽어 대상 상한을 한 번 계산한다. 대상 탐색 반복과 이펙트 목록에 같은 상한을 쓴다. 각 상한은 Inspector에서 조정할 수 있고 기존 씬의 `_maxTargets` 값은 Lv.3~4 필드로 읽힌다.

Unity 재컴파일 후 MCP로 `IngameScene`의 Player 컴포넌트에 표시되는 2·3·4와 Lv.1~5 계산 결과 2·2·3·3·4를 확인했다. Inspector 창을 캡처해 세 설정을 대조했다. 당시 저장 파일의 SHA-256 앞 16자리는 C# `7B8C52FE8DD23EB9`, 씬 `2B86D16466A29FDF`다.

**사용자 플레이 확인 · 2026-12-18** — 사용자가 직접 검증해 연쇄 번개의 레벨별 대상 상한이 정상 작동한다고 확인했다. 레벨별 실제 타격 수와 배치 조건은 별도로 보고되지 않았다.

## 화염 장판 반경 성장 적용

사용자가 코드 구조를 확인하고 적용을 지시했다. [FireAreaSkill.cs](../../../../Assets/Scripts/Skill/FireAreaSkill.cs)의 `TryCast`에서 현재 카드 레벨로 반경을 계산해 새 장판에 전달한다. [FireArea.cs](../../../../Assets/Scripts/Skill/FireArea.cs)의 `Initialize`는 받은 반경을 피해 검색과 루트 X·Y 배율에 쓴다. 애니메이션 키는 기존 경로에서 재생한다.

시범값은 `IngameScene`의 Lv.1 반경 1.5, 레벨당 증가량 0.15, `FireArea.prefab`의 제작 기준 반경 1.5다. Lv.1~5의 계산 반경은 1.50·1.65·1.80·1.95·2.10이다. 플레이에서 레벨 강화 후 새 장판의 테두리와 경계에 있는 적의 피해 여부를 사용자가 비교한다.

Unity 재컴파일 후 MCP에서 `IngameScene`의 스킬 설정과 연결된 장판 프리팹의 표시 기준값을 확인하고 위 계산 반경과 대조했다. Play Mode는 실행하지 않았다. 저장 파일의 SHA-256 앞 16자리는 `FireAreaSkill.cs` `BE2F904CC91C132D`, `FireArea.cs` `405CCC74A21F8406`다.

**사용자 플레이 확인 · 2026-12-18** — 사용자가 화염 장판의 변경을 직접 확인했고 통과로 평가했다.

## 바람 장막 넉백 성장 적용

사용자가 코드 구조를 확인하고 적용을 지시했다. [WindPulseSkill.cs](../../../../Assets/Scripts/Skill/WindPulseSkill.cs)의 `TryCast`는 `_radius`를 대상 판정·이펙트·식생 이벤트에 공통으로 전달한다. 레벨당 증가량은 넉백 속도에만 더해 `SlimeMotion.TryKnockback`에 전달한다.

최초 구현에서 Unity MCP와 Inspector 캡처로 `IngameScene` Player의 반경 2, 기본 속도 8, 레벨당 증가량 0.5와 지속시간 0.18초를 확인했다. 최초 저장 파일 SHA-256 앞 16자리는 `6BA04AF46C606B48`이다.

**사용자 플레이 확인 · 2026-12-18** — 사용자가 레벨당 증가량을 0.5에서 2.0으로 조정한 뒤 검증을 완료했다. 현재 `WindPulseSkill.cs`의 `_knockbackSpeedPerLevel`이 2.0이고, `IngameScene`에는 새 필드의 별도 저장값이 없음을 대조했다. 현재 Lv.1~5의 계산 속도는 8·10·12·14·16이다.

## 대지 보호막 흡수량 적용

사용자가 타격 전 보호막 유무, 피해를 뺀 후 흡수량, 파괴 연출을 순서대로 읽을 수 있는 코드 구조를 확인하고 적용을 지시했다. [EarthShieldSkill.cs](../../../../Assets/Scripts/Skill/EarthShieldSkill.cs)의 `TryCast`가 최대 흡수량을 계산하고, [Player.cs](../../../../Assets/Scripts/Player/Player.cs)의 `TryGrantShield`가 현재 흡수량과 지속시간을 갱신한다.

`TakeDamage`에서 타격 직전에 보호막이 남아 있으면 해당 타격을 전부 흡수한다. 흡수량이 0 이하가 된 타격에서 기존 파괴 효과를 재생한다. 시간 만료는 `UpdateShieldEffect`에서 기존 `Expire`를 사용한다. 사망·비활성화 시 남은 흡수량도 정리한다.

Unity 재컴파일 후 MCP와 Inspector 화면에서 지속시간 2초, 기본 흡수량 5, 레벨당 증가량 5를 확인했다. Lv.1~5의 시범 흡수량은 5·10·15·20·25다. 기존 보호막과 파괴 효과 프리팹의 참조를 대조했다. Play Mode는 실행하지 않았다. 플레이 확인 범위는 부분 흡수, 흡수량과 같거나 큰 타격으로 파괴될 때의 HP, 파괴 직후 다음 타격, 재발동, 시간 만료다. SHA-256 앞 16자리는 `EarthShieldSkill.cs` `89399BC5F994B321`, `Player.cs` `0FB8BBF2310DA66F`다.

## 물방울 감속 웅덩이 적용

사용자가 기존 파일 네 곳과 신규 `WaterPuddle` 구조를 검토한 뒤 구현을 승인했다. [WaterBall.cs](../../../../Assets/Scripts/Skill/WaterBall.cs)의 `TryCast`가 발사 시 반경을 정한다. [Bullet.cs](../../../../Assets/Scripts/Bullet.cs)는 유효한 적중에서 기존 피해를 처리한 뒤 적중 지점을 콜백으로 전달한다. 일반 공격은 기존 호출을 사용한다.

[WaterPuddle.cs](../../../../Assets/Scripts/Skill/WaterPuddle.cs)는 활성 웅덩이의 위치와 수명을 관리한다. 현재 위치를 덮는 웅덩이 하나를 찾으면 공통 이동 배율을 반환한다. [Enemy.cs](../../../../Assets/Scripts/Enemy/Enemy.cs)는 기본 추적에, [SlimeMotion.cs](../../../../Assets/Scripts/Enemy/SlimeMotion.cs)는 일반 슬라임과 보스의 도약에 이 배율을 곱한 뒤 기존 넉백을 더한다.

시범값은 이동 배율 0.65, 수명 2초, Lv.1 반경 1.2 월드 단위, 레벨당 반경 증가량 0.2다. Lv.1~5 반경은 1.2·1.4·1.6·1.8·2.0이다. [IngameScene](../../../../Assets/Scenes/IngameScene.unity)의 `World/Characters/Player` 아래 `WaterBall`에서 반경을 조정한다. [WaterPuddle.prefab](../../../../Assets/Prefab/Effects/ElementalSkills/WaterPuddle.prefab)에서 수명과 외형을 조정한다. 프리팹은 기존 지면 마스크와 URP 2D Sprite-Unlit 머터리얼을 사용한다.

Unity 재컴파일 후 MCP에서 저장된 `IngameScene`을 다시 열어 프리팹 참조, 반경, 수명, SpriteRenderer 두 개의 자원 연결과 선택적 투사체 콜백을 확인했다. Unity Console에서 C# 컴파일 오류를 확인하지 못했다. Play Mode는 실행하지 않았다. 일반 적·보스의 범위 진입과 이탈, 겹친 웅덩이 중 먼저 사라지는 경우, 바람 장막과 동시에 적용될 때의 넉백을 플레이에서 확인한다. 기준은 `1d09326` 위의 작업 트리이며 SHA-256 앞 16자리는 `WaterBall.cs` `72EE4AD997A471DC`, `Bullet.cs` `FC4D302560B75CBD`, `WaterPuddle.cs` `CC3F0C71262B4DC9`, `SlimeMotion.cs` `EB7C3EE6B4CD7683`, `Enemy.cs` `38CE84550597AA2C`, `IngameScene.unity` `1DBF08328C88E2D5`, `WaterPuddle.prefab` `70E8F6BD8558E93D`다.

**사용자 플레이 확인 · 2026-12-18** — 사용자가 물방울 스킬이 정상 작동한다고 확인했다. 보스, 웅덩이 겹침, 동시 넉백 등 개별 확인 조건은 보고되지 않았다.

## 마력의 함정 적용

[PureTrapSkill.cs](../../../../Assets/Scripts/Skill/PureTrapSkill.cs)의 `TryCast`가 카메라에 보이는 영역에서 함정당 최대 20회 후보를 뽑고 적과 겹치는 위치를 제외한다. [PureTrap.cs](../../../../Assets/Scripts/Skill/PureTrap.cs)의 접촉 판정을 위치 탐색에도 사용한다. 유효한 위치가 부족하면 배치한 개수만 발동한다. 함정 하나는 처음 닿은 적 한 명에게 직접 피해를 주고, 폭발 반경 내 다른 적에게 스킬 피해의 50%를 공통 피해 계산으로 전달한다.

[IngameScene](../../../../Assets/Scenes/IngameScene.unity)의 Player에 [PureTrap 프리팹](../../../../Assets/Prefab/Effects/ElementalSkills/PureTrap.prefab)을 연결했다. 프리팹에서 접촉 반경 0.5, 폭발 반경 0.8, 미발동 수명 2초를 조정한다. [타격용 마법진](../../../../Assets/Prefab/Effects/ElementalSkills/PureTrapImpact.prefab)은 약 0.35초 동안 확대되며 사라지고 0.4초에 정리된다. 대기·타격 효과와 카드·HUD가 보라색 마법진 스프라이트를 사용한다. 카드는 마력의 함정으로 표시하고 기존 스킬 ID는 유지한다. 참조를 교체한 뒤 발자국 전용 프리팹, 애니메이션, 아이콘을 삭제했다.

씬, 프리팹, 스크립트, 스프라이트, 애니메이션의 파일 참조를 대조했다. Unity 가져오기·컴파일·플레이 검증은 실행하지 않았다. 사용자 확인 범위는 적이 있는 위치의 소환 제외, 레벨별 소환 수, 접촉·주변 피해, 미발동 소멸, 마법진 연출과 카드·HUD 표시다.

## 마력의 함정 플레이 후 조정

사용자가 최초 버전을 플레이한 뒤 Lv.1 소환 수를 3개로 늘리고, 레벨당 1개를 추가하도록 요청했다. [PureTrapSkill.cs](../../../../Assets/Scripts/Skill/PureTrapSkill.cs)는 [IngameScene](../../../../Assets/Scenes/IngameScene.unity)의 기본 소환 수에 추가 레벨을 더하고, 적 점유 검사 없이 화면 좌표를 전투 평면으로 투영한다. 이미 접촉 반경 안에 적이 있으면 [PureTrap.cs](../../../../Assets/Scripts/Skill/PureTrap.cs)의 첫 물리 판정에서 발동할 수 있다.

미발동 수명은 2초에서 3초로 늘렸다. [PureTrap.prefab](../../../../Assets/Prefab/Effects/ElementalSkills/PureTrap.prefab)에서 조정한다. 타격 이펙트의 수명은 0.4초다. 새 값은 씬·프리팹과 코드에서 대조했고 조정 후 Unity 플레이는 실행하지 않았다.

**사용자 플레이 확인** — 사용자가 조정 버전을 검증하고 Lv.1~5 소환 수 3·4·5·6·7개, 미발동 수명 3초, 적이 있는 위치에도 소환하는 현재 밸런스를 유지하기로 했다. 개별 테스트 조건이나 피해 측정값은 별도로 보고되지 않았다.

## 연쇄 번개 발동 횟수 적용

[LightningChainSkill.cs](../../../../Assets/Scripts/Skill/LightningChainSkill.cs)의 `TryCast`는 `GetChainCount`에서 시전당 줄 수를 정한다. `TryCastChain`은 매 줄마다 기존 타격 목록을 비우고 플레이어 위치에서 가장 가까운 적을 찾는다. Lv.1~2는 1줄·줄당 최대 2명, Lv.3~4는 2줄·줄당 최대 3명, Lv.5는 3줄·줄당 최대 4명이다. 한 시전 중 서로 다른 줄이 같은 방향으로 나가거나 살아 있는 같은 적을 다시 공격할 수 있다. 기존 타격 연출은 줄별로 재생한다.

레벨별 줄 수, 줄별 타격 목록 초기화, 기존 대상 상한과 쿨다운 연결을 소스에서 확인했다. 씬과 프리팹은 기존 연결을 사용한다. Unity 컴파일과 플레이는 실행하지 않았다. 사용자 플레이에서 레벨별 연쇄 수, 같은 적의 재타격, 경로가 겹칠 때의 연출을 확인한다.

**사용자 플레이 확인** — 사용자가 변경된 연쇄 번개를 플레이에서 검증했고 정상 작동한다고 확인했다. 항목별 결과나 피해 측정값은 별도로 보고되지 않았다.

## 바람 장막 보조 넉백 적용

[WindPulseSkill.cs](../../../../Assets/Scripts/Skill/WindPulseSkill.cs)의 `TryCast`는 직접 넉백에 성공한 일반 적마다 `TryPushEnemyBehind`를 호출한다. 밀리는 방향에서 약 45도 안쪽에 있고 몸체 간격이 0.15 월드 단위 이하인 범위 밖 일반 적 중 가장 가까운 한 명을 고른다. 보조 넉백은 직접 속도의 30%를 같은 지속시간 0.18초 동안 적용한다. 시전당 같은 적에게 한 번만 적용하며 간접 대상은 추가 넉백을 전달하지 않는다.

시범 수치는 `WindPulseSkill`의 Inspector에서 조정한다. 향후 로비 패시브를 연결할 경우 `TryCast`의 반경 계산에 보너스를 적용하면 직접 판정, 보조 대상의 범위 밖 판정, 이펙트에 동일한 반경이 전달된다. 이번 변경에는 로비 카드 연결이 포함되지 않는다.

보조 넉백의 호출 위치와 대상 조건을 소스에서 확인했다. Unity 컴파일과 플레이는 실행하지 않았다. 플레이에서 장막 경계에 적을 앞뒤로 붙여 앞줄의 이동과 뒤쪽 적의 밀림을 확인한다.
