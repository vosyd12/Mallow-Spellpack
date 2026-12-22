# 2026-12-22 마력의 함정 발광과 접촉 연출

사용자 요청에 따라 최신 접촉 연출까지 [마일스톤](../../../../MILESTONES.md#스킬-확장과-속성-상성)에 구현 완료로 표시했다.

사용자 요청으로 대기 마법진의 스프라이트 지름을 약 1.13에서 2.0 유닛으로 키웠다. [PureTrap.prefab](../../../../Assets/Prefab/Effects/ElementalSkills/PureTrap.prefab)에서 Transform Scale X·Y를 `1.770833`으로 지정했다. `PureTrap.png`의 원본 폭 192px과 PPU 170을 기준으로 계산했다.

[PureTrapImpact.prefab](../../../../Assets/Prefab/Effects/ElementalSkills/PureTrapImpact.prefab)은 대기 마법진과 같은 지름으로 시작한다. [PureTrapImpact.anim](../../../../Assets/Prefab/Effects/ElementalSkills/Animations/PureTrapImpact.anim)에서 0.06초에 지름 2.6 유닛까지 키운 뒤 0.35초에 지름 2.8 유닛, 알파 0으로 마무리한다. 프리팹의 접촉 반경 0.5와 폭발 반경 0.8, 0.4초 이펙트 정리 시간은 기존 값이다.

보이는 보라색 픽셀에만 HDR을 더하도록 [PureTrapGlow.shader](../../../../Assets/Shaders/Effects/PureTrapGlow.shader)에서 원본 스프라이트 알파와 SpriteRenderer 알파를 곱한다. 기존 스프라이트의 색을 유지하며, 머티리얼 Inspector의 `HDR intensity`에서 밝기를 조절한다. 비교를 시작할 값으로 대기 머티리얼은 `1.4`, 발동 머티리얼은 `3`을 적용했다. 발동 애니메이션의 알파가 내려가면 발광도 함께 약해진다.

프리팹 참조와 애니메이션 키를 파일에서 확인했다. 실제 전투의 발광·크기와 여러 함정이 동시에 터질 때의 시인성은 확인 대기다. SHA-256 앞 16자리는 `PureTrap.prefab` `528E341D321E4E2E`, `PureTrapImpact.prefab` `13B8B3C3B447E23D`, `PureTrapImpact.anim` `C8D0B7946CA60946`, `PureTrapGlow.shader` `99AF70D804F2F894`, 대기 머티리얼 `ADE360F3FF76F61A`, 발동 머티리얼 `12C84914F39E1053`이다.

## 마법진 후광

사용자 요청으로 보라색 문양 주변에 부드러운 후광을 추가했다. `PureTrapGlow.shader`에서 현재 픽셀과 주변 8개 픽셀의 알파를 가중 평균하고, 기존 문양의 색과 윤곽을 유지하면서 주변 투명 영역에 후광을 더한다. 문양과 후광 모두 `SpriteRenderer` 알파를 따르므로 기존 발동 애니메이션과 함께 사라진다.

`Blur radius (texture pixels)`와 `Glow strength`의 초기값은 [대기 머티리얼](../../../../Assets/Materials/Effects/PureTrapGlow.mat)에서 `3`과 `0.85`, [발동 머티리얼](../../../../Assets/Materials/Effects/PureTrapImpactGlow.mat)에서 `4.5`와 `1.25`로 지정했다. Unity 셰이더 컴파일과 같은 전투 조건의 전후 화면 비교는 확인 대기다. 이 변경의 SHA-256 앞 16자리는 `PureTrapGlow.shader` `A2BCBC85C6E59D73`, 대기 머티리얼 `E4E03217CCF986DB`, 발동 머티리얼 `CD18DA8698CD64AF`다.
