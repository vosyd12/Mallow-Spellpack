# 2026-12-22 인게임 상단 레벨과 경험치 바

사용자가 상단 왼쪽의 Lv와 오른쪽으로 길게 이어지는 경험치 바만 남기도록 요청했다. 변경 당시 기록이며 현행 기준은 [게임 기획](../../../../GAME_DESIGN.md#2026-12-18-인게임-hud-가독성)이다.

## 배치

`IngameScene > HUDCanvas > SafeArea > TopHUD > TopHUDArea`의 두 영역을 한 줄로 맞췄다. 기존의 레벨 패널과 가운데 고정 폭 게이지를 교체했다. 아래 치수와 색은 에이전트가 선택했다.

- `PlayerInfoArea`는 왼쪽 28, 위 24, 크기 164×72다. `PlayerInfoPanel/LevelText`는 짙은 배경 위에 흰색으로 표시한다. 숫자 자릿수에 따라 폰트 크기가 46에서 32까지 줄어든다.
- `ProgressBars`는 좌우에 고정된 여백 212와 28을 두고 높이 40으로 늘어난다. 두 영역의 중심은 안전 영역 위에서 60만큼 내려온 위치다. 폭 1080 기준 바의 외곽 너비는 840이며 레벨과의 간격은 20이다. `ExpBar` 안쪽의 파란색 채움과 획득 구간 강조는 0.3초에 걸쳐 갱신된다.
- [Xbox 접근성 지침 102](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/102)의 배경 대비 원칙을 참고해 밝은 글자와 채움에 어두운 바탕을 사용했다. 실제 화면의 대비는 측정하지 않았다.

## 변경과 확인

이름, 경험치 숫자, 스테이지 번호, 상단 보스 체력·시간 표시와 비활성 우측 메뉴를 씬에서 삭제했다. 원본 프리팹은 유지했다. `PlayerInfo.SetInfo`는 Lv와 경험치 비율을 갱신한다. `StageInfo`는 상단 표시가 없어도 보스 등장과 중앙 카운트다운 이벤트를 전달하도록 연결된 구성 요소만 갱신한다. 전투 제한 시간, 조이스틱, 하단 슬롯, 카드 선택, 정산은 그대로다.

씬의 내부 참조와 계층, 경험치 채움·강조 연결을 파일에서 확인했다. `TopHUDKoreanSDF` 글리프 기준 Lv. 100의 크기 32 예상 폭은 124로 텍스트 영역 148 안에 들어간다. 열려 있던 Unity 씬은 LobbyScene이고 MCP 연결이 없어 IngameScene 실제 화면과 Unity 컴파일, 레벨업·보스전 동작은 미확인이다. 로컬 SHA-256 앞 16자리는 `IngameScene.unity` 1E812687A9110F41, `PlayerInfo.cs` 3E580793F1A39C46, `StageInfo.cs` 6B0F362CFBC1C894다.

## 보스 체력바 미할당 처리

2026-12-22 [미할당 예외](../../../../BUG_REPORT.md#상단-보스-체력바-제거-후-미할당-예외) 수정 후 `Stage.RefreshStageInfo`가 호출하는 `StageInfo.SetInfo`에서 스테이지 번호·체력바 루트·채움 이미지의 참조를 각각 검사하는 것을 확인했다. 씬은 변경하지 않았다. `StageInfo.cs`의 SHA-256 앞 16자리는 `FB9EF2365A251EBA`다. Unity 실행 검증은 남아 있다.

## 인게임 글자 스타일

2026-12-22 사용자 요청으로 `IngameScene`의 TextMeshProUGUI에 [로비 글자 강조 설정](../../영구강화/기록/2026-12-22-LOBBY-STAT-DATA.md#글자-강조와-하단-메뉴-확대)을 적용했다. `LiberationSans SDF`와 한글 대체 글꼴 `LobbyKoreanSDF`를 사용한다. Bold를 켜고 Character Spacing을 본문·수치 4, 버튼 5, 제목 6으로 맞췄다.

- `PlayerInfoArea/PlayerInfoPanel/LevelText`는 자간을 1에서 4로 늘렸다. 밝은 글자에는 Lobby Button의 남색 외곽선(0.17), 어두운 글자에는 Lobby Body(0.14)와 Heading(0.19)의 밝은 외곽선을 쓴다. 그림자의 Underlay Softness는 0.30이다.
- 씬에 직접 배치한 54개와 설정·정산·보스 안내·카운트다운·게임 종료 프리팹 인스턴스의 25개를 수정했다. 원본 프리팹과 월드 공간 피해 숫자, 글자 크기와 배치는 유지했다.

Unity MCP 연결이 없어 저장된 씬에서 79개의 글꼴과 머터리얼 참조를 확인했다. 글리프 폭에 굵기와 자간을 반영한 `Lv. 100`의 크기 32 예상 폭은 약 130이며 영역 폭은 148이다. 실제 기기의 선명도와 카드·팝업 줄바꿈은 미확인이다. `IngameScene.unity`의 로컬 SHA-256 앞 16자리는 `9E38929D7B78A8A3`이다.

## 스킬 슬롯 레벨

2026-12-22 하단 슬롯 5개에 레벨 표시를 추가했다. `IngameScene > HUDCanvas > SafeArea > SkillDisplay > SkillSlot1~5 > LevelText`에서 위치와 글자를 조절한다. 사용자가 글자를 키워 안쪽으로 옮겨 달라고 요청해 오른쪽 여백을 8에서 18, 아래 여백을 8에서 16으로 늘렸다. 영역은 68×34에서 84×44로, 글자 크기는 28에서 36으로 키웠다. 기존 LiberationSans SDF, Bold, 자간 4와 그림자를 유지했다.

[SkillSlotUI.RefreshLevel](../../../../Assets/Scripts/UI/SkillSlotUI.cs)은 `PlayerSkill.GetLearnedSkill`에서 가져온 스킬의 레벨을 표시한다. 빈 슬롯에서는 숨기고, 중앙 쿨다운과 별개로 유지하도록 슬롯의 마지막 자식으로 배치했다.

사용자 요청으로 기본 글자색을 진한 고동색(#2B1810)에서 흰색(#FFFFFF)으로 바꿨다. `Awake`에서 저장한 `LevelText`의 색을 `Lv1`~`Lv4`에 사용하고, 최대 레벨 `Lv5`에는 기존 `_maxLevelColor`의 금색(#FFD740)을 유지한다. 전용 머터리얼 `Assets/UI/TopHUD/LiberationSans SDF - Skill Level.mat`에서 모든 레벨에 두께 0.3의 검정 외곽선을 유지한다.

저장된 씬에서 슬롯 5개의 색과 머터리얼 참조를 확인했다. 글꼴 기준 예상 폭은 70.1, 줄 높이는 41.4이며 외곽선·그림자를 제외한 중앙 쿨다운 숫자와의 예상 간격은 12.6이다. Unity 실행과 실제 화면에서의 겹침·가독성은 미확인이다. 로컬 SHA-256 앞 16자리는 `IngameScene.unity` 42620F8A9833B27D, `SkillSlotUI.cs` D231240EFFFDECA9, 전용 머터리얼 FA02D2D64F499786, 해당 `.meta` 155A6CCF95B315E1이다.
