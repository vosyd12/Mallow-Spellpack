# 2026-12-22 플레이어 도트 파츠와 Walk

사용자가 요청한 `ForestMageParts`의 양팔·양다리·지팡이를 사용했다. 폴더의 파츠 원본과 같은 캐릭터를 사용한 `MallowForestMageRef.png`에서 ComfyUI로 몸체를 분리했다. 44×44 픽셀 캔버스, Point 필터, PPU 16을 사용하며 지팡이 원본 PNG는 그대로 복사했다.

- [PlayerVisual.prefab](../../../../Assets/Prefab/Player/PlayerVisual.prefab)의 `Motion/ForestMage/Body` 아래에 두 다리와 `ArmPivot`을 연결했다. `ForestMageWalk.anim`은 0.8초 주기로 짧은 다리 위치를 서로 교차시키고 팔을 한 픽셀씩 위아래로 움직인다. 이 계층의 각 파츠는 일반 SpriteRenderer를 사용한다.
- [PlayerMotion.cs](../../../../Assets/Scripts/Player/PlayerMotion.cs)의 `ApplyForestFacing`은 캐릭터의 방향을 반전하고 `Arm_ScreenLeft` 또는 `Arm_ScreenRight`를 선택한다. 좌향 팔은 이미 반전된 이미지라 렌더러에서 반전 결과를 맞춘다. `ForestMage.controller`에는 새 외형용 이동·공격·피격·사망 클립을 연결했다. 이전 리그와 클립은 애셋에 남아 있다.
- 기존 `FirePos`를 `Body/ArmPivot/Staff`의 지팡이 끝으로 옮기고 `SkillSpark`를 그 아래에 붙였다. 기본 공격과 워터볼의 기존 씬 참조, 공격 발사와 종료 이벤트 시간, 성공한 스킬에서 기존 `StaffSpark.Pulse()`를 호출하는 흐름을 유지했다.
- Unity 6.7 배치 모드에서 스프라이트·프리팹·애니메이션 임포트와 C# 컴파일을 확인했다. 원본 파츠 5장의 해시, Walk 경로, 기존 이벤트 시간과 `FirePos` 참조를 대조했다. 화면 공유 도구가 연결되지 않아 실제 걷기와 번쩍임은 화면에서 확인하지 못했다.

## 지팡이 발광 크기와 밝기

사용자가 도트 외형을 승인했고, 스킬 발광이 작고 흐릿해 보인다고 보고했다. `PlayerVisual.prefab`의 `Motion/ForestMage/Body/ArmPivot/Staff/FirePos/SkillSpark`에서 Transform의 Scale X·Y를 0.072에서 0.1로 올렸다. [StaffSpark.mat](../../../../Assets/Materials/Characters/StaffSpark.mat)의 `Emission intensity`를 2에서 3으로 올렸다.

`StaffSpark` 컴포넌트의 `Brightness` 정점은 발동 후 0.08초에서 0.04초로 당겼다. 중간 키를 0.30초의 0.8에서 0.16초의 0.55로 바꿔 밝은 순간 뒤에 빠르게 잦아들도록 했다. 전체 지속 시간은 0.5초다. 프리팹과 머티리얼의 저장값을 확인했으며, 실제 스킬 발동 화면과 Bloom 범위는 확인 대기다.

후속 요청으로 `SkillSpark`의 Scale X·Y를 0.1에서 0.3으로 올렸다. 저장된 프리팹에서 두 값을 확인했다. 실제 플레이 화면 확인은 남아 있다.

현재 파일의 SHA-256 앞 16자리는 `PlayerVisual.prefab` `4AD814A625B40E8C`, `StaffSpark.mat` `1BEF6941411496C1`이다.
