# 전투 시인성과 지팡이 발광 1차 적용

2026-12-21 · Unity 6000.7.0f1, local `8124a64` 위 작업분. 접지 그림자, 마법사 명암, 자동 스킬 발광을 적용하고 Windows Editor와 Device Simulator에서 확인했어. [착수 계획](2026-12-20-COMBAT-VISUAL-PLAN.md)

## 접지와 명암

- `IngameScene`의 `Player/GroundShadow/ShadowPulse`를 발밑에 넓게 배치하고 알파를 0.23에서 0.52로 올렸어. `CastShadow`는 화면 오른쪽 아래로 보내고 차가운 색을 썼어. 슬라임 기본 프리팹 3개의 접지 폭과 환경 오브젝트가 쓰는 `CameraGroundShadow`의 그림자 방향도 맞췄어. 슬라임이 점프할 때의 그림자 크기와 투명도는 기존 애니메이션이 계속 제어해.
- 시험용 노말맵과 국소 2D 조명에서는 캐릭터 주변 잔디까지 밝아졌어. 적용본의 `MageVolume.mat`는 `MageShape.asset`의 R·G에 담은 법선 방향과 B에 담은 음영을 사용해 모자·얼굴·로브 등 10개 파츠의 명암을 계산해. 광원은 화면 왼쪽 위 기준이야. `Volume`으로 강도를 조절할 수 있고 기본값은 0.75야. 눈·입과 스킨 다리는 기존 머티리얼을 써. 씬 조명과 원화에 의존하는 환경의 색은 기존 방식대로 표시돼.
- `HitEffectVisual`의 피격 영역과 강도는 새 셰이더에도 전달돼. 재검증에서 새 머티리얼의 렌더러에 강도 0.75가 들어가는 것을 확인했어.

## 수정이 빛나는 조건

- `PlayerSkill.Update`는 기존 여섯 스킬을 모두 검사해. `SkillBehaviour.TryAutoCast` 중 하나라도 성공하면 그 검사에서 `StaffSpark.Pulse`를 한 번 불러. 시전 피해, 대상 조건, 쿨다운은 각 스킬이 기존대로 처리해.
- `PlayerVisual`의 `Motion/MageRig/Pelvis/Torso/UpperArmLeft/ForearmLeft/HandLeft/Staff/SkillSpark`에서 위치·크기·색과 `StaffSpark`의 Brightness 곡선을 바꿀 수 있어. 곡선은 약 0.08초에 정점을 지나고 0.20초에 끝나. 새 발광이 겹치면 밝기를 1 이하로 유지해.
- `SkillSpark`의 `SortingGroup`에서 Sort At Root를 켜고 Order를 32로 지정했어. 그래서 마법사 위를 지나는 투사체에도 수정 발광이 가려지지 않아. 지팡이의 움직임과 좌우 반전은 그대로 따라가.
- 기본 공격 발사점의 HDR 개선과 마력이 수정에 모이는 연출은 후속 계획에 남아 있어.

## 확인한 결과

- 같은 카메라·자세에서 명암과 발밑 그림자를 비교했어. 초원에서의 발밑 그림자와 수정 위치는 Simulator에서도 확인했어. 전후 확인에는 `Library/vBase.png`, `vVolume.png`, `vSameBase.png`, `vFinal.png`를 사용했어.
- Play Mode 메모리에서 캐릭터를 초기화하고 적을 가까이 배치해, 정상 진입점인 `PlayerSkill.Update`에서 여섯 스킬을 하나씩 실행했어. 각각 성공 시 켜지고 쿨다운 중에는 다시 켜지지 않았어. 미습득·물방울 대상 없음은 발광이 없었고, 세 스킬 동시 성공 시 발광 하나와 최대 알파 1을 확인했어. 0.21초 시점에서 발광이 꺼지는 것도 확인했어.
- 수정은 좌우 방향에서 지팡이를 따라갔고, 저장된 정렬값으로 번개·보호막이 중첩된 Simulator 화면에서 섬광을 확인했어. 재검증 중 새 Console 오류·경고는 0건이었어. 발광과 피격의 모든 애니메이션 조합, 전체 전투 회귀, Android 실기기 프레임 시간과 드로우 콜은 확인 대기야.

주요 파일의 SHA-256 앞 16자리야. 로컬 테스트 캡처는 `Library`에 있어.

| 파일 | 지문 |
| --- | --- |
| PlayerVisual.prefab / IngameScene.unity | `698B01AC16D17CB6` / `AFF42E4A135D33CF` |
| PlayerSkill.cs / StaffSpark.cs | `3126BA6E6E5035DC` / `908EE791B3C9B3A8` |
| MageVolume.shader / StaffSpark.shader | `D20C88DD76944366` / `38D2E833309D4EC3` |
| MageVolume.mat / StaffSpark.mat / MageShape.asset | `9EB3D17CAA5FCC09` / `60CD6B4B123A37D8` / `CE3BFE53B8DF6A2E` |
| SlimeSmall.prefab / SlimeMedium.prefab / SlimeLarge.prefab / CameraGroundShadow.prefab | `7E5098A2E90C5007` / `16535C0C8E44F8D3` / `248040B94F130341` / `E3406F0671C06985` |
