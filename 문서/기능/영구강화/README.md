# 영구 강화

## 구현 현황

- [x] 창을 여는 동안 [LobbyWindowController](../../../Assets/LobbyScripts/Flow/LobbyWindowController.cs)가 메뉴 전환·출전·창 내부 조작을 막는다. 하단 메뉴는 눌림 연출만 재생한다. 창이 완전히 열리고 뽑기 잠금이 풀리면 선택할 수 있다. 잠금 중 버튼 반응은 플레이 확인 대기 중이다.
- [x] [LobbyScene](../../../Assets/Scenes/LobbyScene.unity)에 체력·이동속도·공격력·방어력·체력 회복·회피·생명력 흡수 7종의 아이콘, 현재 수치와 임시 변경 버튼을 배치했다.
- [x] [LobbyProgression](../../../Assets/LobbyScripts/Progression/LobbyProgression.cs)이 강화 저장과 이전 저장값 이관을 처리한다. 미리보기에서는 직접 강화만 계산한다.
- [x] 강화 저장 성공 시 입자와 빛의 고리, 별빛을 표시한다. 상단 포인트 아이콘의 후광 밝기는 [PointTokenLight.mat](../../../Assets/UI/Lobby/Style/PointTokenLight.mat)의 Intensity에서 조절한다.
- [x] 성장 카드 17종의 뽑기와 중복 성장(최대 Lv.10), 목록에서 최대 3장 장착·교체를 연결했다. 경험치 흡수 범위와 점수 획득량 카드도 포함한다.
- [x] 출전 시 저장한 능력치와 장착 보너스를 합쳐 [LobbyRunLauncher](../../../Assets/LobbyScripts/Flow/LobbyRunLauncher.cs)가 전투 플레이어에 전달한다. 사망 정산 후 남은 포인트에 보상이 더해진다.

**사용자 확인 완료** — 직접 강화, 성장 카드 및 두 효과를 함께 적용한 출전을 확인했다. [기존 적용 누락 보고](문제해결/로비-능력치와-장착-카드-적용-누락-조사.md)

강화 저장과 카드 획득 성공 시 로비 전용 Local Volume을 재생한다. 카메라 연결 후 밝기와 카드 드래그는 재확인 대기다.

## 플레이 피드백

- **조작 개선 요청** — 성장 카드를 넣고 빼기 어렵고 드롭이 기대대로 동작하지 않는다는 제보다. 클릭으로 장착·해제하는 방식과 드래그 선택·드롭 판정 범위 확대를 검토한다. 목록에서 슬롯으로 옮길 때와 반대로 뺄 때를 각각 확인한다.
- **스탯 변경 제안** — 기본 스탯에서 생명력 흡수를 빼고 [별도 스킬](../스킬/README.md#플레이-피드백)로 제공하자는 의견이다. 현재 7종 구성은 유지한다.

## 수정 안내

[장착 카드와 출전 전환](기록/2026-12-22-LAUNCH-TRANSITION.md)은 카드 목록의 `LobbyCardSlot`과 `LobbyRunLauncher`에서 처리한다. 저장 성공 후 `PageDepart`를 재생한다.

[로비 팝업과 출전 버튼](../모바일UI/기록/2026-12-22-SPELLBOOK-UI.md)은 `LobbyScene`에서, 보유 카드 행은 `LobbyOwnedCard.prefab`에서 수정한다. 세 팝업의 글자 확대와 중앙 정렬, 저장 효과와 포인트 후광은 Play Mode 확인 대기 중이다.

[로비 외곽선과 그림자](기록/2026-12-22-LOBBY-STAT-DATA.md#로비-외곽선과-그림자)는 로비 전용 TMP 머터리얼에서 조정한다. 상단 제목은 `LobbyHeading.mat`, 포인트 숫자는 씬 내장 Points를 사용한다.

[LobbyProgression](../../../Assets/LobbyScripts/Progression/LobbyProgression.cs)의 ChangeDraft로 임시 수치를 바꾸고 SaveUpgrades 또는 SaveForRun에서 확정한다. 직접 강화 비용은 UpgradeCost, 뽑기 비용은 DrawCost, 후보 수는 DrawCount다. 후보 수를 늘리면 HasDrawPool이 요구하는 카드 수도 늘어난다. 포인트 차감과 저장을 함께 확인한다.

## 로비 성장

[스탯 저장 시 눈 입자 연출과 조정 기록](기록/구현기록.md#d1210-11)

`LobbyScene`에서 정산 포인트로 직접 스탯을 저장하거나 성장 카드를 뽑는다. 카드 목록에서 최대 세 장을 장착하고 `출전`으로 미저장 강화와 장착 상태를 저장한 뒤 다음 판에 적용한다. 사망 정산 보상은 남은 포인트에 더해진다.

Stats 7종의 저장·미리보기 계산과 전투 적용을 연결했다. 성장 카드 17종의 효과와 한글 표시명을 연결했다. 능력치 7행은 아이콘과 이름, 현재 수치, −·+ 버튼을 한 화면에 표시한다. [저장 이전과 실제 적용 범위](기록/2026-12-22-LOBBY-STAT-DATA.md) · [로비 한글화](기록/2026-12-22-LOBBY-STAT-DATA.md#로비-화면-한글화)

- [LobbyProgression](../../../Assets/LobbyScripts/Progression/LobbyProgression.cs)에서 포인트·임시 강화·보유 카드·장착을 관리한다.
- [LobbyScene](../../../Assets/Scenes/LobbyScene.unity)에서 창·버튼·슬롯·애니메이션을 편집한다.
- 플레이어 타격은 [Enemy.TakePlayerHit](../../../Assets/Scripts/Enemy/Enemy.cs)에서 적용한다. [PlayerHitDamage](../../../Assets/Scripts/Player/PlayerHitDamage.cs)가 스킬·속성 보너스와 치명타를 계산하고, `Enemy`가 실제 HP 차감량을 생명력 흡수에 전달한다.

로비 우측 상단에 보유 포인트와 강화 저장이나 카드 뽑기에 쓴 양을 표시한다. 스탯 강화창은 `+`·`−` 입력 시 짧은 전후 비교와 저장 성공 표시를 보여준다. 창을 열 때는 공용 배경 페이드가 적용된다. [포인트 표시](../../../Assets/LobbyScripts/UI/LobbyPointDisplay.cs) · [스탯 강화창 최초 구현](기록/구현기록.md#d1208-3)

[카드 등장 연출](기록/2026-12-22-LOBBY-STAT-DATA.md#카드-등장-4회-뒤집기)은 총 0.9초이며 카드마다 약 0.489초 동안 네 번 뒤집혀 보인다. 뽑기 카드는 굵은 외곽선과 주변 카드의 어둡기로 선택 대상을 강조한다. 장착 카드는 슬롯 전체에서 집되 아이콘만 움직이며, 유효한 드롭에는 외곽선·반동·발광이 적용된다. 장착 카드를 빈 슬롯으로 옮기거나 찬 슬롯과 맞바꾸는 코드가 연결돼 있다. [장착과 슬롯 연출의 이전 검증](기록/구현기록.md#d1209-7)

2026-12-09에 배경 페이드를 Play 모드로 확인했다. 찬 슬롯 맞교환은 현재 코드에서 확인했으며 실행 재검증이 남아 있다. 신규·중복 획득 표시, 창 닫기와 밝기 복원, 맞교환 대상 두 슬롯의 강조는 후속 후보다. [적용 상태·검증·후속 논의](기록/구현기록.md#d1209-8) · [후속 후보 표](../../../MILESTONES.md#추가개선-후보)

[능력치 7종과 성장 카드 17종](기록/2026-12-22-LOBBY-STAT-DATA.md#성장-카드-17종과-픽셀-아이콘)은 `Assets/UI/Lobby/PixelIcons`의 스프라이트를 쓴다. 카드별 수치는 `Assets/UI/Lobby/Cards`에서 `_info.BonusPerLevel`을 조정한다. 뽑기, 보유 목록, 장착 칸이 같은 카드 정의를 읽는다. [기존 9종 아이콘 기록](기록/구현기록.md#d1210-10) · [점수 획득량 카드](기록/2026-12-22-LOBBY-STAT-DATA.md#정산-점수와-카드-보너스)

[포인트 표시와 로비 콘셉트 변경 기록](기록/구현기록.md#d1208-5) · [Play Mode 실행 확인과 패널 보정](기록/구현기록.md#d1208-1) · [초기 기획과 당시 코드 전환 기록](기록/구현기록.md#d1208-4)

### 로비 스크립트 구성

| `Assets/LobbyScripts` 하위 폴더 | 담당 영역 |
| --- | --- |
| `Flow` | 창 전환과 입력 잠금, 출전 시 저장과 다음 씬 연결 |
| `Progression` | 포인트·임시 강화·장착 상태와 성장 카드 정의 |
| `UI` | 스탯 강화창과 로비 공용 포인트 표시 |
| `UI/Cards` | 후보 뽑기, 보유 카드 목록, 드래그 미리보기, 장착 슬롯과 카드 표시 |

스크립트를 이동할 때는 Unity Project 창에서 기존 `.meta`와 GUID를 보존하고 관련 문서의 경로를 함께 갱신한다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy) · [본편 구현 경위](기록/구현기록.md)
