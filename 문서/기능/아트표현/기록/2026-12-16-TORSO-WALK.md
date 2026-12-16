# 본편 Walk 몸통 교체

사용자 요청에 따라 기존 결과를 [PlayerWalk](../../../../Assets/Animations/Player/PlayerWalk.anim)에 직접 연결했다. Motion/Torso의 SpriteRenderer만 기본 → 왼쪽 → 기본 → 오른쪽 → 기본 순으로 0.1225, 0.3675, 0.6125, 0.8575초에 바뀐다. 0.98초에 반복된다.

기본은 원본 PlayerPartsAtlas의 torso다. 좌우 PNG는 기존 GUID를 유지해 본편 V3 폴더로 옮겼다. 테스트 프리팹과 본편이 두 장을 공유한다. 기존 변환 곡선, 손목 아래 Staff, 프리팹과 전투 코드는 변경하지 않았다.

미커밋 파일 SHA-256 앞 16자리 기준으로 PlayerWalk.anim은 `7988C11977AF5538`, TorsoLeft.png는 `F384A47DB38D3FBF`, TorsoRight.png는 `9FEA791BA15342D4`다. 정적 참조만 확인했다. Unity에서 이동·정지 전환과 어깨 연결은 미검증이다.
