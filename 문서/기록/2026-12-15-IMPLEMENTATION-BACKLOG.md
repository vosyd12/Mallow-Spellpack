# 2026-12-15 미구현 작업과 플레이어 제작 환경

확정 기획이 검토 후보에만 연결되어 남은 작업을 찾기 어려웠다. [추가 기능](../../MILESTONES.md#추가-기능)에 동작별로 나누고, [제안·검토·보류](../../MILESTONES.md#추가개선-후보)는 따로 두었다. 기존 M1~M5의 구현 판정과 개발 순서는 바꾸지 않았다.

## 플레이어 3D 작업 환경

- **사용자 지정:** 플레이어 3D 모델링은 2026-12-15에 이 작업을 요청한 PC에서만 진행한다. 다른 PC나 클라우드에서 모델을 생성·수정하거나 3D용 리깅·모션을 제작하지 않는다. 지정 PC인지 불분명하면 작업을 멈추고 사용자에게 확인한다.
- **식별 참고:** 당시 환경은 Windows, RTX 3080 10GB, 로컬 ComfyUI와 프로젝트 전용 MCP 구성이다. 같은 사양이거나 저장소·설정을 복사한 것만으로 지정 PC가 되지 않는다. 일반 문서·게임 시스템 작업까지 제한하는 규칙은 아니다.
- **현재 상태:** 이전 로컬 SDXL 이미지 생성 확인은 3D 모델이나 리그 완성을 뜻하지 않는다. [플레이어만 3D로 제작하는 안](../../GAME_DESIGN.md#플레이어와-전투-연출)은 검토 중이다. 기존 [PlayerVisual](../../Assets/Prefab/Player/PlayerVisual.prefab)과 [PlayerMotion](../../Assets/Scripts/Player/PlayerMotion.cs)을 기준으로 좌우 방향, 이동 중 상체 공격과 발사 이벤트 연결을 살펴본다. [이전 모션 논의](2026-12-10-INGAME-COMBAT-EXPANSION-REVIEW.md#플레이어-외형리깅모션)

## 전투와 성장

> 아래 표는 12월 15일 작업 시작 전의 비교 기록이다. 구슬 수집과 상성 계산은 이후 구현했다. 현재 동작과 남은 확인 항목은 [전투와 성장 작업 정리](2026-12-15-COMBAT-STATUS.md)를 따른다.

| 영역 | 확인한 기존 동작 | 남은 범위 |
| --- | --- | --- |
| 경험치 | [Enemy](../../Assets/Scripts/Enemy/Enemy.cs)가 처치 시 [Player.GainExperience](../../Assets/Scripts/Player/Player.cs)를 직접 호출 | 지급 시점을 수집 성공으로 옮기고 만료·일시정지·EXP 바·이월을 연결한다. [흡수 반경과 전환 시 처리](2026-12-11-EXPERIENCE-PICKUP.md)는 미정이다. |
| 기존 스킬 | [화염 장판](../../Assets/Scripts/Skill/FireAreaSkill.cs)의 반경, [연쇄 번개](../../Assets/Scripts/Skill/LightningChainSkill.cs)의 대상 수, [흔적](../../Assets/Scripts/Skill/PureTrailMark.cs)의 수명은 개별 설정값이다. [바람 돌풍](../../Assets/Scripts/Skill/WindPulseSkill.cs)은 반경이 성장한다. | 레벨별 변경과 물웅덩이를 연결한다. 돌풍 반경 증가를 바람 장막의 최종 성장안으로 간주하지 않는다. |
| 보호막 | [EarthShieldSkill](../../Assets/Scripts/Skill/EarthShieldSkill.cs)은 지속 시간이 늘고 Player는 유효 시간 내 한 번 피격되면 보호막을 제거한다. | 레벨별 흡수량과 마지막 타격의 초과 피해 차단을 연결한다. |
| 신규 스킬 | 기존 [카드 후보·획득 경로](../../Assets/Scripts/Effects/PlayerSkill.cs)와 개별 스킬을 구분한다. | [신규 6종과 전도 효과](../../MILESTONES.md#스킬-확장과-속성-상성)를 연결한다. 화염 참격의 공격 형태·성장과 슬롯 포화 시 후보 구성은 미정이다. |
| 상성 | [PlayerHitDamage.Resolve](../../Assets/Scripts/Player/PlayerHitDamage.cs)는 공격 측 보너스·치명타를 반영하고 반올림한다. 피격 적의 속성을 입력받지 않는다. | 공격 측 속성 보너스와 대상별 상성을 구분하고 최종값을 절삭한다. |

## 확인 범위

기준은 로컬 HEAD `6e2919a`와 미커밋 작업본이다. SHA-256 앞 16자리: Enemy.cs `6A0521E511C8ACE6`, Player.cs `01A01D277805AD97`, PlayerHitDamage.cs `72791677491DA815`, EarthShieldSkill.cs `5135231E7BF6619F`, PlayerMotion.cs `6AD2B50AF771B588`, PlayerVisual.prefab `A2CB2C6EBEFF8070`.

[사운드](../기능/사운드/README.md)는 제작 대상과 추가 후보를 분리했다. [식생 렌더러](../기능/아트표현/기록/2026-12-14-MEADOW-BALANCE.md)는 1차 빌드 후 측정까지 보류한다. 이번 작업은 문서와 코드의 정적 대조이며 구현·Unity 실행·성능 측정·모델 제작은 하지 않았다.
