# 크기별 착지 후 대기

2026-12-21 · 사용자가 착지 애니메이션을 기존 속도로 유지하면서 큰 슬라임이 다음 도약까지 더 오래 머무는 시안을 승인했다.

- `SlimeMotion.FixedUpdate()`의 `Land → Prepare` 전환에서 `_stateDuration + _postLandingDelay`가 지날 때까지 기다린다. `SlimeLand.anim`은 반복되지 않아 대기 중 마지막 자세가 유지된다. `ChangeState()`의 착지 재생 속도 계산과 `Attack` 상태의 복귀 처리는 기존 경로를 사용한다.
- `SlimeSmall`, `SlimeMedium`, `SlimeLarge` 기본 프리팹의 `SlimeMotion > Post Landing Delay`는 각각 0초, 0.10초, 0.22초다. 기존 `Land Duration`은 각각 0.14초, 0.18초, 0.22초다.
- C# 전환 조건과 프리팹 값, `Land`의 자동 전환 없음 및 클립 반복 해제를 파일에서 확인했다. 실제 자세와 크기별 이동 간격은 Unity 확인 대기다. 파일 지문(SHA-256 앞 16자리)은 `SlimeMotion.cs` `203044CEA22E10D6`, `SlimeSmall.prefab` `BB28510C2ABBB894`, `SlimeMedium.prefab` `3F9CA1BD0F4941FA`, `SlimeLarge.prefab` `9E3807C048D23FFC`다.
