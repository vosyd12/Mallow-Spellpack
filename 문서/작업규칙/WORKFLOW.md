# 사용자와 에이전트의 개발 흐름

[요청 범위](REQUEST_SCOPE.md)를 먼저 적용한다. 아래에서 필요한 단계만 선택한다. 단순 질문은 답변으로 끝낸다. 스킬 선택이 실행이나 파일 수정 권한을 추가하지 않는다.

| 상황 | 절차 | 완료 기준 |
| --- | --- | --- |
| 기능 기획 검토 | [feature-review](../../.agents/skills/feature-review/SKILL.md) | 확정 범위, 미정 사항과 확인 기준 구분 |
| 구현 안내 | [implementation-guide](../../.agents/skills/implementation-guide/SKILL.md) | 사용자가 직접 수정할 위치와 순서 전달 |
| 적용 결과 리뷰 | [code-review](../../.agents/skills/code-review/SKILL.md) | 실제 적용 범위와 문제 근거 확인 |
| 버그 분석 | [bug-analysis](../../.agents/skills/bug-analysis/SKILL.md) | 사실·가설·수정 위치 분리 |
| 로컬 문서 동기화 | [documentation-sync](../../.agents/skills/documentation-sync/SKILL.md) | 담당 문서와 진입점 대조 |
| Unity 점검 | [unity-inspection](../../.agents/skills/unity-inspection/SKILL.md) | 프로젝트와 검증 범위 확인 |
| 캐릭터 동작 분석·수정 | [animation-review](../../.agents/skills/animation-review/SKILL.md) | 어색한 구간의 원인을 짚고, 고쳤다면 같은 조건에서 다시 봐 줘. |
| 인계와 재개 | [task-handoff](../../.agents/skills/task-handoff/SKILL.md) | 다음 담당자와 시작 위치 명시 |
| Git 커밋·GitHub 푸시 | [git-publish](../../.agents/skills/git-publish/SKILL.md) | 승인된 단계까지 수행하고 커밋·원격 SHA·잔여 파일 확인 |

## 적용 확인

1. 사용자와 합의한 대상, 안내한 파일·함수와 현재 디스크 내용을 대조한다. 미추적 파일도 포함한다. Git 차이만으로 작성자나 적용 시점을 추정하지 않는다.
2. 적용됨·일부 적용·확인 불가를 구분한다. 호출 경로와 필요한 씬 연결까지 확인하고 실제 영향이 큰 문제부터 설명한다. 사용자가 작성한 C#은 직접 고치지 않는다.
3. 확인된 부분은 범위 내에서 문서에 반영한다. 미적용 단계나 영향받은 과거 검증은 구분한다. 읽기 전용이면 차이만 보고한다.
4. 실행 검증은 해당 승인 범위에서만 한다. 결과와 사용자 평가를 개별 기록하고 [종료 점검](COMPLETION_REPORT.md)을 적용한다.

예를 들어 슬롯 크기를 적용했다면 대상 슬롯 수와 RectTransform을 확인한다. 저장된 수치, 실행 화면에서의 가독성, 사용자 만족도는 각각 별도 근거가 필요하다.
