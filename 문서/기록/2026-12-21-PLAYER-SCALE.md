# 인게임 플레이어 크기 조정

2026-12-21 · 인게임 플레이어를 전체적으로 약 30% 줄이고 충돌 판정 및 공격 발사 위치도 맞춰 달라는 요청을 적용했다.

- [IngameScene.unity](../../Assets/Scenes/IngameScene.unity)의 `Player > Transform > Scale`을 `(0.2, 0.35, 1)`에서 `(0.14, 0.245, 1)`로 낮췄다. 외형과 접지 그림자, 루트의 `BoxCollider2D`가 같은 비율로 줄어든다. 발사점은 `Player/Visual/Motion/MageRig` 아래 지팡이의 `FirePos`다. 스케일을 상속하므로 기본 공격과 물방울이 축소된 지팡이 끝에서 발사된다. 공격 사거리는 별도 전투 수치다.
- 씬의 축별 배율, `BoxCollider2D`의 루트 연결과 `PlayerAttack`·`WaterBall`의 동일한 `FirePos` 참조를 정적으로 확인했다. 실제 좌우 발사 위치와 적·벽 접촉, 화면에서의 크기는 확인 대기다. `IngameScene.unity`의 SHA-256 앞 16자리는 `A34C2C89ADF7098C`다.
