# 문서화 체계의 Best Practice 검토

날짜: 2026-10-30. 상태: 문서 정적 검증 완료·보완 사항 3개 확인. 이번 결과는 검토 당시 자료이며 현행 게임 규칙은 [GAME_DESIGN.md](../../GAME_DESIGN.md)를 따른다.

## 요청·범위·판정

사용자는 직전 문서 재구성 결과를 Best Practice 관점에서 전체 검증하도록 요청했다. 에이전트는 문서 역할·탐색 경로·현행/과거 구분·코드와의 연결·후보 누락·다른 환경의 재개 가능성을 검토했다.

기본 구조는 의도에 맞지만, **인계 재현성과 마일스톤·후보 관리까지 모두 충족했다고 판정할 수는 없다.** 아래 보완은 구현 순서나 다른 기능의 착수 조건을 대신 정하지 않는다.

대상은 루트 Markdown 5개와 문서 폴더의 Markdown 26개, 기능 폴더 11개다. 코드 확인은 기능 README가 지정한 프로토타입 8개 스크립트의 선언·관련 처리 경로로 제한했다. 모든 게임 코드의 정확성을 증명하는 검사가 아니다. 기존 미커밋 변경·삭제 상태를 유지했다.

이번 작업의 변경 범위는 이 검증 기록과 문서 목록·짧은 CHANGELOG 연결이다. 게임 디자인·마일스톤·AGENTS·룰북·기능 문서의 내용을 검증 결과에 맞춰 일괄 수정하지 않았다.

## 공개 지침을 적용한 검토 기준

| 참고 자료 | 이 프로젝트에 적용한 판단 |
| --- | --- |
| [Diátaxis](https://diataxis.fr/) | 사용 목적에 따라 작업 안내·현행 참조·이유 설명을 구분하는지 검토. 기존 기능별 폴더를 네 종류의 새 폴더로 다시 나누지는 않음 |
| [Microsoft: Architecture Decision Record](https://learn.microsoft.com/en-us/azure/well-architected/architect-role/architecture-decision-record) | 중요한 결정의 맥락·대안·결과·상태와 대체 관계를 추적하는지 검토. 사소한 변경마다 새 ADR을 요구하거나 과거에 검토하지 않은 대안을 만들지 않음 |
| [GitHub: Relative links](https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax#relative-links) | 저장소 내부 상대 경로와 제목 앵커가 유효하고 파일 이동 후 탐색이 유지되는지 검토 |

위 자료는 검토 기준의 참고 근거다. 사용자 합의와 프로젝트 규칙을 자동으로 대체하는 새 규칙이 아니다.

## 정적 검사 결과

| 항목 | 결과와 한계 |
| --- | --- |
| 내부 링크 | 기존 문서 31개·내부 링크 319개: 대상 경로·제목 앵커 오류 0 |
| 탐색 가능성 | AGENTS·루트 README·문서 목록에서 도달할 수 없는 기존 Markdown 0개 |
| 기능 위치 | 기능 폴더 11개, README 10개, 직업은 0바이트 .gitkeep만 유지 |
| 공유 제외 여부 | 기존 Markdown과 직업 .gitkeep의 Git ignore 대상 0개. 커밋·푸시 완료 여부와는 별개 |
| 등록된 후보 연결 | C-001~C-016 중 ID 중복·기능 진입점 누락 0. 직업은 빈 폴더 연결로 확인. 원문 후보의 누락 여부는 아래 BP-003에서 별도 지적 |
| 구현·검증·승인 | 룰북과 P6 문서는 세 상태를 분리. 구현 체크를 실행 통과·사용자 최종 승인으로 바꾸지 않음 |
| 문서와 코드의 대조 | 지정된 진입점이 존재하며 보스 상태·분리 카운터·전환 지연·성장 공식·쿨다운 보존·장비 재계산의 설명을 관련 코드와 대조. 실행 결과는 아님 |

링크 검사는 코드 블록 밖 Markdown 링크의 상대 경로를 해석하고, 대상 제목에서 생성한 앵커와 비교했다. 그래프 탐색으로 고립 문서를 확인했다. 완전한 Markdown 렌더링 검사나 외부 Notion 권한 확인, 다른 OS의 실제 파일 탐색을 수행한 것은 아니다.

## BP-001 · 코드 기준과 현재 검증 상태의 식별 부족

**관찰:** 기능 README 10개가 모두 “현재 작업 폴더의 미커밋 변경을 포함한 문서·관련 코드”를 기준으로 적는다. 예를 들어 [보스 README](../기능/보스/README.md)의 갱신일은 있지만 비교할 커밋·파일 지문은 없다. [프로젝트 검증 표](MILESTONE_VALIDATION.md)는 ‘현재 상태’ 아래 과거 Editor 확인을 요약하지만, P6 변경 이후 어떤 경로가 재확인 대상인지 표에서 바로 구분하지 않는다.

**영향:** ZIP 덮어쓰기나 다른 PC에서 파일 이름과 날짜가 같아도 같은 내용인지 판단하기 어렵다. 개별 문서는 과거 결과의 확대 해석을 금지하고 있으므로 허위 통과 기록이라고 단정하지 않지만, 재개자가 근거를 다시 추적해야 한다.

**보완 방향:** 기능 README는 해당 기록의 코드 기준으로 연결하고, 기록에 커밋과 변경 파일 범위를 남긴다. 미커밋·ZIP 기준이면 필요한 파일의 해시 등 대조 가능한 기준을 추가한다. 검증 표에는 당시 확인과 현재 재확인 필요 여부를 짧게 구분하고 과거 결과는 보존한다. 모든 문서에 같은 지문을 복제할 필요는 없다.

**처리:** 이번 검증 자체의 코드 기준은 아래 해시 표에 보존했다. 기존 기능 README·과거 검증 표의 기준 보완은 미반영이다.

## BP-002 · 마일스톤의 구현 항목에 기획 작업이 혼재

**관찰:** [마일스톤](../../MILESTONES.md)에는 ‘전리품의 종류 및 획득 조건 정의’, ‘강화 가능한 능력치 종류 정의’, ‘스킬 재선택·교체·초기화 기능 검토’, ‘약점·저항 관계와 약점 배율을 확정한다’가 구현 체크와 함께 있다. 이는 [마일스톤 규칙](../작업규칙/MILESTONE_RULES.md)의 확인 가능한 기능 동작 중심 기준과 완전히 일치하지 않는다.

**영향:** 검토·조건 합의만 끝나도 체크할 수 있는지, 실제 기능이 연결돼야 체크하는지 모호하다. 결정 대기인 교체·초기화가 이미 채택된 필수 기능처럼 읽힐 수 있다.

**보완 방향:** 기존 기능의 미정 조건은 게임 기획 하단에서 관리하고, 채택된 구현 항목은 관찰할 수 있는 동작으로 표현한다. 독립적인 미채택 확장은 후보로 구분한다. 필요한 조건 결정과 기능 범위의 삭제를 혼동하지 않으며 기존 완료 체크도 임의로 되돌리지 않는다.

**처리:** 항목의 의미를 재분류하는 수정은 이번 검증에서 하지 않았다.

## BP-003 · 본문 기술 제안의 후보 추적 누락

**관찰:** [보스 구조의 수치 표현](../기능/보스/ARCHITECTURE.md#2-진행도와-능력치-데이터)은 임의 정밀도 숫자 표현을 ‘후속 검토 사항’으로 남긴다. [기존 기술 검토](2026-10-29-PROTOTYPE_PROPOSALS.md#기술-검토--2026-10-29--미확정-제안)는 변경 알림에 따른 HUD 갱신을 구현 후보로 제시한다. 이 둘은 현재 후보 표에 독립 연결이 없고, 현재 구조에 흡수되거나 제외됐다는 처리 기록도 없다. 현재 PrototypeHud.Update는 매 프레임 Resize·Refresh를 호출한다.

**영향:** 등록된 후보 16개 사이의 연결이 정상이어도, 전체 문서에 흩어진 제안의 추적이 완전하다고 볼 수 없다. 이전 정리 기록의 후보 점검은 등록된 항목과 주요 기획 후보를 확인한 범위로 해석해야 한다.

**보완 방향:** 기술 문서·날짜별 기록의 명시적 후속 제안을 함께 대조한다. 유지할 제안은 후보로 연결하고, 이미 채택·대체·철회된 부분은 그 근거와 상태를 남긴다. 단순한 대안 설명이나 조건부 최적화 가능성까지 자동으로 새 구현 요구로 등록하지 않는다.

**처리:** 위 두 제안의 현행 상태를 임의로 결정하거나 새 후보 ID·구현 요청으로 등록하지 않았다.

## 상황별 문서 경로 검토

실제 새 환경의 실행 실험이 아니라 기존 문구와 링크를 적용한 정적 시나리오 검토다.

| 상황 | 규칙에서 도출한 처리 | 결과 |
| --- | --- | --- |
| 보스 기능의 수정 요청 | 보스 README → 관련 현행 기획·마일스톤 → 기술 설명·지정 코드 | 경로 확보, 코드 버전 비교는 BP-001 보완 필요 |
| 과거 기록의 30마리 등 다른 수치 발견 | 현행 기획의 100·100을 적용하고 변경 이유가 필요할 때만 기록 확인 | 기준 명확. 과거 검증 계획의 30마리는 현행 목표로 적용하지 않음 |
| 같은 조건의 값 변경에 대한 명시적 지시 | 해당 규칙 교체, 변경하지 않은 조건 유지, 이유·영향 기록 | 규칙에 명시 |
| 애매한 새 제안 | 하위 규칙으로 임의 편입하지 않고 미정 상태·적용 범위 구분 | 규칙에 명시 |
| 기능의 대체·제외 | 현행 항목 갱신·이력/폴더 보존, 코드 삭제 권한으로 확대하지 않음 | 규칙에 명시 |
| 일부만 채택된 개선 | 기존 완료 범위 보존, 채택된 부분과 남은 후보 분리 | 규칙에 명시 |
| 빈 직업 폴더 또는 완료 보고에 대한 ‘좋아’ | 폴더·응답만으로 새 기능을 자동 착수하지 않음 | 규칙에 명시 |
| 구현 완료·실행 미검증 | 구현 체크와 실행 기록·최종 승인 분리 | P6 문서에 적용됨 |

## 기술 설명과 포트폴리오 재사용의 한계

보스 문서는 요청 → 조건 → 구조 선택 → 비용·한계의 연결을 제공한다. 기존 자동전투·장비·스킬 README는 코드 위치와 흐름을 제공하지만, 당시 모든 선택 이유·비교 대안까지 복원하는 문서는 아니다. 이유가 실제로 기록되지 않은 부분은 이후 관련 작업에서 코드로 관찰한 사실과 후속 분석을 구분해 보완해야 한다. 이전 대안을 검토했던 것처럼 만들어 포트폴리오 근거를 채우지 않는다.

이번 검토는 반복 설명과 탐색 비용을 줄이는 구조를 확인했으며, 시간·토큰 절감이나 다른 에이전트의 동일한 준수율을 측정하지 않았다.

## 코드 기준과 보존 확인

환경: Windows PowerShell, Unity 프로젝트 버전 파일 포함. HEAD는 `75cf119ae1ad17dffc5ad0eec1bd93a4215a8584`이며 작업 폴더에 미커밋 수정·미추적 파일이 있으므로 이 커밋만으로 현재 코드를 특정하지 않는다.

아래는 이번 검토 시작 시점의 SHA-256이다. 프로토타입 스크립트·메타 16개, 검사 코드·메타 2개, 씬·메타 2개, Bullet·메타 2개, 패키지 파일 2개, Unity 버전 파일 1개로 총 25개다. 이 범위 밖의 설정·에셋 전체를 고정한 실행 환경 명세는 아니다.

| 파일 | SHA-256 |
| --- | --- |
| `Assets/Editor/PrototypeChecks.cs` | `86d8612fafca64ed368fe0a3c00eaa4736524ce42886e7c07b8fc3c338a18bc9` |
| `Assets/Editor/PrototypeChecks.cs.meta` | `19c904410cb9538cf91f34abb897c08406bad2f8a8bdd9f57df91624fa170290` |
| `Assets/Prefabs/Bullet.prefab` | `41b6623c8fd255015fc881fbae05ff2e06817492ad159dc5f73923fbac90e23f` |
| `Assets/Prefabs/Bullet.prefab.meta` | `708f00f40ea61671cd07e56c0ae125f3e196be7a8c72a1498a72b5ef5b93b278` |
| `Assets/Scenes/SampleScene.unity` | `7061beb62c67b72c8e5968f61cdc6aed73f015c78f2b4378f62c95b67e308bfe` |
| `Assets/Scenes/SampleScene.unity.meta` | `d4a30a2dd8322ca15c8c0fe5d67e72608515fbac5d5f6e3d98d6abc5dd586b09` |
| `Assets/Scripts/Prototype/CombatRules.cs` | `7c29d897c1d9dfa413fda4c98d901444e0eb6e8701bbc53047c77fd1488d5d26` |
| `Assets/Scripts/Prototype/CombatRules.cs.meta` | `899bc8ade8224e7e3c7193a94d0875309bd69b29da50cbf4f9be16c44d50eee4` |
| `Assets/Scripts/Prototype/MallowPrototype.cs` | `7a24d0b109c94d2df2f4afdc8e955d535f99a8a14532b34d98997bd773208590` |
| `Assets/Scripts/Prototype/MallowPrototype.cs.meta` | `9b0407514012dec69cbbd5cc922977bec6fa6117a468977c9eb4a3dcab38f53d` |
| `Assets/Scripts/Prototype/PlayerAgent.cs` | `66aee11d3815df0cc2facc2e22ec8529708cd6609ad4e00d63e5cd9b0b2bf4e8` |
| `Assets/Scripts/Prototype/PlayerAgent.cs.meta` | `da5440b1eb1eb696c1b2feedbb8944e546419131c31261c7f764fa51ea54a115` |
| `Assets/Scripts/Prototype/PrototypeHud.cs` | `1f488541b59c1e9bae547d4aa6d3a88bf990500acf2db3867699a6bfed6ec527` |
| `Assets/Scripts/Prototype/PrototypeHud.cs.meta` | `397241f28a8aa800428deda11a6cb06fa7ad719d338ab8a9278e14335c8186dc` |
| `Assets/Scripts/Prototype/PrototypeVisuals.cs` | `7ea865839068688bed505141a2737eb433c96e97a6336bfa1e0212b4a22055fd` |
| `Assets/Scripts/Prototype/PrototypeVisuals.cs.meta` | `11869aa9cd9805440bb525c181aaf645032f64c546c05873b232a7dfa9258b2b` |
| `Assets/Scripts/Prototype/SlimeEnemy.cs` | `496751262f326fc78db895604befb2b50f46098209583953f0120b1dc34561a9` |
| `Assets/Scripts/Prototype/SlimeEnemy.cs.meta` | `2d8dfca4933a7db5c5c8fe6e322bf5cb0946e9d74c86c06cca51569a00b77bb6` |
| `Assets/Scripts/Prototype/SpellBolt.cs` | `ec2c4d347fdc0dea782de36f369ab771f60aa231b50462f89c0e9e5b9507f763` |
| `Assets/Scripts/Prototype/SpellBolt.cs.meta` | `93129df965716eb99709481ab6401efd0f4458d231c935b2cce9ac53977d589a` |
| `Assets/Scripts/Prototype/StageRules.cs` | `3471be683e939e7a2ab7e7df65f8fcfa3b3b17eb0a294807de6fdf5b3ffe7f56` |
| `Assets/Scripts/Prototype/StageRules.cs.meta` | `fe600b35197a94420da2faffecf4e799b96536c5427f0cf52ec256a7d3f467e9` |
| `Packages/manifest.json` | `3075d337ff885471f28403adb815cf5633b04097c80b2a109850d0cc64346bf1` |
| `Packages/packages-lock.json` | `3c122c900328065cdc4ebae95ac804e8917fd20f0509ed8889a883be1680d4f7` |
| `ProjectSettings/ProjectVersion.txt` | `a9cd3e46e0f45294d37590bb39f0bfa864b4bca4abce57a9f8bd4af109ca84e7` |

## 확인하지 않은 범위와 남은 사항

- 종료 점검: 검증 기록·목록 연결을 추가한 뒤 Markdown 32개·내부 링크 328개의 경로·제목 앵커 오류가 없었다. 변경된 기존 문서는 문서 목록과 CHANGELOG뿐이며 게임 파일 25개의 전후 해시는 동일하다. `git diff --check`와 새 기록의 공백·문자 점검에서도 오류가 없었다.
- 게임 컴파일·Play Mode·자동 실행 검사·전체 회귀·모바일·성능 측정을 하지 않았다. P6는 계속 실행 미검증이다.
- 별도 PC·깨끗한 복제·ZIP 덮어쓰기 후의 실제 재개·GitHub 업로드는 수행하지 않았다.
- BP-001~003은 남은 문서 보완 사항이다. 기존 게임 규칙·기능 체크·코드를 변경하지 않았으며 이 보고서 자체가 제안의 채택이나 다음 기능의 착수 승인은 아니다.

## 후속 처리 · 2026-10-30

이 검증 이후 사용자 요청에 따라 BP-003에서 확인한 두 후보의 추적 누락을 [별도 기록](2026-10-30-CANDIDATE_TRACEABILITY.md)으로 보완하고 C-017·C-018을 후보 표와 기능 진입점에 연결했다. 후보 자체는 미채택·미구현이며 BP-001·BP-002의 보완은 남아 있다. 위 검사 결과와 미반영 표시는 최초 검토 당시의 기록으로 보존한다.

같은 날 추가 요청으로 BP-001의 코드 스냅샷 연결·검증 시점 구분과 BP-002의 기획/구현 항목 분리를 [후속 보완 기록](2026-10-30-DOCUMENTATION_FOLLOWUP.md)에 따라 반영했다. 세 지적의 문서 보완이 완료됐으며 게임 실행 검증·별도 환경에서의 재개 실험은 수행하지 않았다. 최초 검증의 관찰·수치·한계는 당시 기록으로 유지한다.
