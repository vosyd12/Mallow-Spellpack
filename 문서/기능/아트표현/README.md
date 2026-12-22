# 아트표현

[픽셀 아트 레퍼런스](레퍼런스/픽셀아트/README.md) · 환경과 전투 화면에 참고할 이미지 두 장을 보관한다.

2026-12-22 [플레이어 도트 파츠와 Walk](기록/2026-12-22-FOREST-MAGE-PIXEL-WALK.md) · `PlayerVisual`은 `Motion/ForestMage`의 몸체·다리·방향별 팔·지팡이를 사용한다. 기존 리깅 설명은 이전 외형의 기록이다.

2026-12-21 [일반 슬라임 18종 도트 교체](기록/2026-12-21-SLIME-PIXEL-SPRITES.md#접촉-피해와-사망-외형) · 여섯 속성의 소·중·대가 굵은 도트로 표시되고, 사망 중에도 새 얼굴을 사용한다. 대형 눈과 콧수염 위치를 올렸다.

2026-12-21 [물 슬라임 반사광 시안](기록/2026-12-21-SLIME-WATER-REFLECTION.md) · 중형 물 슬라임 본체의 하이라이트와 반사광은 `SlimeWaterGel.mat`에서 조절한다.

2026-12-21 [슬라임 착지와 맵 반응](기록/2026-12-21-SLIME-GRASS-LANDING.md#눌림-자국과-주변-식생) · `SlimeLandingGroundMark`에서 눌림 자국을, `GrassInteraction`과 식생 머티리얼에서 반응 반경과 휘어짐을 조절한다.

2026-12-21 [마법사 명암·접지 그림자와 지팡이 발광](../../기록/2026-12-21-COMBAT-VISUAL-IMPLEMENTATION.md#지팡이-발광-05초-적용) · 화면 왼쪽 위 기준의 명암과 0.5초 발광을 적용했고, 최신 화면 확인은 대기 중이다.

[현재 지팡이 발광 설정](기록/2026-12-22-FOREST-MAGE-PIXEL-WALK.md#지팡이-발광-크기와-밝기) · `FirePos/SkillSpark`의 Scale X·Y는 0.3이며 `StaffSpark.mat`의 `Emission intensity`는 3이다. 발광의 밝기 변화는 `StaffSpark` 컴포넌트의 `Brightness`에서 조절한다.

## 마법사 보정 파츠 17장

[보정 파츠](플레이어/보정파츠/)는 [IdleLayers.ora](플레이어/IdleLayers.ora)의 편집 레이어 28개를 ComfyUI에서 통합한 512×744 투명 PNG 17장이다. 모자와 얼굴, 양팔과 양다리, 로브와 안감은 각각 묶고 부츠와 지팡이는 분리했다. 원본 레이어의 화면 좌표를 유지했으며 저장된 PNG 17장을 다시 조립했을 때 [IdleAssembly.png](플레이어/IdleAssembly.png)와 투명도를 반영한 픽셀이 일치했다.

기본 자세를 조립할 때는 뒤에서 앞으로 모자 → 뒷머리와 양쪽 머리 묶음 → 골반 → 양다리 → 양부츠 → 몸통 → 오른팔 → 지팡이 → 왼팔 → 로브 → 망토 → 얼굴 → 앞머리 순으로 둔다. 이 순서에서 왼손이 지팡이를 감싼다. Walk의 무릎 굽힘과 발목 보정은 별도로 확인한다.

현재 보정 파츠의 전체 실루엣과 겹침은 [기본 자세 조립 이미지](플레이어/CorrectedPartsAssembly.png)에서 확인한다. 조립 PNG는 투명도와 안쪽 색을 유지한 채 밝은 외곽 픽셀만 별도로 보정했다.

## 본편 외형과 리깅

[2026-12-21 플레이어 크기 조정](../../기록/2026-12-21-PLAYER-SCALE.md) · `IngameScene`의 `Player` 루트에서 외형, 충돌 판정과 발사 위치의 배율을 함께 조절한다.

[PlayerVisual.prefab](../../../Assets/Prefab/Player/PlayerVisual.prefab)의 `Motion/MageRig`는 밝은 외곽을 보정한 [MageGameplayAtlas](../../../Assets/Sprites/Characters/Player/MageGameplayAtlas.png)를 사용한다. 원본 편집 레이어에 조립본의 외곽 보정을 반영했고, 기존 슬라이스와 피벗을 유지했다. 본편에서는 표정, 팔꿈치, 발목의 독립 움직임을 위해 기존 관절 계층을 사용한다.

부츠의 기본 위치는 `IdleJoints.json`을 따른다. Death에서는 기존 다리 스프라이트를 표시한다. Idle과 Walk는 `05_LegLeft.png`와 `06_LegRight.png`에서 만든 두 스프라이트에 각각 고관절·무릎의 2본 스킨을 사용한다. Walk와 Idle 모두 양쪽 부츠 앞코가 캐릭터가 바라보는 방향을 따른다. 무릎 주변 메시를 세분화하고 본 방향에 맞춰 가중치를 조정했다. Walk는 80프레임 루프에서 40프레임 간격으로 앞발을 바꾸고 골반·다리·부츠·팔의 움직임을 보간한다. 발을 들 때 종아리 각도에 맞춰 부츠 앞코가 내려가도록 회전 키를 조정했다. Walk에서는 양쪽 허벅지의 위치를 조정해 20·60프레임에 발목이 교차한다. 뒤쪽 다리와 부츠는 더 어둡게 표시한다. [Walk 리그와 검증 범위](기록/2026-12-20-PLAYER-WALK-RIG.md)

## 수정 안내

[PlayerVisual](../../../Assets/Prefab/Player/PlayerVisual.prefab)에서 파츠별 SpriteRenderer와 정렬 순서를 확인한다. [PlayerMotion](../../../Assets/Scripts/Player/PlayerMotion.cs)의 UpdateFacing은 좌우 방향, PlayLocomotion은 이동 애니메이션을 담당한다. 한 파츠만 어긋나면 클립의 해당 프레임과 부모 Transform을 먼저 비교한다. 전체 반전을 바꾸면 공격과 피격 자세에도 영향을 준다. [남은 무릎 겹침과 부츠 방향](../../../BUG_REPORT.md)을 참고한다.

마법사의 사망 회전 중심은 `PlayerDeath.anim`의 `Motion` 위치 X/Y 키로 맞춘다. 사용자가 재생 시 몸통 중앙을 중심으로 회전하는 것을 확인했다. [회전 중심과 수정 위치](기록/2026-12-20-PLAYER-DEATH-PIVOT.md)

Idle·Attack·Death는 초당 120개, Hit은 200개 표본으로 동작을 보간한다. 공격 발사와 복귀, 피격 복귀 이벤트는 기존 시간을 유지한다. [클립별 키와 검증 범위](기록/2026-12-20-PLAYER-MOTION.md)

2026-12-18 [나무 가림과 덤불 반응 조정](../../기록/2026-12-18-MEADOW-AND-EXP-VISUAL-TUNING.md)

2026-12-18 [플레이어 외형·모션과 식생 후속 항목](../../기록/2026-12-18-PROJECT-ISSUES.md#플레이어-외형과-식생)

## 2026-12-18 마법사 원화 파츠 정리

본편 마법사의 28개 렌더러와 Idle·Walk·Death의 스프라이트 키를 원화 보정본에 연결했다. 원본 슬라이스·피벗과 걷기 타이밍을 기준으로 작업했다. [보정 범위와 파일](기록/2026-12-18-PLAYER-ART-CLEANUP.md)

## 2026-12-18 왼쪽 다리 통합 리깅

당시 `ThighLeft/WalkLegLeft`가 허벅지부터 발목까지 표시했고, 걷는 동안에는 펴짐·굽힘 스프라이트를 전환했다. 현재 Walk는 양쪽에 2본 스킨을 사용한다. [왼쪽 다리 통합 리깅 기록](기록/2026-12-18-PLAYER-LEFT-LEG-WALK.md)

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

2026-12-21 [인게임 카메라 줌아웃](../../기록/2026-12-21-INGAME-CAMERA-ZOOM.md) · `Main Camera`의 `Orthographic Size`를 10으로 조정했다.

2026-12-15 [초원 확대](../../기록/2026-12-15-MEADOW-EXPANSION.md) 후 [나무 가림 검증](기록/2026-12-15-TREE-MASK.md)을 사용자 평가와 함께 종료했다. [덤불 중앙 접힘](기록/2026-12-15-THICKET-MOTION.md)을 재현했으며 전용 머터리얼은 제안 단계다. 덤불 가림은 보류 중이다.

> **플레이어 3D 모델링은 2026-12-15에 지정한 PC에서만 진행한다.** 다른 PC에서는 보류한다. [작업 환경과 인계 기준](../../기록/2026-12-15-IMPLEMENTATION-BACKLOG.md#플레이어-3d-작업-환경)

[좌우 전환·걷기·이동 중 공격](../../../MILESTONES.md#플레이어-외형과-모션)은 개선 대상이다. 플레이어 3D 전환은 보류한다. 식생 그림자 통합(`MEADOW-SPRITE-RENDERERS`)은 1차 빌드 이후 성능 확인까지 보류한다.

[이전 초원 배치와 SpriteRenderer 개선안](기록/2026-12-14-MEADOW-BALANCE.md)은 변경 전 기록이다.

2026-12-14 `MEADOW-VIEW-AND-SCENERY` — [식생 움직임 개선 요청](../../기록/2026-12-14-MEADOW-FOLLOW-UP.md)에 따라 자연풍, 이동 흔적, 돌풍 반동을 적용했다. Windows 에디터에서 확인했으며 모바일 성능과 사용자 체감 평가는 남아 있다. [구현과 비교 이미지](기록/2026-12-14-MEADOW-MOTION.md)

[이전 플레이어 외형·리깅·모션 논의](../../기록/전투와성장.md#d1210-5-1)

## 이전 프로토타입 기록

[당시 구조와 검증 범위](기록/프로토타입.md#legacy)
