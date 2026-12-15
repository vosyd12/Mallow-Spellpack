using UnityEngine;

// 피격 효과 전용 Animator의 재생과 복구 시점을 관리한다.
public class HitReaction : MonoBehaviour
{
    private static readonly int IdleState =
        Animator.StringToHash("Base Layer.Idle");

    private static readonly int HitState =
        Animator.StringToHash("Base Layer.Hit");

    private static readonly int CriticalHitState =
        Animator.StringToHash("Base Layer.CriticalHit");

    [SerializeField]
    private Animator _effectAnimator;

    [SerializeField]
    private HitEffectVisual _effectVisual;

    private bool _isReady;

    private void Awake()
    {
        if (_effectAnimator == null ||
            _effectVisual == null ||
            _effectAnimator.runtimeAnimatorController == null)
        {
            Debug.LogError(
                "HitReaction의 효과용 Animator와 Visual을 연결해주세요.",
                this);

            enabled = false;
            return;
        }

        _isReady = true;
    }

    private void OnEnable()
    {
        if (!_isReady)
        {
            return;
        }

        _effectAnimator.enabled = true;
        _effectAnimator.Play(IdleState, 0, 0f);

        _effectVisual.ResetEffect();
    }

    // 타격 종류에 맞는 피격 효과를 처음부터 재생한다.
    public void Play(bool isCritical = false)
    {
        // 피격 효과가 준비되지 않았거나 비활성 상태라면 재생하지 않는다.
        if (!_isReady || !isActiveAndEnabled)
        {
            return;
        }

        _effectVisual.SetCritical(isCritical);

        int state = isCritical
            ? CriticalHitState
            : HitState;

        // 치명타 전용 상태가 아직 연결되지 않았다면 기존 피격 모션을 사용한다.
        if (!_effectAnimator.HasState(0, state))
        {
            state = HitState;
        }

        _effectAnimator.Play(state, 0, 0f);
    }

    private void OnDisable()
    {
        // Animation이 초기화한 값을 다시 덮어쓰지 않도록
        // 효과용 Animator를 먼저 중지한다.
        if (_isReady)
        {
            _effectAnimator.enabled = false;
            _effectVisual.ResetEffect();
        }
    }

    public void ResetEffect()
    {
        if (!_isReady)
        {
            return;
        }

        _effectAnimator.Play(IdleState, 0, 0f);
        _effectAnimator.Update(0f);
        _effectVisual.ResetEffect();
    }
}