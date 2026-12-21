# 경험치 구슬 Bloom

2026-12-21 · 주황색 기본 공격과 구분되는 경험치 구슬의 전용 머티리얼과 Bloom을 요청받았다.

- `ExperienceOrbVfx/Core`에 연결된 기존 `ExperienceCore.mat`의 HDR `Emission`을 `(0.14, 1.78, 1.21)`에서 `(0.2, 2.05, 1.52)`로 조정하고 `Center`에도 청록빛을 남겼다. `ExperienceEnergy.shader`에 노출한 `Core halo`를 이 머티리얼에서 0.38로 설정했다. 후광은 구슬 가장자리까지 둥글게 감쇠하며, HDR 발광은 인게임 카메라의 기존 Bloom에 반영된다.
- 스포너에서 구슬 본체 머티리얼까지 이어지는 프리팹 참조와 카메라의 HDR·Bloom 설정을 정적으로 확인했다. 구슬이 여러 개 겹칠 때의 밝기와 주황색 탄환과의 구분은 Unity에서 확인 대기다. 파일 지문(SHA-256 앞 16자리)은 `ExperienceCore.mat` `6F2A6D578E52B0A5`, `ExperienceEnergy.shader` `79CCFC4F5CAF3F3B`다.
