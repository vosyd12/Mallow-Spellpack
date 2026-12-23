# 장착 카드와 씬 전환

## 메인 장착 표시

패널을 따로 닫지 않는 흐름에서 출전 버튼 위의 표시가 가려져 `EquippedCardDisplay`와 전용 스크립트·발광 클립을 제거했다. 장착 상태 확인과 변경은 카드 목록 패널의 `LobbyCardSlot` 세 칸에서 처리한다.

## 페이지 효과

- `TitleScene`의 PLAY만 `PagePlay`를 시작한다. 0.285초에 [TitleMenu.Play](../../../../Assets/TitleScripts/TitleMenu.cs)가 호출된다. 1.5초에 화면을 덮고 로비를 로드한다. 0.5초 유지 구간에 로딩을 포함하고 마지막 1초에 화면을 드러낸다. 로딩이 길면 총 3초를 넘길 수 있다.
- `PagePlay` 루트는 씬을 넘어 유지되고 연출 종료 시 제거된다. 로비에서 직접 시작하거나 전투에서 복귀할 때는 재생하지 않는다.
- `LobbyScene`의 출전은 `PageDepart`를 0.8초 재생한다.
- 전투 진입 시에만 [SceneTransitionEffect.cs](../../../../Assets/Scripts/UI/SceneTransitionEffect.cs)가 `PageArrival`을 0.42초 재생한다. UI 포인터 입력만 차단하며 전투 시간은 흐른다.
- 페이지와 별빛의 위치·투명도는 `Assets/UI/Spellbook/`의 동명 클립에서 수정한다. 길이를 바꾸면 Timeline의 클립 구간과 PLAY 이동 신호도 확인한다.

[LobbyRunLauncher.cs](../../../../Assets/LobbyScripts/Flow/LobbyRunLauncher.cs)의 `LaunchRun()`은 뽑기 잠금과 중복 출전을 검사한 뒤 `SaveForRun()`으로 출전 능력치를 확정한다.

## 씬 연결

- `_launchTransition`에 출전 전용 PlayableDirector를 연결한다. Play On Awake를 끄고 마지막 프레임이 화면을 덮도록 Timeline을 구성한다.
- `_inputBlocker`에 처음에는 비활성인 전체 화면 UI를 연결한다. 최상단에 배치하고 Image의 Raycast Target을 켠다. Director는 차단 UI 밖의 활성 오브젝트에 둔다.
- `PlayLaunchTransition()`은 입력을 막고 게임 시간 배율과 무관하게 Timeline 길이만큼 기다린다. `LoadIngameScene()`은 로드를 시작하고 기존 초기화 콜백으로 능력치를 전달한다. 로드 시작 실패 시 콜백을 해제하고 입력을 복구한다.

## 확인 범위

에디터 540×960 미리보기에서 출전 버튼 위 슬롯 제거를 확인했다. 저장된 씬에는 카드 목록의 장착 슬롯 세 개와 출전 연결이 남아 있다. Play Mode에서 실제 장착 변경, 연속 터치, 저장 실패, 씬 이동과 입력 복구는 미확인이다.

타이틀 전환은 0.75초 미리보기에서 페이지 겹침을 수정하고 3초 클립과 로비 자동 재생 제거를 확인했다. 표시 슬롯 제거 후 LobbyScene SHA-256 앞 12자는 `1B9B2EF676F3`이다.
