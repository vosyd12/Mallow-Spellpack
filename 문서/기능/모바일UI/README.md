# 모바일 UI

## 구현 현황

- [x] [타이틀](../../../Assets/Scenes/TitleScene.unity)에 숲 배경·캐릭터·페이지·조명과 PLAY 연출을 연결했다. [TitleMenu](../../../Assets/TitleScripts/TitleMenu.cs)가 로비 전환을 담당한다. 로비 직접 실행과 전투 복귀에는 타이틀 전환이 없다.
- [x] 세로 화면에 플레이어 중심 카메라, 안전 영역, 터치 위치에 나타나는 조이스틱, 레벨업 카드와 하단 스킬 슬롯 5개를 배치했다.
- [x] 조이스틱은 안전 영역 하단 약 34%의 전체 너비에서 터치를 감지한다. 바깥 원판은 264×264, 손잡이는 108×108, 이동 반경은 70.5로 설정했다. 실제 화면과 조작감은 확인 대기 중이다.
- [x] 상단에는 Lv와 경험치 바를 둔다. 기존 보스 등장 게이지·상단 체력바·회중시계를 제거하고 보스 위치와 마지막 5초 카운트다운은 유지했다.
- [x] 슬롯에는 쿨다운과 레벨을 표시한다. [SkillSlotUI](../../../Assets/Scripts/UI/SkillSlotUI.cs)는 최대 레벨을 금색으로 구분한다.
- [x] 플레이어는 생존 중 머리 위 체력바를 계속 표시한다. [HealthBar](../../../Assets/Scripts/UI/HealthBar.cs)의 `_alwaysVisible`은 플레이어만 켜고 적은 피격 시 표시한다. 생명력 흡수와 부활 후 표시는 확인 대기다.
- [x] 피격 시 실제 HP 피해 숫자를 표시한다. [MallowRoundDigits.asset](../../../Assets/UI/TopHUD/DamageFeedback/MallowRoundDigits.asset)의 첫 적용은 사용자가 확인했다. 둥근 획과 숫자 간격, 외곽선 및 표시 크기를 조정한 버전은 플레이 확인 대기 중이다.
- [ ] 골드 HUD와 전투 강화는 일부만 남아 있다. [IngameScene](../../../Assets/Scenes/IngameScene.unity)의 `StatsWindow`는 비활성이고 `StageInfo._goldText`와 `_goldImage`는 미할당이다. [골드 지급](../보상전리품/README.md#구현-현황)과 화면 갱신을 구분한다.
- [x] [IngameSettingsController](../../../Assets/Scripts/UI/IngameSettingsController.cs)가 좌측 상단 톱니 버튼과 Android 뒤로가기·Esc로 설정창을 연다. 전투와 피해 숫자가 멈추고 조이스틱 입력이 해제된다. ‘계속하기’ 또는 뒤로가기로 닫으면 이전 시간 배율과 조이스틱 상태를 복구한다. 카드 선택과 전투 종료 중에는 열리지 않는다. 실제 화면과 입력은 확인 대기다.
- [ ] 스킬창 토글, 구역 번호 중앙 표시, 머리 위 체력바 등장·퇴장 보정이 남았다.

**확인 대기** — [보스 체력바 미할당 처리](문제해결/보스-체력바-미할당-참조-검사.md)의 예외 재발 여부. 카드 선택 화면의 상세 표시는 [레벨업](../레벨업/README.md)에서 관리한다.

## 플레이 피드백

- **적용 후 확인 대기** — 조이스틱이 작고 시작 위치가 제한된다는 의견에 따라 크기와 이동 반경을 1.5배로 늘리고 감지 영역을 왼쪽 끝까지 넓혔다. 실기기에서 하단 좌우와 중앙의 입력을 확인한다. 감지 영역 표시나 화면 전역 입력은 별도 제안이다.
- **로비 복귀 확인 대기** — 전투 설정창에서 ‘로비로 이동’을 누르면 정산 없이 전투가 종료된다는 확인창이 열린다. ‘확인’은 `LobbyScene`으로 이동하고 ‘취소’와 뒤로가기는 일시정지를 유지한 채 설정창으로 돌아간다. 실제 화면과 전환은 확인 대기다.
- **설정 옵션** — 인게임 설정창에 마법책 테두리와 한글 글꼴을 적용했다. [피격 진동](../자동전투/README.md#구현-현황)은 ‘켜짐’과 ‘꺼짐’으로 표시한다. 타이틀 설정창은 기존 상태다.

## 수정 안내

[타이틀 조명](기록/2026-12-22-TITLE-SCENE.md#타이틀-조명)의 전체 색감은 `TitleBloom.asset`, 개별 발광은 `Assets/UI/Title/Lighting/`의 머터리얼과 Animation Clip에서 조정한다.

타이틀 PLAY 전용 [3초 전환](../영구강화/기록/2026-12-22-LAUNCH-TRANSITION.md#페이지-효과)은 `TitleScene/PagePlay`의 `TitleMenu`가 관리한다. 로비 단독 실행에는 진입 효과가 없다.

[장착 카드와 페이지 전환](../영구강화/기록/2026-12-22-LAUNCH-TRANSITION.md)의 장착 슬롯은 카드 목록 패널에서, 전환 속도는 `Assets/UI/Spellbook/`의 Animation Clip과 Timeline에서 조정한다.

[로비와 전투 HUD](기록/2026-12-22-SPELLBOOK-UI.md)의 공통 프레임은 `Assets/UI/Spellbook/`에서, 배치는 각 씬의 RectTransform에서 수정한다.

[타이틀 연출 6종](기록/2026-12-22-TITLE-SCENE.md#타이틀-연출-6종)의 광택과 바람은 `Assets/UI/Title/`의 Shimmer 머터리얼에서, 마법 궤적과 착지는 `TitleIdle.anim`에서 조정한다.

[타이틀 화면](기록/2026-12-22-TITLE-SCENE.md)은 `TitleScene`의 `TitleCanvas/PortraitLayout`에서 배치를 조정한다. Idle과 버튼 클릭 효과는 `Assets/UI/Title/`의 Animation Clip과 Timeline에서 수정한다.

[하단 스킬 레벨](기록/2026-12-22-LEVEL-EXP-HUD.md#스킬-슬롯-레벨)은 `SkillDisplay` 아래 각 슬롯의 `LevelText`에서 기본 글자색을 흰색으로 지정한다. 최대 레벨 색은 `SkillSlotUI._maxLevelColor`, 검정 외곽선은 `LiberationSans SDF - Skill Level.mat`에서 조절한다. 색 변경 후 실제 화면 확인은 남아 있다.

[인게임 글자 스타일](기록/2026-12-22-LEVEL-EXP-HUD.md#인게임-글자-스타일)은 `IngameScene`의 TextMeshProUGUI에서 조정한다. 로비와 머터리얼을 공유한다. 저장값을 확인했고 실제 화면 확인은 남아 있다.

[상단 레벨과 경험치 바](기록/2026-12-22-LEVEL-EXP-HUD.md)는 `TopHUDArea`의 `PlayerInfoArea`와 `ProgressBars`에서 조정한다. [보스 체력바 미할당 처리](기록/2026-12-22-LEVEL-EXP-HUD.md#보스-체력바-미할당-처리) 후 실행과 화면은 확인 대기다.

[SafeAreaLayout](../../../Assets/Scripts/UI/SafeAreaLayout.cs)의 ApplySafeArea가 화면 안전 영역을 반영한다. 기기별 잘림은 부모 RectTransform부터 확인하고, 개별 표시 위치는 하위 앵커와 오프셋에서 조절한다. 보스 남은 시간은 [StageInfo](../../../Assets/Scripts/UI/StageInfo.cs)의 UpdateBossTimer로 전달된다. 제한 시간 자체는 [보스 설정](../보스/README.md)에서 수정한다.

2026-12-18 [가상 조이스틱과 인게임 포인트 표시 후속 항목](../../기록/2026-12-18-PROJECT-ISSUES.md#조작과-전투-hud)

2026-12-16 [보스 방향 표시](../보스/기록/2026-12-16-BOSS-NAVIGATION.md) · 보스가 화면 밖에 있을 때 SafeArea에 80×80 왕관을 표시한다. 실제 기기 확인은 남았다.

2026-12-16 [보스전 HUD와 정산 검증](기록/2026-12-16-BOSS-HUD.md) · 당시에는 StageInfo가 회중시계와 중앙 숫자에 시간을 전달했다. 종료 연출이 끝나면 정산창을 표시한다. 하단 중앙에 정사각형 스킬 슬롯 5개를 배치했다. [확대 후 저장값 대조](../../기록/2026-12-16-WORKFLOW-CHECK.md#슬롯-확인)까지 마쳤고 확대 후 화면은 별도 확인이 필요하다.

2026-12-15 [모바일 피해 숫자 가독성 및 연타 배치](기록/2026-12-15-DAMAGE-FEEDBACK.md#모바일-가독성-보강)를 적용했다.

2026-12-15 [피해 숫자 스타일·HDR 별 입자와 검증 화면](기록/2026-12-15-DAMAGE-FEEDBACK.md) · 일반, 약점, 저항, 치명타 표시를 연결했다.

후속 검토 항목은 [DAMAGE-STYLE-ASSET · 피해 숫자 스타일 공유](기록/2026-12-15-DAMAGE-STYLE-FOLLOW-UP.md)를 참고한다.

## 현행 `IngameScene` 기준 · 2026-12-15

[타격 판정과 실제 HP 손실](../../기록/2026-12-15-COMBAT-STATUS.md#타격에서-표시까지)을 받아 표시한다. 360×640과 540×960에서 연타 분산과 화면 경계 보정을 확인했다. 모바일 실기기와 전체 전투 회귀는 미확인이다.

전투 HUD는 `Screen Space - Overlay`와 `SafeAreaLayout`을 사용한다. 스탯 창의 HP 툴팁은 창 내부의 앵커를 기준으로 배치한다. 현재 스케일러와 지난 Free Aspect·시뮬레이터 확인 범위는 인수인계에 기록했다. [HUD와 Safe Area](../../기록/전투와성장.md#d1129-1-1)

플레이어와 적의 머리 위 체력바는 실제 피격에 잠시 표시된다. 상단의 경험치 바는 둥근 외형을 사용한다. 피해 숫자는 실제 HP 차감을 보여주며, 보호막 차단 때는 표시하지 않는다. 이전 배치에서 타이틀 진입을 포함한 Play Mode의 기본 출력과 540×960 화면을 확인했다. [전투 HUD 작업 기록](기록/구현기록.md#d1203-1)

전투 일시정지 중 피해 숫자가 사라지지 않도록 [DamageNumberVisual](../../../Assets/Scripts/Damage/DamageNumberVisual.cs)에서 게임 시간으로 표시 시간을 계산한다. [초기 기획](기록/구현기록.md#d1208-2)

- 머리 위 표시의 진입점은 플레이어와 적이 공통으로 호출하는 `ShowDamage()`다. 공용 프리팹은 플레이어와 기본 슬라임 3종이 사용하며 속성·보스 프리팹에 상속된다. [HealthBar.cs](../../../Assets/Scripts/UI/HealthBar.cs) · [HealthBar.prefab](../../../Assets/Prefab/UI/HealthBar.prefab) · [DamageNumberDisplay.cs](../../../Assets/Scripts/Damage/DamageNumberDisplay.cs)
- `PlayerInfo`는 상단의 Lv와 경험치 채움을 갱신하고 `StageInfo`는 중앙 보스 안내와 마지막 5초 카운트다운을 관리한다. [IngameScene.unity](../../../Assets/Scenes/IngameScene.unity) · [StageInfo.cs](../../../Assets/Scripts/UI/StageInfo.cs) · [PlayerInfo.cs](../../../Assets/Scripts/UI/PlayerInfo.cs)

타이틀과 인게임에서 공용 설정창을 사용한다. 사망 정산 패널은 별도 Canvas의 Safe Area 안에 표시된다. [타이틀과 앱 복귀](../../기록/화면과입력.md#d1129-12) · [정산 팝업 연결](../보상전리품/기록/구현기록.md#d1129-1)

## 후속 확인

[스킬창 토글](../../../GAME_DESIGN.md#2026-12-18-인게임-hud-가독성) · [카드 선택 상세 표시](../레벨업/README.md#구현-현황)

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy) · [본편 구현 경위](기록/구현기록.md)
