# 영구 강화

## 로비 성장

`LobbyScene`에서 정산 포인트로 직접 스탯을 저장하거나 성장 카드를 뽑는다. 카드 목록에서 최대 세 장을 장착하고 `GAME START`로 미저장 강화와 장착 상태를 저장한 뒤 다음 판에 적용한다. 사망 정산 보상은 남은 포인트에 더해진다.

- [LobbyProgression](../../../Assets/LobbyScripts/Progression/LobbyProgression.cs)에서 포인트·임시 강화·보유 카드·장착을 관리한다.
- [LobbyScene](../../../Assets/Scenes/LobbyScene.unity)에서 창·버튼·슬롯·애니메이션을 편집한다.
- [PlayerHitDamage](../../../Assets/Scripts/Player/PlayerHitDamage.cs)에서 타격 시 스킬과 속성 보너스, 치명타를 적용한다.

로비 우측 상단의 `POINTS` 표시는 [LobbyPointDisplay](../../../Assets/LobbyScripts/UI/LobbyPointDisplay.cs)에서 보유 잔액을 표시한다. [보유 포인트 표시](기록/2026-12-08-LOBBY-POINT-DISPLAY.md) · [초원 거점 시안](기록/2026-12-08-LOBBY-UI-DIRECTION.md#초원-거점-시안)

스탯 강화창에서 입력 전후 수치와 예상 비용을 표시하고, `+`·`−`와 저장 성공 효과를 재생한다. 포인트 차감 표시, 카드 뽑기·장착, 창 배경 효과는 `LOBBY-UI-INTERACTIONS` 검토안에 있다. [스탯 강화창 구현·검증](기록/2026-12-08-LOBBY-STAT-FEEDBACK.md) · [로비 UI 인터랙션 개선안](기록/2026-12-08-LOBBY-UI-INTERACTIONS.md)

[포인트 표시와 로비 콘셉트 변경 기록](기록/2026-12-08-LOBBY-UI-DIRECTION.md) · [Play Mode 실행 확인과 패널 보정](기록/2026-12-08-LOBBY-PLAYABLE-FLOW.md) · [초기 기획과 당시 코드 전환 기록](기록/2026-12-08-LOBBY-STATS-AND-CARDS.md)

### 로비 스크립트 구성

| `Assets/LobbyScripts` 하위 폴더 | 담당 영역 |
| --- | --- |
| `Flow` | 창 전환과 입력 잠금, 출전 시 저장과 다음 씬 연결 |
| `Progression` | 포인트·임시 강화·장착 상태와 성장 카드 정의 |
| `UI` | 스탯 강화창과 로비 공용 포인트 표시 |
| `UI/Cards` | 후보 뽑기, 보유 카드 목록, 드래그 미리보기, 장착 슬롯과 카드 표시 |

스크립트를 이동할 때는 Unity Project 창에서 기존 `.meta`와 GUID를 보존하고 관련 문서의 경로를 함께 갱신한다.

## 이전 프로토타입 기록

2026-11-05 [미리보기 표시 개선](../모바일UI/기록/2026-11-05-INVENTORY_UI_QUALITY.md): 우측 최종 능력치 내용이 고정 높이를 넘는 문제를 동적 높이/독립 스크롤/위치 표시로 수정했다. 강화 선택/구매/환급 수치는 유지한다. 두 해상도에서 글자 영역과 끝까지 스크롤되는 경로를 확인했다.

2026-11-05 [배낭 확장 스탯 연결](../장비배낭/기록/2026-11-05-BUILD_ITEMS_AND_GOBLIN.md): 덤벨은 힘의 파생 정의를 사용하지만 영구 투자/원장을 올리지 않는다. 장비 치명타·최소 공격·지속력·펫 피해·마법 방어는 Player.CalculateStats에 합산돼 기존 강화 미리보기/전투에 연결된다. 영구 공명의 적용 범위는 촉매 한정이며 전체 시너지 확대는 남아 있다.

현재 구현: [창별 세부 강화/캐릭터 초기화·HP 비율·배낭 판매](../../기록/2026-11-04-MENU_RESETS_BACKPACK_AND_SALES.md). 상시 재분배 버튼은 제거했고 스킬 카드/합체는 리셋하지 않는다. 저장 10/내용 2026-11-04.4, 정적 컴파일만 확인했다. 선행 실행 결과는 변경 전 상태다.

최신 실행 확인: [8099 MCP 검증](../../기록/2026-11-04-MCP_LIVE_VALIDATION_RESULTS.md). 격리 Play에서 빌드/드래그 유지·물방울 크기·다중 펫·거절/복원을 확인했다. 슬라임 변형 중첩·펫 착지 겹침을 기록했으며 수정하지 않았다. 아래 이전 미실행/연결 실패는 당시 상태다.

현재 수정: [빌드 중 전투 지속·크기 초기화·다중 펫](../../기록/2026-11-04-LIVE_BUILD_SKILL_SIZE_AND_PETS.md). 빌드 창에는 보스 연출이 간섭하지 않으며 배치 펫 모두 동행한다. 아래 한 마리 동행 설명은 선행 기록이다. 정적 컴파일만 확인했다.

현재 수정 기준: [Ground·10종 강화·재클릭 구매](../../기록/2026-11-04-GROUND_AND_STAT_REVISIONS.md). 저장 형식 8/내용 2026-11-04.2이며 아래 5종/형식 7 설명은 선행 구현이다. 후보는 숙련/지속력/유대와 촉매 한정 공명을 실제 적용했다.

최근 채택된 수정은 [성장·펫·스킬·배낭 요청](../../기록/2026-11-04-GAMEPLAY_UI_REVISION_REQUESTS.md)을 따른다. 이번에는 문서화만 했으며 아래 현재 코드와 구분한다.

갱신일: 2026-11-04. 현재 기준은 [기본 능력치 강화 구현](기록/2026-11-04-ATTRIBUTE_UPGRADE_IMPLEMENTATION.md)과 [파일 지문](기록/2026-11-04-ATTRIBUTE_UPGRADE_EVIDENCE.json)이다.

### 이전 프로토타입 사용 방식

P4 구현 완료. 우측 캐릭터 강화에서 힘·민첩·지능·인내·애정을 선택하면 우측에 장비 포함 현재/다음 최종값과 증가량이 나타난다. 하단 구매에서 비용을 재검사해 한 단계 올린다. 선택만으로 골드/HP/단계는 변하지 않는다. 카드 선택·보스 등장 중 구매를 차단한다.

힘은 물리 범위/방어, 민첩은 기본 공속/치명타, 지능은 마법 범위/방어, 인내는 HP/고정 차감, 애정은 펫 배치 한도다. 비용·증가량·상한·치명타/방어 공식은 [현재 임시값](기록/2026-11-04-ATTRIBUTE_UPGRADE_IMPLEMENTATION.md#현재-임시-수치와-출처)이며 최종 밸런스 승인은 아니다. 기본 애정 1, 동행은 기존 한 마리다. 기존 초과 배치는 보존하고 신규 배치만 제한한다.

기존 공격/HP/방어 투자는 ID/단계/보너스를 보존하되 신규 구매하지 않는다. 개인 저장 payload 7에서 새 5종과 호환 3종을 함께 기록하며 1~6 형식을 이행한다. 물리/마법 범위·타격별 치명타·공속/방어 계산까지 연결했다. 최종 피해 최소 1 유지, 하한 변경은 미정이다.

최소 공격·지속력·유대·공명 후보는 정의/독립 계산만 구현했다. 실제 장비 배정/전투 적용·저주/축복은 아직 없다. 발동 보정은 제외한다. [확인 목록](VALIDATION.md)은 실행하지 않았으며 런타임/Editor 정적 컴파일 오류 0·기존 경고 10개다.

## 코드와 처리 흐름

- [AttributeStats](../../../Assets/Scripts/Prototype/AttributeStats.cs): 범위/치명타 스냅샷·정수 합산/방어·후보 스탯 독립 계산.

- [PermanentProgression](../../../Assets/Scripts/Prototype/PermanentProgression.cs): 정의/단계 조회·비용·구매 가능 조건·투자 보존.
- [MallowPrototype.BuyPermanentUpgrade](../../../Assets/Scripts/Prototype/MallowPrototype.cs): 골드 차감·재계산·구매 HP 처리·저장.
- [PlayerAgent.Recalculate](../../../Assets/Scripts/Prototype/PlayerAgent.cs) · [CharacterState](../../../Assets/Scripts/Prototype/CharacterState.cs): 기본값·영구 투자·배낭 합산과 실제 HP.
- [PrototypeHud](../../../Assets/Scripts/Prototype/PrototypeHud.cs): 캐릭터 강화 창·전후 값·비용 표시.
- [GameDataDtos](../../../Assets/Scripts/Prototype/GameDataDtos.cs) · [PlayerSaveStore](../../../Assets/Scripts/Prototype/PlayerSaveStore.cs): 골드·투자 단계를 같은 저장 묶음으로 기록.

자세한 선택 이유·자료구조·정수 상한은 [구조 설명](ARCHITECTURE.md)을 따른다. 장비 재계산은 회복을 일으키지 않고 기존 탄환의 성능을 소급 갱신하지 않는다.

## 확인과 남은 범위

연결된 저장 경로의 복원 결함을 수정해 투자/장비 모델 복원과 원본 보호를 검사했다. [수정·검증 범위](../저장오프라인/기록/2026-11-01-SAVE_RESTORE_FIX.md). 잦은 동기 기록 비용은 남아 있다. [저장 현재 상태](../저장오프라인/README.md)를 함께 확인한다. 이 결과는 영구 강화 구매·합산·경제 전체를 실행 검사한 것으로 확대하지 않는다.

런타임·Editor 정적 컴파일과 데이터 구조를 확인했다. 게임 실행·구매·저장 복원·경제·실기기 확인과 사용자 최종 승인은 남아 있다. [사용자 확인 목록](VALIDATION.md)과 [프로젝트 상태표](../../기록/MILESTONE_VALIDATION.md)를 따른다.

기존 [설계 제안](기록/2026-10-31-PERMANENT_UPGRADE_DESIGN.md)은 당시 자료다. 현재는 캐릭터 창의 전용 리셋으로 영구 투자 골드를 환급하고 초기화하며 스킬 세부 초기화와 분리한다. 다중 구매·자동 강화는 [C-029](../../../MILESTONES.md#3-추가개선-후보) 후속 제안이다.

## 게임성 참고 대화

[기존 기획·사례 대조](../../기록/2026-11-03-GAMEPLAY_REFERENCE_REVIEW.md)를 따른다. 기본 능력치 누적은 현행 구현이고 다중/자동 구매는 기존 C-029다. 선택형 영구 특성·3개 중 1개 장착은 기존 패시브와의 관계부터 검토할 미채택 예시다. 이번 대화로 새 트리·해금·환급 규칙이나 착수 순서를 확정하지 않았다.

## 연결 기능

[보상전리품](../보상전리품/README.md) · [장비배낭](../장비배낭/README.md) · [레벨업](../레벨업/README.md) · [저장오프라인](../저장오프라인/README.md) · [공통 데이터](../../공통/데이터관리/README.md).
