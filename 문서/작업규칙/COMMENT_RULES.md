# C# 주석 작성 규칙

적용 범위는 C# 코드 예시 작성과 기존 주석 검토다.

## 주석 위치와 내용

- 함수 선언 위에 함수의 역할을 한국어 한 줄로 적는다. 버튼이나 애니메이션 이벤트가 함수를 호출하는 경우, 호출 시점이 중요하면 함께 적는다.
- 함수 안에서는 읽는 사람이 **조건 확인 → 데이터 조회 → 상태 변경 → 결과 반영**의 흐름을 따라갈 수 있도록, 해당하는 주요 단계 바로 위에 짧게 적는다. 조건을 왜 확인하는지, 실패하면 어떤 상태가 유지되는지, 성공하면 어느 값과 화면이 바뀌는지 설명한다.
- 조건문 바로 위에 **어떤 경우를 거르는지, 통과하면 무엇을 하는지**를 짧게 적는다. 조기 반환 시 유지되는 상태나 후속 처리가 중요하면 함께 적는다. 여러 검사로 하나의 조건을 만드는 경우에는 공통 목적을 한 주석으로 설명한다.
- 서로 다른 데이터가 같은 ID를 쓰는 경우에는 각 데이터에서 무엇을 가져오는지 적는다. `-1`이 검색 실패를 뜻하거나 빈 ID가 빈 슬롯을 뜻하는 것처럼, 반환값이나 초기값의 의미도 다음 분기를 이해하는 데 필요하면 적는다.
- 코드를 한 줄씩 풀어 쓰는 설명은 생략한다. 동작과 저장 시점이 바뀌면 관련 주석도 함께 갱신한다.

## 변수 주석

- `EnemySpawner.cs`의 생성 위치 설정처럼 조정 가능한 수치 필드는 선언문 오른쪽에 `// `를 붙여 용도를 짧은 한국어 명사구로 적는다. 같은 그룹에서는 공백으로 주석 시작 열을 맞춘다.
- 거리의 기준점, 최소·최대 범위, 단위, 비율처럼 값을 해석하는 데 필요한 정보를 담는다. 기본값을 예시로 적을 때는 Inspector에서 바뀔 수 있음을 고려한다.
- 참조 필드와 지역 변수는 이름만으로 용도가 불분명할 때 같은 형식을 쓴다. 여러 줄이 필요한 계산 근거나 처리 순서는 관련 코드 위에 적는다.

```csharp
[SerializeField, Min(0f)]
private float _playerSafeDistance = 5f;     // 플레이어 최소 안전거리

[SerializeField, Min(0f)]
private float _maxSpawnDistance = 15f;      // 플레이어 기준 최대 생성 거리

[SerializeField, Min(1)]
private int _maxSpawnAttempts = 40;         // 생성 위치 탐색 최대 횟수
```

## 장착 코드 예시

```csharp
// 카드를 슬롯에 놓으면 장착을 확정하고 화면 갱신을 알린다.
public bool TryEquipCard(int slotIndex, string cardId)
{
    // 외곽선을 켤 때와 실제로 놓을 때의 장착 상태가 다를 수 있어 다시 검사한다.
    // 검사에 실패하면 기존 장착을 그대로 유지한다.
    if (!CanEquipCard(slotIndex, cardId))
    {
        return false;
    }

    // 찬 슬롯이면 여기서 장착 ID가 교체된다. 이전 카드는 보유 목록에 남는다.
    _equippedCardIds[slotIndex] = cardId;

    // 슬롯 화면에 갱신을 알린다. 영구 저장은 GAME START에서 처리한다.
    Changed?.Invoke();
    return true;
}
```

## 조건문 주석 예시

```csharp
// 슬롯에서 집은 카드만 해제한다. 보유 목록에서 집은 카드는 슬롯을 바꾸지 않는다.
LobbyCardSlot slot = source.GetComponentInParent<LobbyCardSlot>();
if (slot == null || !source.TryGetComponent(out LobbtyCardDragItem card))
{
    return;
}

// 드래그한 카드가 여전히 해당 슬롯에 장착되어 있을 때만 해제한다.
// 해제에 실패하면 슬롯을 유지하고 미리보기는 기존 복귀 처리를 따른다.
if (!_progression.TryUnequipCard(slot.SlotIndex, card.CardId))
{
    return;
}
```

## 기법 설명 문서

- 사용한 기법의 원리나 적용 이유를 자세히 남길 때는 해당 기능 폴더의 기술 문서에 정리한다. 여러 기능이 공유하는 기법은 `문서/공통/`에서 관리한다.
- 코드에서 설명을 찾기 어려운 경우 해당 위치에 참고 문서의 경로를 한 줄로 남긴다.
