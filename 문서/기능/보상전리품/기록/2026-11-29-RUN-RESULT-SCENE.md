# 사망 정산 팝업과 타이틀 복귀 연결

2026-11-29 당시 Unity 연결 기록이다. 배점과 복귀 조건은 [현행 기획](../../../../GAME_DESIGN.md#2026-11-29-사망-정산과-타이틀-복귀)을 따른다.

## 에디터 연결

- `IngameScene`의 `Stage` Inspector에 소형 1점, 중형 2점, 대형 3점, 보스 10점, 스테이지 클리어 10점을 입력했다. 사용자가 작성한 C#의 시범 환산은 100점당 1포인트, 최소 1포인트다.
- `RunResultPanel.prefab`에 도달 스테이지, 5개 집계 행, 총점, 획득 포인트, 확인 버튼을 배치했다. 검은 전환 Canvas를 뒤로 두기 위해 정산 팝업은 독립 Canvas로 구성했다. 팝업 본문은 Safe Area 안에서 비율을 유지한다. 화면 대비와 버튼 크기는 [Apple 게임 UI 지침](https://developer.apple.com/design/human-interface-guidelines/designing-for-games/)을 참고했다.
- 기존 `Cover` 뒤 팝업이 0.25초 동안 나타난다. 버튼을 누르면 짧은 크기 변화와 Shuriken 12개를 재생한다. 팝업이 0.43초까지 사라지고, 0.46초 Timeline 신호가 기존 `ScreenTransition.ReturnToTitle(GameObject)`를 호출한다. 버튼 위치에 파티클을 합성하도록 256×256 투명 RenderTexture를 사용했다.
- 타이틀을 로드하면 새 `RevealUp`이 검은 커튼의 아래쪽 경계를 위로 올린다. 보스 시간 초과 경로는 기존 `Reveal` 상태를 사용한다. `ResultFadeIn`, `ResultConfirmFadeOut`, `ResultConfirm` Timeline, `RevealUp`에서 타이밍을 조절할 수 있다.
- 팝업에 필요한 한글은 나눔고딕의 정적 TMP 글꼴 에셋으로 구웠다. [나눔고딕 OFL](NanumGothic-OFL.txt) · [글꼴 원본](https://github.com/google/fonts/tree/main/ofl/nanumgothic)

## 검증

- Unity 6000.5.10f1의 격리된 Windows Play Mode에서 세로 540×960으로 팝업을 확인했다. 샘플 처치·클리어의 46점과 최소 1포인트 저장, 버튼 위치의 UI 레이캐스트, 클릭 파티클, 타이틀 `RevealUp`과 전환 오브젝트 제거를 확인했다. 팝업과 클릭 직후 캡처에서 한글 글리프와 파티클 표시도 확인했다.
- 검증 중 첫 구성에서 하위 Canvas의 입력 순서가 암전과 겹쳤다. 별도 루트 Canvas로 조정한 뒤 확인 버튼이 암전보다 먼저 입력되는 것을 확인했다.
- 플레이어 데이터는 복제본에서 별도 제품 이름으로 저장해 격리했다. 씬 해제 시 기존 `PlayerMotion.OnDisable()`의 비활성 Animator 경고가 기록됐다. 모바일 실기기, Stage 1~5 한 판 전체, 영구 강화 포인트 사용처는 이번 검증 범위 밖이다.
