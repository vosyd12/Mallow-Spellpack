# 로비 보유 포인트 표시

2026-12-08 작업 기록이다. 로비의 현행 규칙은 [게임 기획](../../../../GAME_DESIGN.md#2026-12-08-로비-진입과-영구-성장)에 있다. [이전 UI 시안](2026-12-08-LOBBY-UI-DIRECTION.md#포인트-표시)에서 보유 포인트 표시를 적용했다.

사용자가 작성한 `LobbyPointDisplay`를 Unity Editor의 `LobbyScene`에 배치했다. `Canvas/LobbyPanel` 아래에 TextMeshPro 표시를 두고 해당 텍스트와 `Lobby Flow`의 `LobbyProgression`을 연결했다. 로비에 진입할 때 `PointBalance`를 읽고, `Changed` 이벤트를 받으면 다시 읽는다.

텍스트는 1080×1920 Canvas 기준 우측 48, 상단 64 여백에 고정했다. 밝은 로비 배경에서 짙은 글자가 읽히도록 색을 정하고 텍스트의 Raycast Target을 껐다. [Xbox 텍스트 표시 지침](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/101) · [Xbox 대비 지침](https://learn.microsoft.com/en-us/xbox/accessibility/xbox-accessibility-guidelines/102)

Unity 6000.5.10f1 Play Mode의 757×869 Game View에서 우측 상단에 `POINTS 0`이 표시되고 현재 잔액 0과 일치하는 것을 확인했다. 확인 당시 콘솔 오류와 경고는 없었다. 강화 저장·카드 뽑기 후의 갱신과 다른 해상도는 이번에 실행하지 않았다.

검증 파일의 SHA-256 앞 16자리는 `LobbyScene.unity`가 `2E0FDE39BDC9A7CAC`, `LobbyPointDisplay.cs`가 `29E65370635AF2FE`다.
