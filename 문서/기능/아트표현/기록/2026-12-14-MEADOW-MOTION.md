# 초원 식생 움직임과 가시성 검증

2026-12-14 · Windows Unity 6000.5.10f1 · MCP Play Mode

## 적용 범위

사용자가 [GrassInteraction.cs](../../../../Assets/Scripts/Stage/GrassInteraction.cs)에 추가한 10칸 순환 버퍼를 [MeadowBend.hlsl](../../../../Assets/Shaders/Effects/MeadowBend.hlsl)에서 읽는다. [Shader Graph](../../../../Assets/Shaders/Effects/MeadowVegetation.shadergraph)의 정점 변형만 교체했다. 위치 배열 Z의 기록 시간과 현재 시간을 비교해 0.45초가 지난 흔적을 제외한다. 거리와 경과 시간으로 가장 영향이 큰 흔적을 골라 반동을 계산한다. 단순 합산 시 여러 기록이 한 식생에 몰려 변형이 커질 수 있다. 버퍼 크기를 변경할 때는 양쪽 상수를 맞춘다.

인게임 씬의 반응 반경 1.2, 최대 반응 속도 기준 2.2, 이동 응답 12, 돌풍 연출 0.95초는 시범값이다. 풀·꽃·꽃풀숲·나무 머터리얼의 강도를 개별 조정했다. 나무는 플레이어 근접 이동에 약하게 반응한다. 뿌리 충돌 이벤트나 스킬 피해·넉백은 변경하지 않았다.

## 검증

로비 저장을 피하기 위해 미리보기 능력치로 출전을 초기화했다. 외곽 268그루를 포함해 배경 519개가 생성됐다. 플레이 모드에서 플레이어를 이동시켜 기록이 10개까지 채워진 뒤 첫 칸을 덮어쓰는 동작과 비활성화 시 수량 0을 확인했다. 일반 적을 범위에 둔 뒤 실제 스킬 호출로 반경 2의 돌풍과 종료 후 초기화를 확인했다. 실행 중 콘솔 오류·경고와 셰이더 컴파일 메시지는 없었다.

### 자연풍

직교 크기 8, 540 × 960 화면에서 같은 풀 주변을 약 0.32초 간격으로 9회 잘라낸 연속 장면이다. 잎 끝이 움직이고 밑동은 유지된다.

![자연풍 연속 촬영](2026-12-14-MEADOW-WIND.jpg)

### 이동 흔적

아래 두 비교는 일시정지 상태에서 셰이더 입력을 단계별로 바꾼 확대 렌더링이다. 이동 흔적은 왼쪽부터 자연풍만 적용, 직접 접촉, 접촉 종료 직후, 0.16초, 0.31초, 0.49초 순서다.

![접촉과 복원](2026-12-14-MEADOW-TRAIL.jpg)

### 돌풍

반경 2, 중심에서 1 떨어진 풀에 진행률 0%, 35%, 58%, 81%, 94%, 100%를 적용했다. 바깥으로 휘어진 뒤 반대 방향으로 되튀고 복원된다.

![돌풍 반동](2026-12-14-MEADOW-PULSE.jpg)

모바일 GPU 부하와 실제 전투 중 가독성은 미확인이다. 정점당 최대 10개 기록을 검사한다.

## 검증 대상 SHA-256 앞 16자리

| 파일 | 지문 |
|---|---|
| GrassInteraction.cs | 9FE2CBE317350454 |
| MeadowBend.hlsl | 45C5D05957FC8C6C |
| MeadowVegetation.shadergraph | 945C8FE46698DFD8 |
| IngameScene.unity | D54E3F8AB45AD575 |
| Stage.prefab | 7FA4D47E531FA9F6 |
| MeadowGrass.mat | 3E65CAE0DDDCDBE8 |
| MeadowFlowers.mat | EEAB313CFC59A8BE |
| MeadowFlowerBush.mat | 5706041AE564D7AD |
| MeadowOak.mat | 232C9717A785B092 |
