# 2026-12-22 왼쪽 보스 등장 게이지 제거

`IngameScene`의 왼쪽 왕관·10칸 게이지는 부모 Scale이 0으로 저장돼 화면에 보이지 않았다. 사용자는 이 UI를 앞으로 사용하지 않기로 결정했다. [이전 게이지 구현](2026-12-21-BOSS-LEVEL-GAUGE.md) · [현행 보스 규칙](../../../../GAME_DESIGN.md#2026-12-21-연속-사냥과-보스-등장)

[IngameScene.unity](../../../../Assets/Scenes/IngameScene.unity)에서 `SafeArea/BossApproachGauge`와 하위 오브젝트를 제거했다. `BossApproachGaugeLayout` 스크립트와 [StageInfo](../../../../Assets/Scripts/UI/StageInfo.cs)의 등장 게이지 필드·표시 메서드, [Stage](../../../../Assets/Scripts/Stage/Stage.cs)의 진행도 계산 호출을 제거했다. `BossGauge` 체력바, 전투 타이머, 화면 밖 보스 방향 왕관을 사용하며, 카드 선택 후 10레벨 간격으로 보스를 생성한다.

씬에서 제거한 오브젝트와 스크립트의 참조가 남지 않았고, 보스 체력바 필드와 등장 조건은 연결된 상태임을 정적으로 확인했다. Unity 화면과 보스전 실행은 확인 대기다. SHA-256 앞 16자리는 `IngameScene.unity` `1712C1243020DC1A`, `Stage.cs` `BA90128363B78DE7`, `StageInfo.cs` `BCFA3634A901CCAF`다.
