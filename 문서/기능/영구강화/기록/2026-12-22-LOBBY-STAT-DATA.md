# 2026-12-22 로비 스탯·카드 데이터

사용자가 [Notion 설계](https://app.notion.com/p/438a9adf06de8117a939eae82d7b7920)의 Stats 7종, DrawCard 17종, 아이콘과 한글화를 같은 작업으로 확정했다. 첫 단계로 `PlayerState`, `LobbyProgression`, `LobbyCardDefinition`에서 수치와 저장 구조를 변경했다.

- `PlayerState`에 새 직접 강화와 장착 카드 보너스를 추가했다. `LobbyProgression`은 직접 강화를 계산하고, 출전 시 장착 카드의 레벨별 효과를 더한다. 기존 카드 효과 enum 번호와 카드 ID를 보존했다.
- 저장 버전 0은 처음 로비에 들어갈 때 버전 1로 이전한다. 최대 체력·이동속도 강화 횟수와 보유·장착 카드를 보존한다. 사용자의 결정에 따라 폐지된 스킬 피해·치명타 확률·치명타 피해 직접 강화 횟수는 환급 없이 제거한다.
- 기존 씬의 강화 행 번호를 보존하기 위해 폐지된 번호 2~4를 비워 두고 새 직접 강화에 5~9를 배정했다. 저장 칸은 별도로 7개를 쓴다. `PlayerStatsPanel`은 폐지된 행의 버튼을 비활성화하고 새 7종의 표시 형식을 지원한다.

후속 범위는 `LobbyScene`의 7개 행, 기존 9종 카드 아이콘과 신규 카드 8종 에셋, 실제 인게임 효과, 카드 화면과 씬의 한글 문구다. 저장 인덱스와 호출부는 정적으로 대조했다. Unity 컴파일, 이전 저장 로드와 실제 출전 동작은 확인 대기다.

SHA-256 앞 16자리는 `PlayerState.cs` `56AF1673FEC89B32`, `LobbyProgression.cs` `96A6C14C3DEE66C0`, `LobbyCardDefinition.cs` `348449F024DCD6F4`, `PlayerStatsPanel.cs` `019889E3D09C5623`이다.

## 인게임 직접 강화 적용

사용자가 승인한 초안에 따라 `PlayerAttack`에서 기존 기본 피해에 공격력을 더한다. `Player.TakeDamage`는 회피 성공 시 피격 처리를 끝내고, 회피하지 못한 타격은 보호막을 거친 뒤 방어력을 적용한다. HP 피해는 최소 1이다. 체력 회복은 카드 선택과 전투 중단 시간을 빼고 5초마다 적용한다.

`Enemy.TakeDamage`가 실제 HP 감소량을 반환한다. 기본 공격과 워터볼의 `Bullet`, 화염 장판, 연쇄 번개, 마력의 함정이 이 값을 `Player.ApplyLifeSteal`로 전달한다. 흡수량은 100분의 1 HP 단위로 누적하고 가득 찬 HP에 초과분을 저장하지 않는다.

피격·회복·타격 호출부와 씬의 함수 참조를 정적으로 확인했다. 실제 전투에서 회피와 보호막의 순서, 주기 회복, 마지막 일격과 다중 타격의 흡수량은 확인 대기다. SHA-256 앞 16자리는 `Player.cs` `A6BCB8A26199AF98`, `PlayerAttack.cs` `E3944EF9BC8D43EB`, `Enemy.cs` `5E5B90C684EABE13`, `Bullet.cs` `D884D4D0123A6F0B`, `FireArea.cs` `18874DAEBEB414D8`, `PureTrap.cs` `8CB6FE40ACC515FA`, `LightningChainSkill.cs` `2558615B522F6ACC`다.

## 플레이어 타격 경로 통합

스킬을 추가할 때 흡수 호출이 빠지는 문제를 막기 위해 `Enemy.TakePlayerHit`에서 피해 계산, 실제 HP 차감, 생명력 흡수를 처리한다. `Enemy.TakeDamage`를 `private`으로 바꾸고, `Bullet`, `FireArea`, `PureTrap`, `LightningChainSkill`은 공통 메서드만 호출한다. `PlayerHitDamage.Resolve`는 피해 결과를 계산하고 `Player.ApplyLifeSteal`은 회복분을 누적한다.

네 호출부와 생명력 흡수 호출 한 곳을 정적으로 확인했다. Unity 컴파일과 실제 타격 검증은 확인 대기다. 변경 파일의 SHA-256 앞 16자리는 `Enemy.cs` `7EFD0E06F861CC0F`, `Bullet.cs` `437BA955AF134E85`, `FireArea.cs` `73E0411874D80300`, `PureTrap.cs` `445F6A13D357C2D7`, `LightningChainSkill.cs` `03691AA3469DF2E2`다.

## 정산 점수와 카드 보너스

사용자가 소형·중형·대형 일반 적의 처치 점수를 1·3·5점, 보스는 10점으로 정하고 스테이지 클리어 점수를 폐지하기로 했다. 카드의 적용 시점은 최종 점수를 계산할 때로 확정했다. Notion의 강화당 +2% 제안은 레벨당 +10%p와 Lv.10의 +100%로 대체했다.

장착 카드 보너스는 처치 점수 합계에 한 번 곱한다. 기본 합계가 100점이면 Lv.1 장착 시 110점, Lv.10 장착 시 200점이다. [현행 기획](../../../../GAME_DESIGN.md#2026-11-29-사망-정산과-로비-복귀)

사용자 적용 요청 후 `Stage.ShowRunResult`에서 보너스를 한 번 계산하고 소수점 이하를 절삭한다. 환산은 기존대로 최종 점수 100점당 1포인트, 최소 1포인트다. `IngameScene`과 `Stage.prefab`의 점수를 1·3·5·10으로 맞췄다. 정산 프리팹의 스테이지 점수 행을 제거하고, 총점 아래에 보너스 점수를 표시한다. 구역 진행과 경험치 보너스에 사용하는 클리어 횟수는 유지한다.

`LobbyScene`에 `score-multiplier.asset`을 등록했다. 레벨당 `BonusPerLevel = 0.10`이며, 한글 표시명은 점수 획득량이다. [Lucide 트로피](https://lucide.dev/icons/trophy)를 투명 PNG로 변환해 적용하고 출처와 라이선스를 아이콘 폴더에 포함했다. TMP 기본 글꼴에는 기존 한글 글리프 에셋 두 개를 대체 글꼴로 연결했다.

씬의 카드·아이콘 참조, 적용 수치와 글리프를 파일에서 확인했다. Unity 컴파일과 로비 뽑기·장착·실제 정산 화면은 확인 대기다. 주요 파일의 SHA-256 앞 16자리는 `Stage.cs` `43E7B01EA6F47431`, `RunResultPanel.cs` `A7BE225FDD132B8C`, `LobbyScene.unity` `9B2003F18448BF2C`, `IngameScene.unity` `43B383BDFDF5FDD8`, `RunResultPanel.prefab` `CDEC93D11A3AD2E9`, `score-multiplier.asset` `077ED3264E6D4DF5`다.

## 로비 화면 한글화

사용자 요청으로 `LobbyScene`의 능력치·카드 뽑기·카드 목록·출전 등 고정 문구 22개를 번역했다. `PlayerStatsPanel`, `LobbyCardDrawPanel`, `LobbyCardView`의 비용·포인트 부족·저장·레벨 문구와 현재 카드 10종의 표시명을 한글로 맞췄다. 카드 ID와 저장 데이터에는 영향을 주지 않는다.

[Noto Sans KR](https://github.com/notofonts/noto-cjk/tree/main/Sans/SubsetOTF/KR)을 `LobbyKoreanSDF`의 내장 글꼴로 지정했다. 야영지 제목은 이 글꼴을 사용하고, 다른 로비 문구는 기본 TMP 글꼴의 대체 목록을 사용한다. `Assets/UI/Lobby/NOTO-OFL.txt`에 라이선스를 포함했다.

씬의 22개 문구, 카드 10종, 현재 번역의 한글 글리프 85종이 원본 글꼴에 있는 것을 정적으로 확인했다. Unity에서 글꼴 임포트, 패널의 실제 줄바꿈과 화면 크기별 표시는 확인 대기다. SHA-256 앞 16자리는 `LobbyScene.unity` `240FE884B712B04D`, `LobbyKoreanSDF.asset` `F35D78947A89E2C7`, `NotoSansKR-Regular.otf` `69975A0AC8472717`이다.


## 능력치 패널

`LobbyScene`의 스탯강화Panel에서 `PlayerStatsPanel._rows`를 5행에서 7행으로 변경했다. 최대 체력, 공격력, 방어력, 체력 회복 (5초), 이동속도, 회피 확률, 생명력 흡수 순이다. 버튼은 행 번호 0~6을 전달하고 각 행은 PlayerStat 0, 5, 6, 7, 1, 8, 9에 연결된다. −는 저장 전 추가분만 취소한다.

1080×1920 설계에서 패널 내부 높이 552 중 524를 사용해 스크롤을 생략했다. 행 높이는 68, 간격은 8, 버튼은 40×56이다. 기존 패널의 가로·세로 배율 차이를 아이콘에 보정했다. 현재 수치 아래에 변경 전후 비교를 표시한다.

Notion 재인증이 필요해 원안과의 일치는 미확인이다. [Lucide](https://github.com/lucide-icons/lucide/tree/main/icons)의 heart, sword, shield, heart-pulse, footprints, wind, droplet을 순서대로 사용했다. PNG와 라이선스는 Assets/UI/Lobby/StatIcons에 있다.

씬에서 14개 버튼의 행 번호와 값·아이콘 참조를 확인했다. Noto Sans KR 기준 체력 회복 (5초)의 계산 폭은 약 157로 이름 영역 220에 들어간다. Unity 임포트, 실제 화면과 작은 화면에서의 잘림, 터치 및 저장 동작은 미확인이다.

## 성장 카드 17종과 픽셀 아이콘

2026-12-22 사용자가 첨부한 아이콘 시트와 [Notion 제안 수치](https://app.notion.com/p/438a9adf06de8117a939eae82d7b7920)를 신규 7종의 시범값으로 적용했다. 기존 점수 획득량은 +10%를 유지한다. [현행 기획](../../../../GAME_DESIGN.md#2026-12-22-로비-스탯과-성장-카드-확장)

`LobbyScene > Lobby Flow > LobbyProgression._cardDefinitions`에 7종을 추가했다. 기존 카드 ID와 저장 형식은 유지했다. `Assets/UI/Lobby/Cards`의 `BonusPerLevel`에 양수 비율을 저장하고, `LobbyCardInfo.FormatBonus`에서 쿨타임만 음수로 표시한다. 출전 시 `ApplyCard`가 카드 레벨을 곱해 `PlayerState`로 전달한다.

| 카드 | 레벨당 | 적용 위치와 범위 |
| --- | --- | --- |
| 쿨타임 감소 | −2% | SkillBehaviour의 자동 시전 성공 후 대기 시간과 HUD |
| 공격 범위 | +2% | 화염 장판·물웅덩이·바람 장막·함정 폭발 반경과 연쇄 번개의 다음 적 탐색 거리 |
| 지속 시간 | +3% | 장판·웅덩이·보호막·미발동 함정의 유지 시간 |
| 투사체 속도 | +3% | Bullet을 쓰는 기본 공격과 워터볼 |
| 경험치 흡수 범위 | +5% | ExperienceOrb가 추적을 시작하는 거리 |
| 경험치 획득량 | +3% | Player.GainExperience에서 구슬마다 지급하고 0.01 단위 잔여분을 같은 판에 이월 |
| 넉백 위력 | +3% | 바람 장막의 직접·보조 넉백 속도 |

적용 범위는 에이전트가 기존 스킬 구조에 맞춰 정했다. 첫 대상 사거리와 함정을 밟는 조건은 유지했다. 작은 구슬에도 보너스가 누적되도록 잔여분을 보관한다. 기본 경험치 5인 구슬 20개는 카드 Lv.1에서 합계 103이 기대값이다.

PowerShell로 그림마다 외곽을 찾아 연결된 바깥 배경만 제거하고 `Assets/UI/Lobby/PixelIcons`에 저장했다. 능력치 7행의 Image 색상을 파란색에서 흰색으로 바꿔 원색을 유지했다. 기존 PNG는 보존했다. 개별 PNG를 배경 위에 모아 잘림을 확인하고, 저장 파일에서 24개 아이콘의 고유 참조와 카드 17종의 ID·효과·수치를 대조했다.

Unity MCP 연결이 없어 씬 파일에 반영했다. Unity 컴파일, 실제 화면과 장착 후 전투는 미확인이다. 기존 [출전 적용 누락](../../../../BUG_REPORT.md#로비-스탯과-장착-카드의-출전-적용-누락)은 별도 확인 대상이다. 로컬 파일 SHA-256 앞 16자리는 `LobbyScene.unity` D18710312068308D, `LobbyCardDefinition.cs` 67305EF4C769F312, `SkillBehaviour.cs` D6CA27D4B4515F7E, `Player.cs` 09AC77B7A8114974, `ExperienceOrb.cs` 4610F69DA78018D2다.

## 카드 뽑기 상단 마법사 제거

2026-12-22 사용자가 카드 위쪽의 움직임이 거슬린다고 해 `LobbyScene > Card Draw Sequence > CardRoot > Peeking Mage`를 삭제했다. `Assets/Animations/UI/Lobby`의 등장 클립과 획득 클립 3개에서 마법사 전용 곡선을 제거하고 원본 스프라이트는 보존했다.

저장 파일에서 대상 참조가 남지 않았고 카드마다 약 0.304초 동안 가로폭을 세 번 줄였다 펴는 키와 선택·도착·종료 이벤트가 유지된 것을 확인했다. Unity 화면과 재생은 미확인이다. 변경 후 SHA-256 앞 16자리는 `LobbyScene.unity` 1C11F4AF587C9220, `LobbyCardOpening.anim` 141034599CE8153B, `LobbyCardCollect1.anim`부터 번호순으로 362B879A45E2637F, 98CAC75A41C4EF79, E4FC4196F06C95CF다.

## 카드 등장 5회 뒤집기

2026-12-22 사용자 요청에 따라 `LobbyCardOpening.anim`에서 Card1~3의 Visual 가로폭을 줄였다 펴는 횟수를 각각 3회에서 5회로 늘렸다. 기존 선택 시점을 유지하기 위해 카드당 0.304초 안에 5회를 배치했다. 카드 시작 간격은 0.095초다.

저장된 재생용·편집용 곡선 모두 카드당 가로폭이 5번 0이 되고 마지막에 1로 돌아온다. FinishOpening은 0.54초, 클립 종료는 0.56초로 유지했다. SHA-256 앞 16자리는 `468FF80261AE78AA`다. Unity에서의 실제 재생과 체감 속도는 미확인이다.

### 등장 시간 조정

2026-12-22 사용자가 뒤집기가 빠르다고 해 `LobbyCardOpening.anim`의 전체 길이를 0.56초에서 0.7초로 늘렸다. 기존 움직임의 비율을 유지하도록 키와 이벤트 시간을 1.25배, 곡선 기울기를 0.8배로 조정했다. 선택 후 획득 클립은 유지했다.

저장된 재생용·편집용 곡선에서 세 카드 모두 0.38초 동안 5회 뒤집힌다. 시작 간격은 0.11875초이며 마지막 카드는 0.6175초에 펼쳐진다. FinishOpening은 0.675초, 입력 차단 해제는 0.7초다. 변경 후 SHA-256 앞 16자리는 `F9A4F6E48E452018`이다. Unity 재생과 체감 속도는 미확인이다.

## 카드 등장 4회 뒤집기

2026-12-22 사용자 요청으로 `LobbyCardOpening.anim`을 5회·0.7초에서 4회·0.9초로 변경했다. 카드별 가로폭 키를 다시 배치하고 등장 간격, 위치, 빛 효과와 입력 시점은 기존 시간의 9/7배로 조정했다. 획득 클립은 유지했다.

저장된 재생용·편집용 곡선 모두 카드당 약 0.489초 동안 가로폭이 네 번 0이 된 뒤 1로 돌아온다. 시작 간격은 약 0.153초, 마지막 카드가 펼쳐지는 시점은 약 0.794초다. FinishOpening은 약 0.868초, 입력 차단 해제는 0.9초다. SHA-256 앞 16자리는 `61CABC951539D4F9`다. Unity 실제 재생은 미확인이다.

## 로비 글자 가독성

2026-12-22 사용자가 모바일에서 글자가 잘 보이지 않아 Bold, 자간 확대, 외곽선과 그림자 블러를 요청했다. 적용 전 Unity Galaxy S9 시뮬레이터 25%에서 하단 메뉴 글자가 출전 버튼보다 작게 보였다. 글꼴과 크기, 배치, 자동 크기 조절은 유지했다.

- `LobbyScene`의 TextMeshProUGUI 73개와 `LobbyOwnedCard.prefab`의 카드 이름·레벨에 Bold를 적용했다. Character Spacing은 본문·수치 3, 버튼 4, 제목 5로 조정했다. 작은 뽑기 카드 문구는 3을 쓴다.
- [Xbox 접근성 지침 102](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/102)의 배경 대비 원칙을 참고해 밝은 글자에 짙은 남색 외곽선, 어두운 글자에 밝은 외곽선을 사용했다. 외곽선 두께는 본문 0.10, 버튼 0.12, 제목 0.15다. 우하단 그림자에만 Underlay Softness 0.24를 적용했다. 구체적인 값은 에이전트가 선택했다.
- `Assets/UI/Lobby/Style`에서 Lobby Body, Button, Heading, Title, Spend 머터리얼을 조정한다. 야영지 제목은 한글 아틀라스를 쓰고, 포인트 차감은 기존 발광을 유지한다. 보유 포인트는 `LobbyPanel/Points Badge/Lobby Point Display`의 씬 내부 머터리얼을 사용한다. 공용 폰트와 다른 씬은 변경하지 않았다.

Unity MCP가 연결되지 않아 저장 파일을 수정했다. 75개 텍스트의 스타일과 머터리얼·아틀라스 참조를 확인했다. Noto Sans KR 글자 폭에 굵기와 자간을 더한 예상 폭은 카드 뽑기 156/212, 경험치 흡수 범위 154/186이다. 적용 후 Unity 창의 내용이 캡처되지 않아 실제 선명도·줄바꿈과 모바일 기기 표시는 미확인이다. 로컬 SHA-256 앞 16자리는 `LobbyScene.unity` 9070D7ABDA9CD656, `LobbyOwnedCard.prefab` EE0768B540A55281, Lobby Body 9C106B64319EC349, Button C7C79DFC67DB1898, Heading 5188348CBB7DCD37, Title 7B0C404703E7B30F, Spend 5F8AACE055DAB42A다.

### 로비 외곽선과 그림자

폰트 크기와 문구를 유지하고 `Assets/UI/Lobby/Style`의 Body·Button·Heading·Spend, `Assets/UI/Spellbook/LobbyHeading.mat`, `LobbyScene` 내장 Points를 조정했다. Body는 `LobbyOwnedCard.prefab`도 공유한다.

- Outline Width는 0.14~0.19에서 0.4로, Underlay Softness는 0.3에서 0.65로 변경했다. Outline Softness는 0.02, 그림자 불투명도는 80%, 오프셋은 (0.12, −0.55)다.
- 밝은 외곽선이 한글 획을 덮어 Face Dilate를 Body·Heading 0.48, LobbyHeading 0.36, 나머지 0.42로 보정했다. Underlay Dilate는 Body·Heading 0.05, 나머지 0.25다.
- 540×960과 360×800 에디터 카메라에서 능력치 패널, 360×800에서 카드 목록·뽑기를 확인했다. 임시 숫자를 사용했으며 실제 플레이와 비활성 버튼은 미확인이다. LobbyScene SHA-256 앞 12자는 `CB03722E718C`다.

### 글자 강조와 하단 메뉴 확대

2026-12-22 사용자가 로비 글자를 더 강조하고 하단 메뉴 세 개를 키워 달라고 요청했다. 에이전트가 `LobbyScene > LobbyPanel > Menu`의 능력치·카드 목록·카드 뽑기 RectTransform을 212×106에서 272×136으로 키웠다. 중심 좌표는 왼쪽부터 (−310, 106), (0, 106), (310, 106)이다. 글자 크기는 36에서 46으로 높였다. 출전 버튼의 위치와 크기는 유지했다.

글자 75개에 Bold를 유지하고 자간을 3·4·5에서 4·5·6으로 늘렸다. 외곽선이 굵어져도 획이 가늘어 보이지 않도록 Face Dilate를 0.09~0.14로 높였다. Outline Width는 본문 0.14, 버튼과 보유 포인트 0.17, 제목과 차감 수치 0.19다. 그림자 농도와 우하단 이동량을 늘리고 Underlay Softness를 0.24에서 0.30으로 조정했다.

Unity Galaxy S9 시뮬레이터의 편집 화면을 변경 전후 25% 배율에서 비교했다. 하단 세 문구가 한 줄로 표시되고 출전 버튼과 겹치지 않았다. 팝업은 파일에서만 확인했다. 경험치 흡수 범위의 예상 폭은 155/186이다. Play 모드, 실제 터치와 다른 기기는 미확인이다. 로컬 SHA-256 앞 16자리는 `LobbyScene.unity` 39B769BF0909CF68, `LobbyOwnedCard.prefab` 0081D2188E1B71EE, Body 27375CEABE9FB849, Button EB4357F271FD9E95, Heading BE9E16B60F29272D, Title 5CA67C7B4C2E7CF9, Spend DB7BD755C9274843이다.
