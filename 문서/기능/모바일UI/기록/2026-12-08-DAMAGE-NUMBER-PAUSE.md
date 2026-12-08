# 전투 일시정지와 피해 숫자 구조 검토

2026-12-08 · 모바일 전투 HUD · 문서화. 현행 규칙은 [게임 기획](../../../../GAME_DESIGN.md#2026-12-08-전투-일시정지와-피격-표시)을 따른다.

## 확정한 동작

사용자는 전투가 일시정지되면 화면의 피격 표시도 함께 멈춰야 한다고 밝혔다. 피해 숫자와 체력바 잔상은 남은 표시 시간을 보존하고 전투가 재개되면 이어서 처리한다. 현재 피해 숫자 시범값 0.65초에서 0.2초가 지난 뒤 멈추면 재개 후 0.45초 뒤 사라지는 동작이다. 레벨업 카드의 선택 입력과 연출은 정지 중에도 동작한다. [기존 HUD 규칙과 검증](2026-12-03-COMBAT-HEALTH-AND-DAMAGE-HUD.md)

## 현재 코드

- [`HealthBar.ShowDamage()`](../../../../Assets/Scripts/UI/HealthBar.cs)는 현재 HP와 잔상을 갱신하고, 피격 전후 HP 차이를 계산해 피해 숫자 표시를 호출한다. 잔상과 체력바를 숨기는 타이머는 `Time.deltaTime`을 사용한다.
- [`DamageNumberDisplay.Show(position, damage)`](../../../../Assets/Scripts/UI/DamageNumberDisplay.cs)는 전달받은 숫자를 표시한다. `WaitForSecondsRealtime`으로 숫자를 삭제하기 때문에 카드 선택으로 [전투 시간이 정지](../../../../Assets/Scripts/Effects/LevelUpCardPanel.cs)해도 표시 시간이 계속 흐른다.
- 정적 확인 기준 SHA-256 앞 16자리는 `DamageNumberDisplay.cs` `67DE271481FA6C24`, `HealthBar.cs` `BE6235F5E95407A3`, `LevelUpCardPanel.cs` `3A980CCAE7A9CDEE`이다.

## 구현 검토안

- 사용자가 제안한 역할 분리에 따라 플레이어·적의 피격 처리에서 실제 HP 차감량을 구하고, 체력바에는 갱신에 필요한 HP를, 피해 숫자에는 위치와 차감량을 넘기는 방향을 논의했다. 예를 들어 HP가 3 남은 대상이 10 피해를 받아 쓰러지면 표시값은 3이다. 마지막 타격의 숫자는 대상이 제거된 뒤에도 남은 표시 시간 동안 유지한다.
- 에이전트는 게임 시간 기준의 `Destroy(label.gameObject, _displayDuration)`을 제안했다. 현재처럼 표시 후 삭제만 필요할 때 코루틴을 제거할 수 있다. 이 구현 방식은 검토안이다.

사용자 요청에 따라 문서로만 정리했다. 코드·씬·구현 체크는 수정하지 않았고 Unity에서 실행하거나 재현하지 않았다.
