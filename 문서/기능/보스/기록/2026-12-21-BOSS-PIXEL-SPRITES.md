# 2026-12-21 왕관 보스 도트 외형과 사망 표정

사용자가 승인한 둥근 눈의 56×48 시안을 ComfyUI에서 몸체·눈·콧수염 파츠로 분리하고 [StageBossSlime.prefab](../../../../Assets/Prefab/Slimes/StageBossSlime.prefab)에 연결했다. 파츠를 원본 좌표로 조립하면 기본 자세가 시안과 픽셀 단위로 일치한다.

- 몸체와 얼굴 파츠에 Point 필터를 적용했다. 몸체의 기존 표시 폭을 기준으로 PPU를 정하고, 눈과 콧수염의 피벗을 기존 렌더러 배치에 맞췄다. 왕관의 금색 픽셀로 만든 마스크를 보스 머티리얼에 연결했다.
- [StageBossPixelDeath.anim](../../../../Assets/Animations/Slime/StageBossPixelDeath.anim)은 기존 대형 사망 모션의 자세와 재생 시간을 사용하며, 사망 상태에서 보스 전용 감긴 눈과 입 스프라이트로 바뀐다. `StageBossPixel.overrideController`의 이동과 공격은 기존 보스가 쓰던 클립을 참조한다.
- 기본 자세 재조립, 사망 눈·입 스프라이트 참조, 왕관 마스크 영역을 파일에서 확인했다. Unity 프리팹 모드에서 기본 외형을 확인했고, 보스 전용 사망 클립은 Animation 목록에서 확인했다. 사망 표정은 ComfyUI 미리보기로 확인했다. 보스전 재생 검증은 대기 중이다.
