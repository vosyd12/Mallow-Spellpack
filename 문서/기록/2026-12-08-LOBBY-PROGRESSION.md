# 로비 진입과 영구 성장 기획

2026-12-08에 나눈 대화와 정적 확인 기록이다. 현행 기준은 [게임 기획](../../GAME_DESIGN.md#2026-12-08-로비-진입과-영구-성장)을 따른다.

## 결정과 배경

- 사용자는 사망 정산 후 타이틀 대신 `LobbyScene`으로 이동하고, 닫힌 마법책이 펼쳐지며 로비 화면이 드러나도록 요청했다.
- 사용자는 로비에서 정산으로 얻은 포인트를 스킬 특성·강화와 캐릭터 스탯에 쓰는 방향을 제시했다. 전투 중 레벨업 카드로 한 판의 빌드를 만들고, 판이 끝나면 다음 도전에 남을 성장을 고른다.
- 관통, 피해량 증가, 최대 HP 증가는 각각 특성·강화·스탯을 설명하는 예시다. 구체적인 효과·비용·상한과 책 안의 메뉴 배치·연출 타이밍은 미정이다.
- 사용자는 피격 체력바와 피해 숫자의 현재 상태를 초기형으로 긍정 평가했다. [기존 HUD 구현·검증](../기능/모바일UI/기록/2026-12-03-COMBAT-HEALTH-AND-DAMAGE-HUD.md)

후속 논의에서 책을 덮는 출전 연출과 직접 강화·성장 카드 규칙을 구체화했다. 아래 파일 상태는 최초 확인 당시 기준이다. [후속 성장 규칙과 최신 로컬 상태](../기능/영구강화/기록/2026-12-08-LOBBY-STATS-AND-CARDS.md)

## 당시 연결과 확인 범위

- [`Stage.ShowRunResult()`](../../Assets/Scripts/Stage/Stage.cs)는 정산 점수를 영구 강화 포인트로 환산해 저장한다. [기존 정산 기록](../기능/보상전리품/기록/2026-11-29-RUN-RESULT-SCENE.md)
- [`IngameScene`](../../Assets/Scenes/IngameScene.unity)의 정산 확인 Timeline은 [`ScreenTransition.ReturnToTitle()`](../../Assets/Scripts/Stage/ScreenTransition.cs)을 호출한다. 확인 당시 메서드는 이미 로비를 검사하고 로드하도록 수정돼 있었다. [`LobbyScene`](../../Assets/Scenes/LobbyScene.unity)은 존재하지만 [빌드 씬 목록](../../ProjectSettings/EditorBuildSettings.asset)에 없어 로드 가능 여부 검사에서 전환이 중단된다. 오류 메시지에는 `TitleScene`이 남아 있다.
- 정적 확인 기준 SHA-256 앞 16자리는 `ScreenTransition.cs` `3EF7324FC9B63B5F`, `IngameScene.unity` `2860A6A38323B2AD`, `EditorBuildSettings.asset` `9127931CE8E16D40`이다.
- 이번 대화에서는 기획과 기존 파일 상태를 문서화했다. 로비 진입 마무리, 책 펼침, 강화 구매·다음 판 적용이 남아 있다. Unity Play Mode와 모바일 실행 검증은 진행하지 않았다.
- 공유 전 원격 `main` (`3c3986e`)은 정산 확인 시 `TitleScene`을 로드하며, 위 로비 로드 변경은 로컬 작업 폴더에서 확인한 상태다. 이번 문서 커밋에는 씬과 C#을 포함하지 않는다.
