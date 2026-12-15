# 피해 숫자 스타일 공유 검토

`DAMAGE-STYLE-ASSET` · 2026-12-15 · 검토

[DamageNumberDisplay](../../../../Assets/Scripts/Damage/DamageNumberDisplay.cs)가 보유한 일반·약점·저항·치명타 [스타일](../../../../Assets/Scripts/Damage/DamageNumberStyle.cs)을 현재는 유지한다.

맵 오브젝트가 늘어날 때 여러 프리팹이나 씬에서 같은 설정을 중복 관리하는지 확인한다. 공통 설정을 한 곳에서 수정할 필요가 생기면 ScriptableObject 에셋으로 분리하는 방안을 검토한다.

표시 시간 경과, 위치, 풀 반환 상태는 각 피해 숫자에 둔다. 동시 표시 성능은 별도로 측정한다.
