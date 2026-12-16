# Mallow Spellpack

Unity 6000.7.0f1로 작업 중인 2D 전투 프로토타입이다. 사용자가 코드를 주도하고 AI는 검토·조언과 요청받은 Hierarchy·외형 작업을 보조한다.

**[다른 PC에서 신규 플레이어 A안 이어서 작업하기](문서/기능/아트표현/기록/2026-12-17-PLAYER-HANDOFF.md)** · 외형 확정, 기준 자세와 28개 파츠의 관절 배치 설계 전

## 열기

1. 이 저장소를 내려받고 Unity Hub에서 프로젝트 폴더를 추가한다.
2. `ProjectSettings/ProjectVersion.txt`의 Unity 버전을 사용한다. Git LFS를 사용하는 환경에서는 이미지 원본도 내려받는다.
3. Package Manager 복원이 끝나면 `Assets/Scenes/TitleScene.unity`를 열고 `PLAY`로 전투에 들어간다. 전투 씬과 프리팹을 편집할 때는 `Assets/Scenes/IngameScene.unity`를 연다.

`Assets`와 `.meta`, `Packages/manifest.json`·`packages-lock.json`, `ProjectSettings`를 함께 유지한다. Library·Temp·Logs·IDE 캐시는 다시 생성되는 로컬 파일이다.

## 현재 상태

2026-12-15 기준으로 경험치 구슬 수집, 대상별 상성·치명타 계산과 모바일 피해 숫자 표시를 연결했다. [전투·성장 작업 정리와 남은 검증](문서/기록/2026-12-15-COMBAT-STATUS.md)에서 구현 범위와 후속 작업을 확인할 수 있다.

1차 목표는 직접 이동과 자동 공격으로 Stage 1~5를 진행하며 이동과 마법 선택이 생존에 주는 영향을 확인하는 것이다. 레벨업 카드는 전투를 잠시 멈추고, 카드로 얻은 물·불·번개·바람·땅·무속성 스킬은 자동 발동하며 HUD에 쿨다운을 표시한다.

플레이어가 사망하면 점수와 포인트를 정산하고 타이틀로 돌아간다. 보스 시간 초과는 같은 스테이지로 복귀한다. Stage 5 보스 처치 뒤에는 현재 Stage 6으로 진행하며, 승리 정산은 남아 있다.

일반 슬라임 18종과 왕관 보스는 공격의 첫 착지에서 충격파와 피해 판정을 처리한다. 소형은 빠르게 급습하고, 중형은 몸을 길게 뻗고, 대형과 왕관 보스는 지면에서 몸을 모은 뒤 내려찍는다. 대형 공격의 첫 시안은 준비 압축과 착지 후 반동을 강조한다. Unity Play Mode에서 군집 공격, 낮은 프레임률, 명중·빗나감과 피격 정지를 확인했다. 실제 조작 중 회피 난이도와 모바일 검증은 남아 있다. [자동전투 현행 동작](문서/기능/자동전투/README.md) · [대형 공격 시안과 검증](문서/기능/자동전투/기록/2026-12-02-LARGE-SLIME-ATTACK-EXAGGERATION.md)

플레이어와 적이 실제 피해를 받으면 머리 위에 체력바와 피해 숫자를 잠시 표시한다. 체력바와 상단 보스·EXP 바는 둥근 형태로 통일했다. `PLAY`로 진입해 기본 피격 표시와 보호막 차단, 마지막 일격을 확인했다. [전투 HUD와 검증 범위](문서/기능/모바일UI/기록/2026-12-03-COMBAT-HEALTH-AND-DAMAGE-HUD.md)

## 기능별 작업 진입점

- [자동전투](문서/기능/자동전투/README.md) · [보스](문서/기능/보스/README.md) · [레벨업](문서/기능/레벨업/README.md) · [속성 스킬](문서/기능/스킬/README.md)
- [모바일 UI](문서/기능/모바일UI/README.md) · [보상·정산](문서/기능/보상전리품/README.md) · [저장·오프라인](문서/기능/저장오프라인/README.md)
- [사운드 제작 기획](문서/기능/사운드/README.md)
- [전체 구현 항목과 개선 후보](MILESTONES.md) · [이전 프로토타입과 공통 기술 문서](문서/README.md)

## 이전 기반 기능 기록

이전 UI 구성과 이월 과제는 당시 기록에서 확인한다. [11월 17일 작업 요약](문서/2026-11-17-WORK-SUMMARY.md) · [11월 18일 수정·개선 목록](문서/2026-11-18-IMPROVEMENT-BACKLOG.md)

플레이어·슬라임 전체의 [공통 중심 림 틴트](문서/2026-11-11-CHARACTER-RIM-TINT.md)를 연결했다. HitEffect의 전용 Animator·Animation과 HitArea에서 피격 강도·색상·범위를 조절하며 기존 캐릭터 모션과 사망 페이드를 유지한다. 파일·수치 검증 완료이며 실제 화면 검증은 남았다.

본편은 [기존 리그](문서/2026-11-11-PLAYER-RIG-PROMOTION.md)의 `PlayerPartsAtlas.png`·`PlayerVisual.prefab`과 [걷기 몸통 교체](문서/기능/아트표현/기록/2026-12-16-TORSO-WALK.md)를 사용한다. 이 임시 캐릭터의 걷기 동작은 정적으로만 확인했다. [신규 A안](문서/기능/아트표현/플레이어/PlayerDesignA.png)은 아직 본편에 적용하지 않았다.

11월 9일에는 초원 Stage·경계·랜덤 적 생성·타깃 탐색/자동 공격·처치 경험치 지급을 연결했다. 속성 슬라임 18종과 도약/공격, 착지 효과 풀링, 피격, HP바, 경험치 HUD의 초기 연결은 [당시 작업 요약](문서/2026-11-09-WORK-SUMMARY.md)에 기록했다.

플레이어는 [11월 11일 Controller 통합·모션 연결](문서/2026-11-11-PLAYER-MOTION-WIRING.md)에서 기존 Player Controller에 Idle·Walk·Attack·Hit·Death와 PlayerMotion·클립 이벤트를 연결했다. Bullet 생성 위치는 Staff/FirePos다. 이번 연결의 실제 재생 검증과 Walk 속도 연동·사망 후속 처리는 남아 있다. 사망은 현재 외형 전체가 회전하며 포물선으로 화면 밖에 날아가는 방향으로 정했다. [11월 10일 요약](문서/2026-11-10-PLAYER-WORK-SUMMARY.md)은 이전 상태를 기록한다.

- [작업 규칙](AGENTS.md)
- [확정 규칙과 미정 사항](GAME_DESIGN.md)
- [기능 구현 현황](MILESTONES.md)
- [작업 이력](CHANGELOG.md)
- [문서와 남은 문제](문서/README.md)
