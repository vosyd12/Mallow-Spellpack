# 아트표현

2026-12-18 [나무 가림과 덤불 반응 조정](../../기록/2026-12-18-MEADOW-AND-EXP-VISUAL-TUNING.md)

2026-12-18 [플레이어 외형·모션과 식생 후속 항목](../../기록/2026-12-18-PROJECT-ISSUES.md#플레이어-외형과-식생)

## 2026-12-18 마법사 원화 파츠 정리

본편 마법사의 28개 렌더러와 Idle·Walk·Death의 스프라이트 키를 원화 보정본에 연결했다. 원본 슬라이스·피벗과 걷기 타이밍을 기준으로 작업했다. [보정 범위와 파일](기록/2026-12-18-PLAYER-ART-CLEANUP.md)

## 2026-12-18 왼쪽 다리 통합 리깅

`ThighLeft/WalkLegLeft`가 허벅지부터 발목까지 표시하고, 기존 `CalfLeft/BootLeft`가 부츠를 표시한다. 기본 자세·Idle·사망은 `MageLegLeft.png`를 사용하고, 걷는 동안에는 `PlayerWalk.anim`의 펴짐·굽힘 키로 바뀐다. 걷기 작업의 현재 상태는 [버그 기록](../../../BUG_REPORT.md#마법사-walk의-무릎-윤곽과-부츠-방향)을 따른다. [왼쪽 다리 통합 리깅 기록](기록/2026-12-18-PLAYER-LEFT-LEG-WALK.md)

## 2026-12-18 하체 리깅 보정

`PlayerVisual.prefab`의 `Motion/MageRig/Pelvis`에서 양쪽 다리의 그리기 순서를 다리별로 정리하고 `BootRight`의 `Flip X`를 켰다. 좌향과 우향의 하체 합성 결과를 확인했으며, Unity에서 발 교차 시 무릎·발목 연결과 Idle을 다시 볼 예정이다. [변경 값과 정적 확인](기록/2026-12-18-PLAYER-LOWER-RIG.md)

## 2026-12-18 하체 리깅 검토

마법사 A안의 본편 외형과 Idle은 커밋 `8124a64`에 포함됐다. 공통 좌우 반전, 44프레임 Walk, 상체 공격·피격 분리는 작업 폴더에 적용된 미커밋 상태다. 사용자가 Walk를 확인한 결과 두 무릎 파츠가 겹쳐 형태가 흐려지고, 좌향 기준 화면 오른쪽 부츠가 바깥으로 향하는 문제가 남았다. 특정 키 하나로 원인을 좁히지 않고 하체의 기준 자세와 파츠 연결부터 확인한다. [관찰과 재확인 순서](../../../BUG_REPORT.md#마법사-walk의-무릎-윤곽과-부츠-방향)

검토 당시에는 [PlayerVisual.prefab](../../../Assets/Prefab/Player/PlayerVisual.prefab)의 `Motion/MageRig/Pelvis`에서 양쪽 무릎과 부츠의 피벗·가림 순서·기준 방향을 확인 대상으로 잡았다. 이후 보정값은 위 작업 기록을 따른다. 검토 당시 `PlayerVisual.prefab`의 SHA-256 앞 16자리는 `6D408738A6664B49`였다.

## 측면 걸음과 상체 반응

2026-12-17 · [PlayerWalk.anim](../../../Assets/Animations/Player/PlayerWalk.anim)의 발 궤적을 새로 잡았다. 지지발은 같은 높이로 뒤로 움직이고 반대 발은 무릎을 굽혀 앞으로 넘어온다. 44프레임을 60fps로 반복하며, 허벅지 회전 범위는 두 다리 각각 약 69.6°와 69.9°다.

[Player.controller](../../../Assets/Animations/Player/Player.controller)는 Base에서 걷기, Attack에서 상체 공격, Reaction에서 상체 피격을 재생한다. [PlayerMotion](../../../Assets/Scripts/Player/PlayerMotion.cs)은 피격 시 `MovementRate`를 0으로 두어 걷기와 진행 중인 공격을 0.08초간 멈췄다가 재개한다. 이미 공격 중이면 지팡이 자세와 발사 이벤트를 보존한다. 기존 발사 시점은 0.30초다.

Unity Editor에서 클립 곡선과 레이어를 저장하고 파일에서 연결을 확인했다. Play Mode는 사용자 확인 범위다. 로비 출전 뒤 좌우 걷기의 발 접지, 이동 중 공격의 걸음 유지, 피격 직후 잠깐 멈췄다가 걷기를 이어가는지 확인하면 된다. 커밋 `8124a64` 위의 미커밋 변경이며 Walk·Attack·Hit·컨트롤러·PlayerMotion의 SHA-256 앞 16자리는 각각 `C74DBB228A26214C`, `780705CFA662DFB0`, `978380085F53A30C`, `7AD1158B08285CA5`, `15B62B4ABE30B2C1`이다.

## 마법사 공통 반전과 Walk

2026-12-17 · [PlayerMotion.UpdateFacing](../../../Assets/Scripts/Player/PlayerMotion.cs)은 수평 이동 속도에 따라 `Motion/MageRig`의 로컬 X 부호를 갱신한다. `FirePos`가 리그 아래에 있어 함께 반전된다. [PlayerWalk.anim](../../../Assets/Animations/Player/PlayerWalk.anim)은 기존 GUID를 유지한 60fps 40프레임 루프이며 팔·다리의 회전 곡선 8개를 사용한다. Attack·피격·사망의 기존 클립은 별도로 다시 연결하지 않았다.

Unity Editor에서 클립을 저장하고 경로와 루프를 확인했다. Play Mode는 사용자가 먼저 확인하기로 했다. 로비 출전 후 좌우 이동과 정지·수직 이동, 발 교대, 양쪽 방향의 지팡이 손과 투사체 발사 위치를 확인하면 된다. 작업 기준은 `8124a64` 위의 미커밋 변경이며 Walk·PlayerMotion·Player의 SHA-256 앞 16자리는 각각 `1C3F40F390E5A30C`, `E32F42F1FA30DADC`, `9655F2F394C9610C`다.

2026-12-17 [Idle 실행 측정](기록/2026-12-17-PLAYER-IDLE.md#unity-실행-측정) · 로비 출전 시 대기 호흡 재생, 세로 2,960px 기준 목 이동 약 5.05px. IngameScene 직접 재생 시 Animator 속도 0을 관찰했다.

2026-12-17 [본편 대기 호흡](기록/2026-12-17-PLAYER-IDLE.md#본편-대기-호흡) · 3초 주기를 유지하고 목의 이동 폭을 원화 기준 12px로 확대했다. 눈 깜박임과 양갈래 독립 동작은 제외했다.

2026-12-17 [본편 리깅과 표시 크기](기록/2026-12-17-PLAYER-IDLE.md#본편-리깅과-표시-크기) · A안 28개 파츠 연결, 1.8배 크기 사용자 승인.

2026-12-17 [모자와 소매 단차 보정](기록/2026-12-17-PLAYER-IDLE.md#모자와-소매-단차-보정) · [보정 전후](플레이어/IdleSeamReview.png) · 승인된 정지 자세와 피벗 유지

2026-12-17 [관절 회전 연결 보정](기록/2026-12-17-PLAYER-IDLE.md#관절-회전-연결-보정) · [정적 회전 비교](플레이어/IdleJointReview.png) · 관절 16곳 확인. Unity 동작은 미검증이다.

2026-12-17 [신규 마법사 관절과 피벗](기록/2026-12-17-PLAYER-IDLE.md#관절과-피벗) · [배치도](플레이어/IdleJoints.svg) · 신규 아틀라스의 28개 피벗과 부모 좌표 저장.

2026-12-17 [정지 외형 합격](기록/2026-12-17-PLAYER-IDLE.md#원화-직접-분리와-재조립) · 신규 파츠별 Idle 호흡은 검안 전이다.

2026-12-17 [원화 직접 분리](기록/2026-12-17-PLAYER-IDLE.md#원화-직접-분리와-재조립) · [28개 파츠 재조립](플레이어/IdleAssembly.png) · [편집용 레이어](플레이어/IdleLayers.ora) · [다른 PC에서 재개](기록/2026-12-17-PLAYER-HANDOFF.md)

2026-12-16 [신규 마법사 A안 확정](플레이어/PlayerDesignA.png) · [모바일 배율 비교](플레이어/MobileScale.png) · [28개 파츠와 선택 근거](기록/2026-12-16-PLAYER-DESIGN.md). 아래 Walk는 기존 임시 캐릭터에 적용한 작업이다.

2026-12-16 [본편 Walk 몸통 교체](기록/2026-12-16-TORSO-WALK.md) · 기존 팔·다리와 손목 연결을 유지하고 걷는 동안만 몸통 3종을 전환한다. Unity 실행 확인은 남았다.

2026-12-15 [초원 확대](../../기록/2026-12-15-MEADOW-EXPANSION.md) 후 [나무 가림 검증](기록/2026-12-15-TREE-MASK.md)을 사용자 평가와 함께 종료했다. [덤불 중앙 접힘](기록/2026-12-15-THICKET-MOTION.md)을 재현했으며 전용 머터리얼은 제안 단계다. 덤불 가림은 보류 중이다.

> **플레이어 3D 모델링은 2026-12-15에 지정한 PC에서만 진행한다.** 다른 PC에서는 보류한다. [작업 환경과 인계 기준](../../기록/2026-12-15-IMPLEMENTATION-BACKLOG.md#플레이어-3d-작업-환경)

[좌우 전환·걷기·이동 중 공격](../../../MILESTONES.md#플레이어-외형과-모션)은 개선 대상이다. 플레이어 3D 전환은 보류한다. 식생 그림자 통합(`MEADOW-SPRITE-RENDERERS`)은 1차 빌드 이후 성능 확인까지 보류한다.

[이전 초원 배치와 SpriteRenderer 개선안](기록/2026-12-14-MEADOW-BALANCE.md)은 변경 전 기록이다.

2026-12-14 `MEADOW-VIEW-AND-SCENERY` — [식생 움직임 개선 요청](../../기록/2026-12-14-MEADOW-FOLLOW-UP.md)에 따라 자연풍, 이동 흔적, 돌풍 반동을 적용했다. Windows 에디터에서 확인했으며 모바일 성능과 사용자 체감 평가는 남아 있다. [구현과 비교 이미지](기록/2026-12-14-MEADOW-MOTION.md)

[이전 플레이어 외형·리깅·모션 논의](../../기록/2026-12-10-INGAME-COMBAT-EXPANSION-REVIEW.md#플레이어-외형리깅모션)

## 이전 프로토타입 기록

갱신일: 2026-10-30. 코드 기준: [대조 가능한 스냅샷](../../기록/2026-10-30-DOCUMENTATION_BEST_PRACTICE_REVIEW.md#코드-기준과-보존-확인). 미커밋 변경을 포함하며 [대조 방법](../../기록/2026-10-30-DOCUMENTATION_FOLLOWUP.md#코드-기준과-대조-방법)을 따른다. 이번 문서 정리에서 새 실행 검증은 하지 않았다.

캐릭터·슬라임·스킬의 시각 표현과 가독성 관련 문서를 관리한다.

## 현재 상태

2D·쿼터뷰·캐주얼 방향과 프로토타입 임시 표현이 있다. 최종 스타일·제작 범위는 미확정이다.

## 규칙과 구현 범위

[현행 기획](../../../GAME_DESIGN.md#화면과-사운드) · [미확정·보류 사항](../../../GAME_DESIGN.md#미확정보류검토-사항) · [관련 마일스톤](../../../MILESTONES.md#이전-체크리스트)

현재 수치·규칙은 기획서에서 확인한다. 이 문서는 기획 전체를 복제하거나 후속 기능의 구현 순서를 확정하지 않는다.

## 코드와 처리 흐름

- PrototypeVisuals (이전 경로 `Assets/Scripts/Prototype/PrototypeVisuals.cs`)
- SlimeEnemy 시각 표현 (이전 경로 `Assets/Scripts/Prototype/SlimeEnemy.cs`)
- PlayerAgent 시각 표현 (이전 경로 `Assets/Scripts/Prototype/PlayerAgent.cs`)

PrototypeVisuals.Shape·ElementColor를 각 전투 객체가 사용한다. 현행 도형 표현을 최종 아트 채택이나 모든 원안 기술 권장안의 승인으로 해석하지 않는다.

## 연결 기능

[자동전투](../자동전투/README.md) · [보스](../보스/README.md) · [스킬](../스킬/README.md) · [모바일UI](../모바일UI/README.md)

## 미해결·확인 필요

최종 픽셀/일러스트 스타일·채색·윤곽선·타일·애니메이션·이펙트 강도와 옵션은 기획 하단에서 검토한다. 성능 분석을 실제 기기 측정 결과로 쓰지 않는다.

## 검증과 기록

[프로젝트 검증 상태](../../기록/MILESTONE_VALIDATION.md) · [당시 공통 검증 기록](../../기록/2026-10-29-PROTOTYPE_VALIDATION.md)

개별 기능의 새로운 실행 결과나 조치 기록은 실제 작업이 생길 때 추가한다. 이전 날짜의 결과를 현재 전체 코드의 통과로 표시하지 않는다.

## 후속 후보

[C-014](../../../MILESTONES.md#추가개선-후보) · [C-015](../../../MILESTONES.md#추가개선-후보) · [C-016](../../../MILESTONES.md#추가개선-후보)

후보 등록·폴더 생성은 착수 승인이 아니다. 현재 요청의 범위를 넘어 자동으로 다음 기능을 시작하지 않는다.
