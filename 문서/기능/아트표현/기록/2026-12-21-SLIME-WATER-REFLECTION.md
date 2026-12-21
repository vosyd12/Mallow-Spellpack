# 물 슬라임 반사광 시안

2026-12-21 · 사용자가 슬라임의 몸체에 하이라이트와 바닥 반사광을 추가하고, 착지에 Shuriken으로 짧은 빛을 넣는 시안을 요청했다. 몸체는 소·중·대 중 중형 물 슬라임에서 비교한다.

- `SlimeWaterMedium`의 `Body > SpriteRenderer > Material`에 `SlimeWaterGel.mat`를 연결했다. `SlimeGel.shader`는 스프라이트 영역을 카메라 축에 맞춰 화면 왼쪽 위에 밝은 하이라이트, 아래에 옅은 초록 반사광을 그린다. `Highlight strength`는 0.23, `Ground reflection strength`는 0.22다. 몸체 알파와 `HitEffectVisual`의 피격 영역·색·강도를 사용한다.
- `LandingDustWater`에 `SlimeWaterLandingGlow`를 연결했다. 자식 Shuriken의 가로로 낮은 파티클 하나가 물빛 후광을 만들고 0.28초에 사라진다. `SlimeWaterLandingGlow.mat`의 `Emission`에서 밝기를 조절한다. 물 속성 착지 프리팹은 소·중·대가 공유하므로 후광은 물 슬라임 세 크기에 표시한다.
- 스테이지의 중형 물 슬라임 참조, 몸체 스프라이트 치수·피벗, 피격 속성, 착지 자식과 머티리얼 참조를 파일에서 확인했다. 좌우 전환·피격·착지 시 실제 화면은 Unity 확인 대기다. 파일 지문(SHA-256 앞 16자리)은 `SlimeWaterMedium.prefab` `780CB23D8E55DE3C`, `SlimeGel.shader` `601CC9B42F8DE6F2`, `SlimeWaterGel.mat` `A5A8CA8EBB7E732D`, `LandingDustWater.prefab` `54148EACED91BC44`, `SlimeWaterLandingGlow.prefab` `17DE5AFA279D8E32`, `SlimeWaterLandingGlow.mat` `55C86FD1068AC25D`다.
