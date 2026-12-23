# 타이틀 화면 아트와 버튼 연출

2026-12-22 · `TitleScene.unity`, `Assets/UI/Title/` · Unity 6000.7.0f1

사용자는 [타이틀 화면.png](<../../../../타이틀 화면.png>)를 기준으로 로고, 숲 배경, 버튼과 캐릭터 레이어를 구성하고 C# 수정 없이 Idle과 페이지 후광을 넣어 달라고 요청했다. 에이전트는 ComfyUI MCP로 아트 후보를 생성하고 Unity MCP로 씬에 적용했다. 생성된 왕관 슬라임, 숲의 꽃 일부와 물방울 글리프를 채택했다. 로고, 마법사의 책과 손 자세, 페이지 윤곽, 버튼 글자는 원본 구도를 살리기 위해 참고 이미지에서 분리했다.

## 타이틀 조명

`Main Camera`의 Global Volume은 `Assets/UI/Title/TitleBloom.asset`을 사용한다. Bloom 강도를 0.65에서 0.85로, 임계값을 1.1에서 1.05로, 확산을 0.56에서 0.65로 바꿨다. Vignette 강도는 0.12, Contrast는 +8, Saturation은 +5다.

`TitleCanvas/PortraitLayout` 아래의 UI는 `TitleLight.shader`로 빛을 더한다. `Assets/UI/Title/Lighting/`의 머터리얼에서 색과 강도를 조절한다. 새 Image는 모두 Raycast Target을 껐다.

- `TitleArtwork`의 `SpellPage/AuraLight`, `GroundLight`, `Mage/RimLight`, `CrownedSlime/BodyGlow`는 3초 주기 `PagePulse.anim`을 공유한다. 윤곽 방향은 각 머터리얼의 Source로 조절한다. 캐릭터 원본 스프라이트를 바꾸면 자식 마스크도 맞춘다.
- `CrownedSlime/Crown/CrownGlint`, `Logo/LogoGlow`, `MenuButtons/PlayButton/ButtonGlow`는 각각 별도 클립으로 밝기를 바꾼다. `SpellTrail`은 `TrailLight.mat`으로 발광을 분리했다.

Unity 카메라로 540×960 전후, 360×800 최대 발광, 600×800 재로드 화면을 확인했다. PLAY 후광과 왕관의 밝기를 낮춰 페이지가 더 잘 보이도록 맞췄다. 셰이더와 콘솔 오류는 없었다. Play Mode 동작과 실기기 성능은 미확인이다.

SHA-256 앞 12자는 TitleScene `5B3AC9DEC08D`, TitleBloom `F1A0AAE197FA`, TitleLight `4883791A5BB5`다.

## 타이틀 연출 6종

사용자가 요청한 여섯 연출을 기존 UI 레이어와 Unity 애니메이션으로 구성했다. 프로젝트 C# 파일 변경 없이 Inspector에서 수정할 수 있다.

- `TitleArtwork/SpellTrail`과 `Wisp0~4`는 책에서 페이지로 이어지는 흐름이다. `TitleIdle.anim`이 발광 강도와 입자 위치, 페이지 회전(±3°), 주변 반짝임과 윤곽의 밝기를 제어한다.
- 같은 클립이 점프 정점에서 그림자를 68%로 줄이고 착지에 맞춰 분리된 왕관을 흔든다. 먼지가 몸에 가려져 `Dust0~5`를 앞쪽으로 옮겼다.
- `LogoGlints.anim`은 별과 보석을 순차적으로 밝힌다. `TitleShimmer.shader`를 사용하는 `LogoShimmer`, `MeadowShimmer`, `PlayShimmer` 머터리얼의 Strength와 Cycle로 로고 광택, 배경 바람, 버튼 테두리 빛을 각각 조절한다. 꽃잎 세 개는 `TitleIdle.anim`에 있다.
- `PlayIdle.anim`은 2.76초에 한 번 102.2%까지 확대한다. 클릭하면 `PlayConfirm.anim`의 금빛 입자가 퍼지고 기존 Timeline 신호로 로비에 들어간다.

Unity MCP Play Mode에서 360×640, 360×800, 540×960, 600×800 화면을 확인했다. 540×960에서 6.4초 동안 17개 프레임을 비교해 좌상단 나무와 PLAY 왼쪽 경계가 각각 3픽셀 이동하는 것을 확인했다. EventSystem에서 두 버튼의 화면 좌표로 레이캐스트와 클릭을 수행해 설정창과 로비 전환을 확인했다. 최종 Console 오류 0건. 화면 공유 도우미는 경로 오류로 시작하지 못했고 실기기 입력과 성능은 미검증이다. SHA-256 앞 16자리는 씬 `4388732D21E4361B`, `TitleIdle.anim`은 `EF5073C3899F5C70`이다.

## 해상도와 슬라임 착지 보정

사용자 피드백에 따라 생성한 슬라임을 참고 이미지에서 분리한 왕관 슬라임으로 교체했다. `TitleCanvas`의 Canvas Scaler는 Expand로 설정했다. `Background`는 캔버스 전체를 채우는 9분할 이미지로 분리했고 `PortraitLayout`은 로고, 캐릭터와 메뉴의 비율을 유지한다.

`TitleArtwork/SlimeShadow`는 바닥에 고정했다. `CrownedSlime`의 피벗을 발밑으로 옮기고 `TitleIdle.anim`의 Y 위치를 바닥 0, 1.04초에 94, 1.48초에 0으로 조정했다. 착지 후 한 번 작게 튕긴다.

Unity MCP Play Mode에서 360×640, 360×800, 540×960, 600×800 화면의 배경 채움, 버튼 노출, 바닥 접촉을 확인했다. Console 오류 0건. 수정 후 SHA-256 앞 16자리는 씬 `3589D0B712F266DF`, 클립 `B581D194F639A275`다.

## 에디터에서 수정할 위치

- `TitleCanvas/PortraitLayout`의 `Aspect Ratio Fitter`가 941:1672 비율로 로고와 버튼을 맞춘다. `TitleArtwork` 아래 `Mage`, `CrownedSlime`, `SpellPage`가 각각 분리되어 있다. `TitleIdle.anim`에서 3.2초 반복의 높이와 크기 변화를 조정한다.
- `SpellPage/PageOutlineGlow`는 페이지 실루엣에서 따로 만든 외곽선 스프라이트를 사용한다. 밝기는 `PageOutlineEmission.mat`의 `Emission Strength`, 번짐은 `TitleBloom.asset`의 `Bloom`에서 조정한다. `Main Camera`와 `TitleCanvas`가 이 씬에서 HDR 후처리를 받는다.
- `MenuButtons`의 각 `Button`은 `PlayableDirector`를 재생한다. `PlayConfirm.playable`과 `SettingsConfirm.playable`의 0.285초 신호가 기존 `TitleMenu.Play`와 `SettingsPanel.SetActive`를 각각 호출한다. 크기 변화와 반짝임은 같은 이름의 `.anim` 파일에서 조정한다.

## 최초 적용 확인

- 씬 검증 기준은 `TitleScene.unity` SHA-256 앞 16자리 `60B2BEBD7921E1F9`다. 타이틀 Play Mode의 Console 오류 조회 결과는 0건이었다.
- Unity MCP Game View의 540×960 Play Mode 전후 화면을 [타이틀 화면.png](<../../../../타이틀 화면.png>)와 비교했다. 마법사, 슬라임, 페이지의 위치 변화와 카메라의 HDR 및 Bloom 활성 상태를 확인했다.
- `SETTINGS`의 화면 좌표 레이캐스트, 클릭 연출과 설정창 표시를 확인했다. `PLAY`의 클릭 연출 시작과 `LobbyScene` 전환을 확인했다. Windows 화면 공유 도우미는 시작 실패로 Unity MCP 캡처를 사용했다. 실기기에서는 확인하지 않았다.
