# 저장·오프라인

## 수정 안내

[LobbyProgression](../../../Assets/LobbyScripts/Progression/LobbyProgression.cs)은 강화와 카드를 Lobby.Progression 키에 저장한다. [PermanentUpgradePoints](../../../Assets/Scripts/Stage/PermanentUpgradePoints.cs)는 별도 키 PermanentUpgradePoints.Balance로 정산 잔액을 관리한다. 두 값이 분리돼 있으므로 저장 형식을 바꿀 때 기존 키 복원, 정산 후 잔액, 다음 출전 시 스탯을 각각 확인한다. 이전 프로토타입의 오프라인 보상 기록은 현재 지급 근거로 쓰지 않는다.

로비 성장은 [LobbyProgression](../../../Assets/LobbyScripts/Progression/LobbyProgression.cs)의 PlayerPrefs 저장과 [영구 강화](../영구강화/README.md)를 기준으로 확인한다. 아래 저장 형식 번호와 호환성 결과는 이전 프로토타입에 한정한다.

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy)
