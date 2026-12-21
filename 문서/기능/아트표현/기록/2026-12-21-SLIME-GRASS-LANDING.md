# 슬라임 착지와 풀 반응

2026-12-21 · 슬라임이 지면에 닿는 느낌을 살리기 위해 일반 도약과 공격 착지에서 풀이 바깥쪽으로 눕고 복원되는 반응을 연결했다.

- `SlimeMotion.SpawnLandingDust()`에서 `GrassInteraction.ReportLanding()`에 착지 좌표·크기·공격 여부를 넘긴다. 플레이어 오브젝트의 `GrassInteraction > 슬라임 착지 반응`에서 반경을 소형 0.35, 중형 0.55, 대형 0.80 월드 유닛으로, 복원 시간을 0.3초로 조절할 수 있다. 일반 착지 강도는 0.22, 공격은 0.36이다.
- 착지는 최근 8개까지 저장한다. 복원이 끝나거나 플레이어가 죽거나 부활하면 쌓인 반응을 비운다. `MeadowBend.hlsl`에서 거리와 시간에 따라 휘어짐을 감쇠하고 기존 최대 변형 안에서 바람 등과 합친다. `MeadowVegetation.shadergraph`의 `Landing Bend`는 기본값 0이고, `MeadowGrass.mat`에서 1로 설정했다.
- 일반·공격 착지 호출, 배열 용량, 상태 초기화, Shader Graph 노드 입력과 다섯 식생 머티리얼의 값 연결을 파일에서 확인했다. 소·대형의 같은 위치 착지, 여러 마리 동시 착지, 기존 돌풍과 겹칠 때의 화면은 Unity 확인 대기다.
- 변경 파일 지문(SHA-256 앞 16자리)은 `GrassInteraction.cs` `2432F68C63705FB5`, `SlimeMotion.cs` `9A1414748040853C`, `MeadowBend.hlsl` `EABB35AD6553C29D`, `MeadowVegetation.shadergraph` `EB2CD8D63F435BCD`, `MeadowGrass.mat` `8EFD17F9A611F294`다.

## 착지 반응 시인성 조정

2026-12-21 · 사용자가 전투 화면에서 풀 반응이 전혀 보이지 않는다고 보고했다. `Stage`의 `MeadowGrassClumpA/B`가 `MeadowGrass.mat`를 참조하며, 바닥의 `Grass` 타일맵은 별도인 것을 확인했다.

- `GrassInteraction`과 `MeadowBend.hlsl`에서 착지 개수 전달 형식을 `float`으로 일치시키고 셰이더에서 배열 순회 시 정수로 변환한다. `IngameScene`에 반경 소형 0.65, 중형 0.95, 대형 1.30과 복원 시간 0.5초를 저장했다. 일반·공격 강도는 각각 0.48·0.68이다. 착지점 바로 밑에서도 풀이 아래로 눌리고 주변은 좌우로 젖혀지게 했다.
- 씬의 반경·시간 직렬화 값과 셰이더의 전역 개수 형식을 확인했다. 실제 화면에서의 증상 원인과 새 반응의 시인성은 Unity 확인 대기다. 변경 파일 지문(SHA-256 앞 16자리)은 `GrassInteraction.cs` `C1CA202F4EBC7E1D`, `MeadowBend.hlsl` `F0C77F3A1ADD13D5`, `IngameScene.unity` `B90BB9B7E1C44EFB`다.

## 눌림 자국과 주변 식생

2026-12-21 · 풀 포기가 화면에서 눈에 띄지 않는 곳에서도 착지가 맵과 연결되어 보이도록, 바닥 눌림 자국과 가까운 꽃·덤불의 약한 반응을 추가했다.

- 여섯 `LandingDust` 속성 프리팹에 [SlimeLandingGroundMark](../../../../Assets/Prefab/Effects/SlimeLandingGroundMark.prefab)를 자식으로 연결했다. 기존 타원형 `GroundShadowMask`를 짙은 녹색으로 표시하는 파티클 한 개가 0.42초 동안 퍼졌다가 사라진다. 정렬 순서 `-21`은 바닥 위, 풀 포기와 속성 착지 효과 아래다. 부모의 `Hierarchy` 배율을 따라 크기가 달라진다.
- `MeadowFlowers.mat`의 `Landing Bend`는 0.7, `MeadowFlowerBush.mat`는 0.6, `MeadowThicket.mat`는 0.45로 설정했다. 기존 착지 신호와 재생 경로를 사용한다.
- 여섯 프리팹의 자식 참조, 바닥 스프라이트, 정렬 순서, 수명 및 세 식생 머티리얼의 값을 파일에서 확인했다. 실제 전투 화면은 Unity 확인 대기다. 파일 지문(SHA-256 앞 16자리)은 자국 프리팹 `2FB01D7DC1BFB502`, 꽃 `BBB407BDC1A6EA5A`, 꽃풀숲 `032C431DFD3A8E74`, 덤불 `8FF0BB308B8B546C`다. 속성 프리팹 지문은 흙 `69AD2D7A13B837CC`, 불 `DF61E622493B3DE7`, 번개 `CB6FA36DB1C27068`, 물 `D110DFEF895FDA52`, 바람 `6019426701ABED28`, 무속성 `9F379869C6EB2FC1`이다.
