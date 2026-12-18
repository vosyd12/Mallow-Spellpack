# 2026-12-18 왼쪽 다리 통합 리깅

사용자가 다리 파츠의 분할로 무릎이 겹쳐 보인다고 보고해, 걷기의 왼쪽 허벅지·종아리를 스프라이트 한 장으로 표시하도록 변경했다. 원본 아틀라스에서 두 파츠를 합성해 `MageWalkLegLeftStraight.png`와 `MageWalkLegLeftBent.png`를 만들었다.

[PlayerVisual.prefab](../../../../Assets/Prefab/Player/PlayerVisual.prefab)의 `Motion/MageRig/Pelvis/ThighLeft/WalkLegLeft`는 허벅지 관절을 따라가고, 부츠는 기존 `ThighLeft/CalfLeft/BootLeft`에 연결된다. [PlayerWalk.anim](../../../../Assets/Animations/Player/PlayerWalk.anim)의 0·29·41프레임에서 각각 펴짐·굽힘·펴짐 스프라이트를 사용한다. 같은 클립의 `WalkLegLeft` 회전과 배율이 새 다리의 발목을 기존 부츠 위치에 맞춘다. Idle과 사망 클립은 원래 파츠로 복귀시키고, `PlayerUpperBody.mask`에서는 새 경로의 가중치를 0으로 둔다.

Unity 에디터에서 프리팹과 클립을 저장했다. 재생 확인은 사용자가 진행하며, 자세 교체 시 발목 연결과 발 교차 시 무릎 윤곽이 확인 대상이다. 저장 직후 SHA-256 앞 16자리는 프리팹 `6B3FB33CF5DB87C8`, Walk `016264D4555D4EA1`, Idle `BBF5BF0261E0A95E`, 사망 `2E163A7D1B883ADE`다.

## 기본 자세까지 통합

보정본의 `23_ThighLeft`·`24_CalfLeft`를 기본 자세에 맞춰 [MageLegLeft.png](../../../../Assets/Sprites/Characters/Player/MageLegLeft.png)로 합쳤다. 기본 프리팹·Idle·사망에서 `WalkLegLeft`가 이 스프라이트를 표시한다. 걷기에는 기존 펴짐·굽힘 키를 연결하고, 사망 페이드를 통합 렌더러로 옮겼다. 부츠는 기존 발목 경로를 따른다. 에디터에서 저장된 각 참조와 사망 페이드 키를 확인했다. Play Mode는 실행하지 않았다.
