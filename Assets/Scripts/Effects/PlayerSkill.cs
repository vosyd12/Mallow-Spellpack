
using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Player))]
// 등록된 스킬의 자동 시전을 검사하고 카드 획득·강화와 슬롯 순서를 관리한다.
public class PlayerSkill : MonoBehaviour
{
    private const float AutoCastCheckInterval = 0.1f;
    private const int MaxLearnedSkills = 5;

    // 카드에 등장할 수 있는 스킬을 Inspector에서 등록한다.
    [SerializeField] 
    private SkillBehaviour[] _skills = Array.Empty<SkillBehaviour>();

    [SerializeField] 
    private EnemySpawner _enemySpawner;

    private Player _player;
    private StaffSpark _staffSpark;
    private float _nextAutoCastCheckTime;

    private readonly List<SkillBehaviour> _learnedSkills = new();

    private void Awake()
    {
        _player = GetComponent<Player>();
        _staffSpark = GetComponentInChildren<StaffSpark>(true);
    }

    // 전투 중 자동 시전 검사 시점에 사용할 수 있는 스킬을 찾는다.
    private void Update()
    {
        // 설정창을 연 상태에서 준비된 스킬이 새로 발동하지 않게 한다.
        if (Time.timeScale <= 0f || !_player.CanAct ||
            _player.IsLevelUpCardOpen ||
            Time.time < _nextAutoCastCheckTime)
        {
            return;
        }

        _nextAutoCastCheckTime = Time.time + AutoCastCheckInterval;

        bool castSucceeded = false;
        foreach (SkillBehaviour skill in _skills)
        {
            if (skill != null)
            {
                // 먼저 성공한 스킬이 있어도 나머지 시전은 모두 검사한다.
                castSucceeded |= skill.TryAutoCast(_player, _enemySpawner);
            }
        }

        if (castSucceeded && _staffSpark != null)
        {
            _staffSpark.Pulse();
        }
    }

    public void GetCardCandidates(List<SkillBehaviour> candidates)
    {
        candidates.Clear();

        foreach (SkillBehaviour skill in _skills)
        {
            if (CanOfferCard(skill))
            {
                candidates.Add(skill);
            }
        }
    }

    private bool CanOfferCard(SkillBehaviour skill)
    {
        // 슬롯이 가득 차면 보유 스킬의 강화 카드만 허용한다.
        return skill != null &&
               skill.CanChooseCard &&
               (skill.IsLearned || _learnedSkills.Count < MaxLearnedSkills);
    }

    public SkillBehaviour GetLearnedSkill(int slotIndex)
    {
        return slotIndex >= 0 && slotIndex < _learnedSkills.Count
            ? _learnedSkills[slotIndex]
            : null;
    }

    public bool TryChooseSkill(SkillBehaviour skill)
    {
        if (!_player.IsLevelUpCardOpen ||
            !CanOfferCard(skill) ||
            Array.IndexOf(_skills, skill) < 0)
        {
            return false;
        }

        bool isFirstChoice = !skill.IsLearned;

        if (!skill.TryChooseCard())
        {
            return false;
        }

        // 강화한 스킬은 기존 슬롯에 유지한다.
        if (isFirstChoice)
        {
            _learnedSkills.Add(skill);
        }

        return true;
    }
}
