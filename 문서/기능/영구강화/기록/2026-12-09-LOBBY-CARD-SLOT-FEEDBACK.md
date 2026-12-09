# 로비 카드 장착과 슬롯 연출

2026-12-09에 카드 목록의 장착·해제 피드백을 확인했다. 빈 슬롯에서 장착 효과가 약하고, 기존 장착 카드를 다른 빈 슬롯으로 옮길 수 없다는 사용자 피드백을 반영했다. [현행 로비 규칙](../../../../GAME_DESIGN.md#2026-12-08-로비-진입과-영구-성장)

- 장착 카드의 드래그 입력은 슬롯 전체에서 받는다. 장착 카드를 빈 슬롯에 놓으면 두 슬롯이 한 번에 갱신된다. 보유 목록에서 찬 슬롯에 놓는 기존 교체와 목록에 다시 놓는 장착 해제는 유지된다. [LobbyCardSlot](../../../../Assets/LobbyScripts/UI/Cards/LobbyCardSlot.cs) · [LobbyProgression](../../../../Assets/LobbyScripts/Progression/LobbyProgression.cs)
- 유효한 슬롯은 붉은 외곽선과 모서리 발광을 표시한다. 놓으면 미리보기가 정리되고 카드 반동과 금빛 슬롯 효과가 재생된다. 잘못 놓은 미리보기는 시작 위치로 돌아간다. [LobbyCardDragHandle](../../../../Assets/LobbyScripts/UI/Cards/LobbyCardDragHandle.cs) · [장착 효과](../../../../Assets/Animations/UI/Lobby/LobbySlotEquipFeedback.anim)
- 레이아웃과 터치 판정을 흔들지 않도록 슬롯 부모가 입력을 받고, 카드 그림과 장식만 움직인다. Screen Space Overlay에서 슬롯 전용 HDR 색과 알파 페더로 빛을 그린다. [LobbySlotGlow](../../../../Assets/Shaders/Effects/LobbySlotGlow.shader)

Unity 6000.5.10f1의 Play Mode에서 슬롯 중앙과 네 가장자리의 드래그 입력, 빈 슬롯 이동, 찬 슬롯으로의 직접 이동 제한, 미리보기 정리, 장착 반동과 발광, 목록으로의 해제를 확인했다. 저장된 씬을 다시 실행해 목록에서 빈 슬롯에 장착하는 경우와 찬 슬롯을 교체하는 경우 모두 즉시 안착하고 같은 성공 효과가 재생되는 것을 재확인했다. 검증에 사용한 슬롯은 이전 상태로 복원했다. 셰이더 오류를 점검했다. 실기기 터치와 전체 해상도 검증은 남아 있다.
