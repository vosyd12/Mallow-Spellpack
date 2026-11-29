# 배낭 시너지 UI의 CanvasRenderer 누락 수정

## 요청과 관찰

2026-11-03 사용자가 배낭을 열 때 발생하는 Console 화면을 제공하고 이 오류를 먼저 수정한 뒤 나머지 기능을 검증하도록 요청했다. 화면에는 `SynergyConnections` 객체에 CanvasRenderer가 없다는 MissingComponentException이 반복됐다. 새 게임 규칙·아이템 수치 변경은 요청하지 않았다.

이 기록은 [세 아이템 구현](2026-11-03-ITEM_SYNERGY_AND_PET_FEEDING.md)의 후속 수정이다. 현행 게임 규칙은 [기획 6절](../../../../GAME_DESIGN.md#6-영구-강화배낭-장비골드-경제)을 유지한다. 마일스톤은 기능 구현 상태만 담당하므로 이번 결함 수정 경위를 추가하지 않았다.

## 확인된 원인과 수정

[PrototypeHud.cs](../../../../Assets/Scripts/Prototype/PrototypeHud.cs)의 배낭 재구성은 RectTransform만 가진 `SynergyConnections`를 만든 뒤 InventorySynergyGraphic을 붙였다. 사용자 정의 Graphic의 필수 CanvasRenderer를 준비하지 않아 Unity가 UI 메시/재질을 전달하는 단계에서 실패했다. 정적 컴파일은 이 런타임 객체 구성을 검사하지 못하므로 앞선 오류 0 결과가 UI 정상 실행의 증거가 아니었다.

- 실제 생성 경로를 `CreateSynergyGraphic`에 모으고 **CanvasRenderer → InventorySynergyGraphic** 순서로 추가한다. Graphic이 활성화되는 시점 전에 출력 컴포넌트를 준비한다.
- [InventorySynergyGraphic.cs](../../../../Assets/Scripts/Prototype/InventorySynergyGraphic.cs)에 `[RequireComponent(typeof(CanvasRenderer))]`를 선언한다. 나중에 다른 경로에서 이 컴포넌트를 추가해도 의존성이 갖춰지도록 한다.
- 기존 위치·크기·마스크·레이캐스트 비활성·연결 계산은 유지한다. 누락 시 예외만 무시하거나 연결선을 끄는 대안은 사용하지 않았다. 표시가 실제로 가능한 객체를 만드는 방식이다.

소스 변경은 위 두 런타임 파일에 한정했다. 펫 동행/먹이·아이템 효과·저장 형식·원본 수치·기존 .meta/GUID는 이번 수정으로 바꾸지 않았다. 작업 중 기존 Unity 자동 가져오기가 Tables.json의 기본 DTO 필드를 보충하고 카탈로그 참조 순서를 정규화했다. 원본 해시·정의된 수치·아이콘 ID/GUID가 일치함을 별도로 확인했으며 이 생성 결과를 되돌리지 않았다. 따라서 이번 오류로 슬라임 전투 기능의 정상/비정상을 판단하지 않는다.

## 실행 확인

환경은 Windows·Unity 6000.5.10f1이다. 프로젝트 Library 아래의 별도 검사 프로젝트에 현재 런타임 코드를 컴파일한 DLL과 필요한 기존 Unity UI/Input System DLL만 복사했다. 기존 게임 프로젝트의 Play·씬·개인 저장에는 접근하지 않았고 MCP·Notion을 사용하지 않았다. 검사 프로젝트에는 패키지를 새로 설치하지 않았다.

검사는 실제 `PrototypeHud.CreateSynergyGraphic`을 호출해 다음 경계를 확인했다.

| 검사 | 결과 |
| --- | --- |
| 실제 생성 함수의 생성 → Show → Rebuild → 제거 | 20회 완료 |
| 각 생성 객체의 CanvasRenderer 존재·레이캐스트 비활성 | 확인 |
| CanvasRenderer.GetMesh의 메시 전달 | 마지막 64정점, 각 회차 0보다 큼 |
| 생성 함수를 거치지 않고 Graphic만 추가 | RequireComponent로 CanvasRenderer 자동 추가 |
| 검사 구간의 Error/Exception/Assert | 0건 |
| 전체 런타임/Editor 정적 컴파일 | 오류 0, 기존 CS0618 경고 10개 |

검사 준비 중 보조 코드의 GetMesh API 호출과 격리 DLL 의존성을 바로잡았다. 이는 검사 환경 준비 문제였으며 게임 코드에 추가 예외 처리나 패키지 변경을 넣지 않았다. 최종 보고서는 검사 완료 조건을 만족했고 Unity 로그에서 종료 정리를 확인했다.

이 결과는 네이티브 CanvasRenderer의 구성·메시 갱신 확인이다. 실제 GameView의 시각적 올바름이나 플레이어 입력 전체를 통과한 결과는 아니다. [코드 지문·원시 결과](2026-11-03-SYNERGY_CANVAS_RENDERER_FIX_EVIDENCE.json)에 이전 지문과 변경 후 소스·검사 코드를 연결한다.

## 다음 확인과 재발 방지

수정 전에 생성된 실행 중 객체에 RequireComponent가 소급 적용되는 것은 아니므로 실제 확인은 Play를 종료한 뒤 다시 시작해 진행한다. 배낭 열기/닫기·페이지/배치 변경 때 같은 오류가 다시 나오지 않는지, 연결선의 위치/마스크/클릭 통과가 맞는지는 후속 확인으로 남긴다. 펫 동행·공격·먹이 소모/성장·촉매 중첩·부적 빈칸·저장 회귀 40개·실기기·성능은 아직 검증하지 않았다.

사용자 정의 UI를 생성할 때 RectTransform뿐 아니라 CanvasRenderer 등 활성화/렌더에 필요한 구성요소를 생성 경로와 클래스 선언에서 명시한다. 컴파일만으로 완료 검증을 대신하지 않고 해당 생성 함수의 실제 객체 구성·첫 메시 갱신·재생성을 확인한다. 이번 국소 수정이 모든 UI·기능의 최종 승인으로 확대되지는 않는다.
