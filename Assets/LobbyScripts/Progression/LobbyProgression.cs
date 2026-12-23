using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct OwnedLobbyCard
{
    public string CardId;
    public int Level;
}

public class LobbyProgression : MonoBehaviour
{
    [Serializable]
    private class SaveData
    {
        public int StatVersion;
        public int[] StatLevels = new int[StatCount];
        public List<OwnedLobbyCard> OwnedCards = new();
        public string[] EquippedIds = new string[3];
    }

    // 카드 목록과 확정 스탯을 잔여 포인트와 같은 저장 호출로 기록한다.
    private void Persist()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_save));
        PlayerPrefs.Save();
    }
    private const int UpgradeCost = 10;
    private const int DrawCost = 5;
    private const int MaxCardLevel = 10;
    private const int DrawCount = 3;
    private const int StatCount = 7;
    private const int CurrentStatVersion = 1;
    private const string SaveKey = "Lobby.Progression";
    private const string LegacyHPKey = "Lobby.MaxHPUpgradeCount";
    private const string VerificationKey = "Lobby.VerificationPoints.V1"; // 같은 저장 데이터의 중복 지급을 막는 키

    [SerializeField, Min(0), Tooltip("검증 빌드에서 한 번 보장할 잔액입니다. 배포 전에는 0으로 설정합니다.")]
    private int _verificationPoints; // 0이면 지급하지 않고 양수이면 부족한 포인트만 채운다.

    [SerializeField] 
    private int _baseMaxHP = 100;

    [SerializeField] 
    private float _baseMoveSpeed = 6f;

    [SerializeField, Range(0f, 1f)] 
    private float _baseCriticalChance;

    [SerializeField, Min(1f)] 
    private float _baseCriticalMultiplier = 1.5f;

    [SerializeField] 
    private List<LobbyCardDefinition> _cardDefinitions = new();

    private SaveData _save;
    private readonly int[] _draftLevels = new int[StatCount];
    private readonly string[] _equippedCardIds = new string[3];
    private LobbyCardInfo[] _candidates;

    public IReadOnlyList<OwnedLobbyCard> OwnedCards => _save.OwnedCards;
    public int PointBalance => PermanentUpgradePoints.Balance;
    public int PendingCost { get; private set; }
    public int AvailablePoints => Mathf.Max(0, PointBalance - PendingCost);
    public int StatUpgradeCost => UpgradeCost;
    public int CardDrawCost => DrawCost;
    public bool IsChoosingCard => _candidates != null;
    public bool HasDrawPool => GetEligibleCards().Count >= DrawCount;
    public event Action Changed;
    public event Action<int> PointsSpent;

    // 보유 목록에서 ID를 검색한다. 아직 획득하지 않았다면 -1을 반환한다.
    private int FindOwnedCard(string cardId) => 
        _save.OwnedCards.FindIndex(card => card.CardId == cardId);

    // 슬롯에 닿기 전 전달된 번호가 실제 장착 칸 번호인지 확인한다.
    private bool IsSlotIndex(int index) => 
        index >= 0 && index < _equippedCardIds.Length;

    public bool CanUpgradeStat(PlayerStat stat) =>
    !IsChoosingCard && GetStatIndex(stat) >= 0 && AvailablePoints >= UpgradeCost;

    // 로비 진입 시 저장된 성장 정보를 불러온다.
    private void Awake()
    {
        string saved = PlayerPrefs.GetString(SaveKey, "");
        _save = string.IsNullOrEmpty(saved) ? null : JsonUtility.FromJson<SaveData>(saved);

        if (_save == null)
        {
            _save = new SaveData { StatVersion = CurrentStatVersion };
            // 기존 체력 강화만 있던 저장에서도 사용한 포인트와 강화 횟수를 보존한다.
            _save.StatLevels[(int)PlayerStat.MaxHP] = PlayerPrefs.GetInt(LegacyHPKey);
        }

        bool needsStatMigration = _save.StatVersion == 0;
        if (needsStatMigration)
        {
            // 기존 저장에서 최대 체력과 이동속도만 같은 칸으로 옮긴다.
            int[] previousLevels = _save.StatLevels;
            _save.StatLevels = new int[StatCount];
            if (previousLevels != null)
            {
                Array.Copy(previousLevels, _save.StatLevels, Math.Min(previousLevels.Length, 2));
            }

            _save.StatVersion = CurrentStatVersion;
        }

        Array.Resize(ref _save.StatLevels, StatCount);
        _save.OwnedCards ??= new List<OwnedLobbyCard>();
        Array.Resize(ref _save.EquippedIds, _equippedCardIds.Length);
        Array.Copy(_save.EquippedIds, _equippedCardIds, _equippedCardIds.Length);

        if (needsStatMigration)
        {
            Persist();
        }
    }

    // 모든 로비 UI가 잔액 변경을 구독한 뒤 빌드에서만 검증용 포인트를 한 번 지급한다.
    private void Start()
    {
        // 로비 재진입이나 앱 재시작으로 이미 사용한 포인트가 다시 채워지지 않게 한다.
        if (Application.isEditor || _verificationPoints <= 0 || PlayerPrefs.HasKey(VerificationKey))
        {
            return;
        }

        // 기존 잔액이 충분해도 첫 방문으로 기록하고 잔액과 강화 내역은 보존한다.
        PlayerPrefs.SetInt(VerificationKey, 1);
        int missing = _verificationPoints - PointBalance; // 목표 잔액까지 부족한 포인트 수
        if (missing <= 0)
        {
            PlayerPrefs.Save();
            return;
        }

        // Add에서 잔액과 지급 기록을 함께 저장한 후 표시와 구매 가능 상태를 갱신한다.
        PermanentUpgradePoints.Add(missing);
        Changed?.Invoke();
    }

    // 강화 창에서는 카드 효과를 뺀 직접 강화 수치와 임시 변경만 미리 보여준다.
    public PlayerState PreviewStats => new PlayerState
    {
        MaxHP = _baseMaxHP + GetLevel(PlayerStat.MaxHP) * 10,

        MoveSpeed = _baseMoveSpeed + GetLevel(PlayerStat.MoveSpeed) * 0.1f,
        AttackPower = GetLevel(PlayerStat.AttackPower),

        Defense = GetLevel(PlayerStat.Defense),
        HpRegeneration = 
            GetLevel(PlayerStat.HpRegeneration),

        EvasionChance = 
            Mathf.Clamp01(GetLevel(PlayerStat.EvasionChance) * 0.01f),
        LifeSteal = 
            GetLevel(PlayerStat.LifeSteal) * 0.01f,

        CriticalChance = _baseCriticalChance,
        CriticalMultiplier = _baseCriticalMultiplier
    };

    // 기존 씬의 폐지 행 번호 2~4는 강화 저장 칸으로 사용하지 않는다.
    private static int GetStatIndex(PlayerStat stat) => ((int)stat) switch
    {
        0 or 1 => (int)stat,
        >= (int)PlayerStat.AttackPower and <= (int)PlayerStat.LifeSteal => (int)stat - 3,
        _ => -1
    };

    // 미리보기에는 저장된 횟수와 이번 창에서 올린 횟수를 합산한다.
    private int GetLevel(PlayerStat stat)
    {
        int index = GetStatIndex(stat);
        return index >= 0 ? _save.StatLevels[index] + _draftLevels[index] : 0;
    }

    // 마이너스 버튼은 아직 저장하지 않은 증가분만 낮출 수 있다.
    public bool CanLowerStat(PlayerStat stat)
    {
        int index = GetStatIndex(stat);
        return !IsChoosingCard && index >= 0 && _draftLevels[index] > 0;
    }

    // 포인트를 차감하기 전에 현재 창의 임시 강화량을 조정한다.
    public void ChangeDraft(PlayerStat stat, int direction)
    {
        bool canChange = direction switch
        {
            1 => CanUpgradeStat(stat),
            -1 => CanLowerStat(stat),
            _ => false
        };
        if (!canChange)
        {
            return;
        }

        _draftLevels[GetStatIndex(stat)] += direction;
        PendingCost += direction * UpgradeCost;

        Changed?.Invoke();
    }

    // 강화 저장 버튼은 포인트와 직접 강화만 확정한다. 장착 칸은 출전 시 저장한다.
    public bool SaveUpgrades() => SaveProgress(false);

    // 되돌리기 버튼은 미리보기에서 이번에 올린 강화만 지운다.
    public void UndoUpgrades()
    {
        if (IsChoosingCard || 
            PendingCost == 0)
        {
            return;
        }

        ClearDraft();
        Changed?.Invoke();
    }

    // 게임 시작 시 미저장 강화와 현재 장착 구성을 함께 확정한다.
    public bool SaveForRun(out PlayerState stats)
    {
        stats = default;

        if (!SaveProgress(true))
        {
            return false;
        }

        stats = PreviewStats;

        for (int i = 0; i < _equippedCardIds.Length; i++)
        {
            if (TryGetEquippedCard(i, 
                 out LobbyCardDefinition definition, out int level))
            {
                ApplyCard(ref stats, definition.Info, level);
            }
        }

        stats.CriticalChance = Mathf.Clamp01(stats.CriticalChance);

        return true;
    }

    // 직접 강화가 반영된 수치에 장착 카드의 레벨당 보너스를 적용한다.
    private static void ApplyCard(ref PlayerState stats, LobbyCardInfo card, int level)
    {
        float bonus = card.BonusPerLevel * level;

        switch (card.Effect)
        {
            case LobbyCardEffect.SkillDamage:
                // 최종 스킬 피해 계수에 카드 보너스를 곱한 뒤 보너스 필드 형식으로 저장한다.
                stats.SkillDamageBonus = (1f + stats.SkillDamageBonus) * (1f + bonus) - 1f;
                break;

            case LobbyCardEffect.CriticalChance:
                stats.CriticalChance += bonus;
                break;

            case LobbyCardEffect.CriticalDamage:
                stats.CriticalMultiplier *= 1f + bonus;
                break;

            case LobbyCardEffect.ElementDamage:
                stats.ElementDamage.AddBonus(card.Element, bonus);
                break;
            case LobbyCardEffect.CooldownReduction:
                stats.CooldownReduction += bonus;
                break;
            case LobbyCardEffect.AreaOfEffect:
                stats.AreaBonus += bonus;
                break;
            case LobbyCardEffect.EffectDuration:
                stats.DurationBonus += bonus;
                break;
            case LobbyCardEffect.ProjectileSpeed:
                stats.ProjectileSpeedBonus += bonus;
                break;
            case LobbyCardEffect.PickupRadius:
                stats.PickupRadiusBonus += bonus;
                break;
            case LobbyCardEffect.ExperienceGain:
                stats.ExperienceGainBonus += bonus;
                break;
            case LobbyCardEffect.KnockbackPower:
                stats.KnockbackBonus += bonus;
                break;
            case LobbyCardEffect.ScoreMultiplier:
                stats.ScoreBonus += bonus;
                break;
        }
    }

    // 유효한 변경만 포인트와 같은 시점에 저장한다.
    private bool SaveProgress(bool includeEquipment)
    {
        // 임시 강화가 초기화되기 전에 실제 결제할 금액을 보관한다.
        int spent = PendingCost;

        if (IsChoosingCard || 
            (PendingCost > 0 && !PermanentUpgradePoints.TrySpend(PendingCost)))
        {
            return false;
        }

        for (int i = 0; i < _draftLevels.Length; i++)
        {
            _save.StatLevels[i] += _draftLevels[i];
        }

        ClearDraft();

        if (includeEquipment)
        {
            Array.Copy(_equippedCardIds, _save.EquippedIds, _equippedCardIds.Length);
        }

        Persist();
        Changed?.Invoke();

        if(spent > 0)
        {
            PointsSpent?.Invoke(spent);
        }

        return true;
    }

    // 저장하거나 되돌린 시점부터 임시 강화량과 비용을 0부터 다시 센다.
    private void ClearDraft()
    {
        Array.Clear(_draftLevels, 0, _draftLevels.Length);
        PendingCost = 0;
    }

    // Inspector에서 등록한 정의를 보유 카드와 같은 ID로 찾는다.
    public bool TryGetCardDefinition(string cardId, 
                                     out LobbyCardDefinition definition)
    {
        definition = _cardDefinitions.Find(
            card => card != null && 
            card.Info.Id == cardId);

        return definition != null;
    }

    // 한 카드가 두 슬롯에서 동시에 효과를 내지 않는지 검사한다.
    public bool CanEquipCard(int index, string cardId)
    {
        return !IsChoosingCard && 
            IsSlotIndex(index) && 
            !string.IsNullOrEmpty(cardId) &&
            Array.IndexOf(_equippedCardIds, cardId) < 0 &&
            FindOwnedCard(cardId) >= 0 && TryGetCardDefinition(cardId, out _);
    }

    // 빈 슬롯을 채우거나 기존 장착을 교체한다. 이전 카드는 보유 목록에 남는다.
    public bool TryEquipCard(int index, string cardId)
    {
        if (!CanEquipCard(index, cardId))
        {
            return false;
        }

        _equippedCardIds[index] = cardId;
        Changed?.Invoke();

        return true;
    }

    // 드래그한 장착 카드를 다른 슬롯으로 이동하거나 맞바꿀 수 있는지 확인한다.
    public bool CanMoveEquippedCard(int sourceIndex, int targetIndex, string cardId)
    {
        // 뽑기 중이거나 슬롯 번호가 잘못됐으면 장착 상태를 바꾸지 않는다.
        if (IsChoosingCard ||
            !IsSlotIndex(sourceIndex) ||
            !IsSlotIndex(targetIndex) ||
            sourceIndex == targetIndex)
        {
            return false;
        }

        // 내려놓는 순간에도 출발 슬롯에 드래그한 카드가 있어야 한다.
        return !string.IsNullOrEmpty(cardId) &&
            _equippedCardIds[sourceIndex] == cardId;
    }

    // 빈 슬롯에는 카드를 옮기고, 찬 슬롯이면 두 카드의 위치를 맞바꾼다.
    public bool TryMoveEquippedCard(int sourceIndex, int targetIndex, string cardId)
    {
        // 외곽선을 표시한 뒤 상태가 달라질 수 있어 드롭 시점에 다시 검사한다.
        if (!CanMoveEquippedCard(sourceIndex, targetIndex, cardId))
        {
            return false;
        }

        // 빈 슬롯의 ID는 비어 있으므로 이동 후 출발 슬롯도 비게 된다.
        string targetCardId = _equippedCardIds[targetIndex];
        _equippedCardIds[sourceIndex] = targetCardId;
        _equippedCardIds[targetIndex] = cardId;

        // 두 슬롯의 변경을 확정한 뒤 화면에 한 번만 알린다.
        Changed?.Invoke();

        return true;
    }

    // 슬롯에서 시작한 카드의 ID가 일치할 때만 장착을 해제한다.
    public bool TryUnequipCard(int index, string cardId)
    {
        if (IsChoosingCard || 
            !IsSlotIndex(index) || 
            string.IsNullOrEmpty(cardId) ||
            _equippedCardIds[index] != cardId)
        {
            return false;
        }

        _equippedCardIds[index] = null;
        Changed?.Invoke();

        return true;
    }

    // 슬롯 UI에 필요한 정의와 현재 보유 레벨을 함께 조회한다.
    public bool TryGetEquippedCard(int index, 
        out LobbyCardDefinition definition, out int level)
    {
        definition = null;
        level = 0;

        if (!IsSlotIndex(index) || 
            string.IsNullOrEmpty(_equippedCardIds[index]))
        {
            return false;
        }

        string id = _equippedCardIds[index];
        int ownedIndex = FindOwnedCard(id);

        if (ownedIndex < 0 || 
            !TryGetCardDefinition(id, out definition))
        {
            return false;
        }

        level = _save.OwnedCards[ownedIndex].Level;

        return true;
    }

    // 버튼을 누를 때 5포인트를 즉시 차감하고 서로 다른 후보 3장을 뽑는다.
    public bool TryBeginCardDraw(out LobbyCardInfo[] candidates)
    {
        candidates = Array.Empty<LobbyCardInfo>();

        if (IsChoosingCard ||
            AvailablePoints < DrawCost)
        {
            return false;
        }

        List<LobbyCardInfo> pool = GetEligibleCards();

        if (pool.Count < DrawCount || 
            !PermanentUpgradePoints.TrySpend(DrawCost))
        {
            return false;
        }

        // 뽑힌 카드는 현재 후보군에서 제거해 같은 ID가 두 번 나오지 않게 한다.
        _candidates = new LobbyCardInfo[DrawCount];

        for (int i = 0; i < DrawCount; i++)
        {
            int index = UnityEngine.Random.Range(0, pool.Count);

            _candidates[i] = pool[index];

            pool.RemoveAt(index);
        }

        PlayerPrefs.Save();
        candidates = (LobbyCardInfo[])_candidates.Clone();
        Changed?.Invoke();
        PointsSpent?.Invoke(DrawCost);

        return true;
    }

    // 카드 한 장을 확정한다. 중복 획득은 기존 카드의 레벨만 올린다.
    public bool TryChooseDrawCard(int index)
    {
        if (_candidates == null || 
            index < 0 || 
            index >= _candidates.Length)
        {
            return false;
        }

        string id = _candidates[index].Id;
        int ownedIndex = FindOwnedCard(id);

        if (ownedIndex < 0)
        {
            _save.OwnedCards.Add(new OwnedLobbyCard { CardId = id, Level = 1 });
        }

        else
        {
            OwnedLobbyCard card = _save.OwnedCards[ownedIndex];

            card.Level = Mathf.Min(MaxCardLevel, card.Level + 1);

            _save.OwnedCards[ownedIndex] = card;
        }

        _candidates = null;
        Persist();
        Changed?.Invoke();

        return true;
    }

    // 서로 다른 ID의 유효한 정의와 레벨 10 미만의 카드만 후보로 모은다.
    private List<LobbyCardInfo> GetEligibleCards()
    {
        var pool = new List<LobbyCardInfo>();
        var seen = new HashSet<string>();

        foreach (LobbyCardDefinition definition in _cardDefinitions)
        {
            if (definition == null || 
                string.IsNullOrEmpty(definition.Info.Id) || 
                !seen.Add(definition.Info.Id))
            {
                continue;
            }

            int ownedIndex = FindOwnedCard(definition.Info.Id);

            if (ownedIndex < 0 || 
                _save.OwnedCards[ownedIndex].Level < MaxCardLevel)
            {
                pool.Add(definition.Info);
            }
        }

        return pool;
    }


#if UNITY_EDITOR
    // 테스트 잔액을 저장하고 로비 UI에 변경을 알린다.
    public void SetTestPointBalance(int amount)
    {
        PermanentUpgradePoints.SetTestBalance(amount);
        Changed?.Invoke();
    }
#endif
}
