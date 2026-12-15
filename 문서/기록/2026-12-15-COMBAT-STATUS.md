# 2026-12-15 전투와 성장 작업 정리

[현행 기획](../../GAME_DESIGN.md) · [자동전투](../기능/자동전투/README.md) · [모바일 UI](../기능/모바일UI/README.md)

이 기록은 12월 15일 초기 [미구현 목록](2026-12-15-IMPLEMENTATION-BACKLOG.md#전투와-성장) 이후의 변경을 다룬다. 아래 상태는 당시 코드와 에셋, 기존 검증 기록을 기준으로 한다.

## 구현과 확인 범위

| 기능 | 반영한 내용 | 확인한 범위와 남은 작업 |
| --- | --- | --- |
| [경험치 구슬](2026-12-15-EXP-ORB-FEEDBACK.md) | 적 처치 시 생성하고 수집 시 한 번 지급한다. EXP 바와 연결했다. | 사용자가 현재 구슬 연출을 승인했다. Trail 연장, EXP 바의 추가 피드백과 레벨별 요구량 조정은 남았다. |
| [속성·치명타 계산](#타격에서-표시까지) | 공격마다 대상 속성을 비교하고 치명타를 개별 판정한다. 최종 피해는 절삭한다. | 코드와 컴파일을 확인했다. 전체 스킬·대상 조합의 실행 검증은 남았다. |
| [피해 숫자](../기능/모바일UI/기록/2026-12-15-DAMAGE-FEEDBACK.md) | 판정별 색과 외곽선, 상태 문구, 아이콘, HDR 입자, 연타 분산과 화면 경계 보정을 적용했다. | 에디터에서 표시 경로와 풀을 검사했다. 모바일 실기기 성능과 사용자 최종 평가는 미확인이다. |
| 슬라임 피격 | 치명타에 따른 발광·정지·반동 호출과 사망 시 복원 코드를 작성했다. | 반동 전용 컴포넌트의 프리팹 연결과 실제 모션은 확인이 필요하다. |

## 타격에서 표시까지

1. 투사체·장판·연쇄 번개·무속성 흔적은 [PlayerHitDamage.Resolve](../../Assets/Scripts/Player/PlayerHitDamage.cs)에 공격자와 대상을 전달한다. 공격 측 강화와 대상 상성은 별도 단계다. 무속성 스킬은 스킬 보너스와 치명타를 받을 수 있다.
2. 기존 기획의 6속성 순환에서 무속성을 제외했다. [ElementAffinity](../../Assets/Scripts/Effects/ElementAffinity.cs)는 번개에서 불로 이어지는 5속성 순환을 사용한다. [AffinityType](../../Assets/Scripts/Effects/AffinityType.cs)은 일반·약점·저항만 표현한다. [적용 예외와 배율](../../GAME_DESIGN.md#2026-12-10-공격-속성과-적의-상성)을 따른다.
3. [DamageResult](../../Assets/Scripts/UI/DamageResult.cs)는 최종 피해량, 치명타 여부와 상성 결과를 함께 보관하는 읽기 전용 구조체다. [Enemy](../../Assets/Scripts/Enemy/Enemy.cs)가 HP를 차감한 뒤 [HealthBar](../../Assets/Scripts/UI/HealthBar.cs)는 실제 손실량과 판정 정보를 전달한다. 남은 HP가 20이면 계산 피해가 165여도 숫자는 20이다.
4. [DamageNumberDisplay](../../Assets/Scripts/Damage/DamageNumberDisplay.cs)는 치명타를 우선해 스타일 하나만 선택한다. [DamageNumberVisual](../../Assets/Scripts/Damage/DamageNumberVisual.cs)이 표현을 담당한다. 예를 들어 기본 피해 100, 치명타 1.5배, 추가 보너스가 없으면 약점은 165, 저항은 135로 계산하며 둘 다 같은 치명타 연출을 사용한다. 이 수치는 규칙 설명용 예시다.

## 피격 모션과 남은 검증

[SlimeMotion](../../Assets/Scripts/Enemy/SlimeMotion.cs)은 피격 정지를, [SlimeHitMotion](../../Assets/Scripts/Enemy/SlimeHitMotion.cs)은 살아 있는 적의 치명타 반동·압축·회전을 담당한다. 보스는 반동을 줄인다. 사망 시 사망 모션을 우선한다.

정적 검색에서 SlimeHitMotion 스크립트 GUID를 참조하는 씬·프리팹을 찾지 못했다. Enemy의 `_slimeHitMotion`과 전용 자식 `_motionRoot`를 연결하고 기존 애니메이션, 충돌체, 체력바가 영향을 받지 않는지 확인해야 한다. 사망 이벤트 구독만 있고 사망 후 제거하는 컴포넌트가 없는 조합도 점검한다.

피해 숫자 검증은 표시 함수에 결과를 직접 전달했다. 실제 전투에서는 기본 공격·무속성·보스·플레이어 피격의 예외 처리와 마지막 일격, [일시정지 시 표시 시간](../기능/모바일UI/기록/2026-12-08-DAMAGE-NUMBER-PAUSE.md)을 별도로 확인해야 한다.

## 후속 검토

- 초기 검토 이후 [초원 배치와 나무 가림](2026-12-15-MEADOW-EXPANSION.md)을 적용하고 시간 초과 시 Game Over로 결정했다. [보스전과 식생의 남은 작업](2026-12-15-MAP-BOSS-FOLLOW-UP.md)에서 미구현 범위를 확인한다.
- [공유 설정과 의존 관계](2026-12-15-CONFIG-VALIDATION.md)에서 설정 중복, 연결 누락 검사, 풀과 사망 처리 책임을 검토한다. ScriptableObject 전환은 아직 적용하지 않았다.
