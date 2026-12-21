# 기본 공격 투사체 발광

2026-12-21 · 사용자가 [Bullet.prefab](../../../../Assets/Prefab/Bullet.prefab)의 X·Y 배율을 0.25로 바꾼 뒤, 기본 공격에 가벼운 파티클과 부드러운 발광을 요청했다.

- `Bullet/AttackGlow`의 Shuriken Particle System이 기본 공격의 기존 `FirePos`에서 투사체와 함께 시작한다. 처음 한 개를 방출하고 이동 거리에 따라 월드 공간에 잔광을 남긴다. 파티클 수명은 0.09~0.13초, 최대 개수는 12개다. 투사체가 사라질 때 자식 파티클도 정리된다.
- `BulletGlow.shader`는 중심에서 바깥으로 갈수록 빛을 부드럽게 감쇠한다. `BulletGlow.mat`의 HDR `Emission`에 인게임 Bloom을 적용해 청록색 후광을 만든다. 프리팹 Inspector의 `AttackGlow`에서 방출량과 수명을 조절한다. 기본 공격의 투사체 배율 0.25, 충돌, 피해, 유도 로직에는 기존 설정을 사용한다.
- 일반 공격의 프리팹 참조, 파티클 구성, 머터리얼과 셰이더 참조를 파일에서 확인했다. 실제 화면의 발사점과 비행 중 잔광은 Unity 확인 대기다. 변경 파일 지문(SHA-256 앞 16자리)은 `Bullet.prefab` `FD9458F14BFB559D`, `BulletGlow.shader` `5BCD036FAD835524`, `BulletGlow.mat` `5B36996854A44B32`다.

## 탄환 본체와 발사 파티클 보강

2026-12-21 · 기본 공격에 발사 파티클을 더하고 탄환 본체 전용 머티리얼을 만들어 발광을 강화해 달라는 요청을 반영했다.

- `BulletMesh`의 `SpriteRenderer`에 `BulletBody.mat`를 연결했다. `BulletBody.shader`는 기존 스프라이트 알파로 탄환 윤곽을 그리고 HDR `Body emission`으로 본체 광량을 조절한다.
- `Bullet/LaunchSparks`는 발사 순간 원형으로 파티클 5개를 한 번 방출한다. 각 입자의 수명은 0.10~0.16초다. `BulletGlow.mat`의 `Emission`을 높여 초기 광점과 비행 중 잔광을 강화했다. 입자의 가장자리는 `BulletGlow.shader`에서 감쇠하고 후광은 인게임 Bloom에서 퍼진다.
- 본체 머티리얼, 발사 파티클과 비행 잔광의 프리팹 연결을 정적으로 확인했다. 근거리 명중과 연속 발사에서 보이는 효과는 Unity 확인 대기다. 파일 지문(SHA-256 앞 16자리)은 `Bullet.prefab` `052A52FE2A2C2865`, `BulletBody.shader` `17F6F7C94EB0E57E`, `BulletBody.mat` `97812538FE834BB3`, `BulletGlow.mat` `4072AF88609FEF38`이다.

## 명중 불꽃 파티클

2026-12-21 · 사용자가 발사 불꽃이 보이지 않는다고 보고했고, 명중 시 불꽃이 터지게 요청했다.

- `Bullet`의 기존 `Hit Effect Prefab`에 [BulletImpactSparks.prefab](../../../../Assets/Prefab/Effects/BulletImpactSparks.prefab)을 연결했다. 유효한 기본 공격 명중에서 Shuriken 파티클 7개가 퍼지고 각 입자는 0.22~0.32초 동안 재생된다. 탄환과 별도로 생성되며 재생이 끝나면 스스로 정리된다. Sorting Order 32에서 적 위로 표시한다. 방향·수명·방출량은 이 프리팹에서 조절한다.
- 기본 공격의 명중 경로, 기존 비행 잔광, 입자 수와 수명, 별도 프리팹의 자동 정리 설정을 확인했다. 실제 명중 화면은 Unity 확인 대기다. 파일 지문(SHA-256 앞 16자리)은 `Bullet.prefab` `7DA8D1BA676D9A78`, `BulletImpactSparks.prefab` `B35DCA4C514683CB`다.

## 경험치 구슬과 기본 공격 구분

2026-12-21 · 사용자가 청록색 기본 공격이 경험치 구슬과 비슷해 구분하기 어렵다고 보고했다. 기본 공격에 연한 주황색 중심과 짧은 주황색 꼬리, 주황색 명중 불꽃을 적용했다.

- `BulletBody.mat`와 `BulletGlow.mat`의 HDR 발광 색, `AttackGlow`와 `BulletImpactSparks`의 `Color over Lifetime`을 주황 계열로 맞췄다. `AttackGlow`의 `Rate over Distance`를 6.5에서 9로 올려 짧은 수명의 입자가 꼬리로 이어지도록 했다.
- 발광 색, 두 파티클의 색 곡선, 꼬리 방출 밀도와 명중 프리팹 참조를 정적으로 확인했다. 경험치 구슬과 함께 나오는 실제 화면의 가독성은 확인 대기다. 파일 지문(SHA-256 앞 16자리)은 `Bullet.prefab` `408924499E99E5E9`, `BulletImpactSparks.prefab` `3EFC798450771560`, `BulletBody.mat` `F82E3AC1F1CBB01A`, `BulletGlow.mat` `44679E3AB9C612D7`이다.
