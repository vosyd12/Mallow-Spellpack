using UnityEngine;

[ExecuteAlways]
// Animator가 설정한 피격 강도와 영역을 스프라이트 셰이더에 전달한다.
public class HitEffectVisual : MonoBehaviour
{
    private static readonly int HitColorId =
        Shader.PropertyToID("_HitColor");

    private static readonly int HitAmountId =
        Shader.PropertyToID("_HitAmount");

    private static readonly int HitWorldToAreaId =
        Shader.PropertyToID("_HitWorldToArea");

    private static readonly int RimWidthId =
        Shader.PropertyToID("_HitRimWidth");

    private static readonly int CenterStrengthId =
        Shader.PropertyToID("_HitCenterStrength");

    // 몸 얼굴 장식Renderer를 찾을 범위
    [SerializeField, Header("대상")]
    private Transform _visualRoot;

    // 아티스트 기준 피격색 중심 크기
    [SerializeField]
    private Transform _hitArea;

    // Animation이 조절하는 피격 강도
    [Header("Animation에서 조절할 값")]
    [SerializeField, Range(0f, 1f)]
    private float _hitAmount;

    [Header("치명타 피격 효과")]
    [SerializeField, ColorUsage(true, true)]
    private Color _criticalHitColor =
    new Color(2f, 1.35f, 0.35f, 1f);

    [SerializeField, Min(0f)]
    private float _criticalRimWidth = 0.8f;        // 치명타 외곽 발광 폭

    [SerializeField, Range(0f, 1f)]
    private float _criticalCenterStrength = 0.9f; // 치명타 중심부 발광 강도

    // 피격색
    [SerializeField]
    private Color _hitColor = new Color(1f, 0.4f, 0.4f, 1f);

    // 외곽에서 안쪽으로 색이 퍼지는 범위
    [SerializeField, Range(0.01f, 1f)]
    private float _rimWidth = 0.6f;

    // 중심에 남길 색상 강도
    [SerializeField, Range(0f, 1f)]
    private float _centerStrength = 0.12f;

    private SpriteRenderer[] _renderers;
    private Transform _cachedRoot;
    private MaterialPropertyBlock _propertyBlock;
    private bool _wasVisible;
    private bool _isCritical;

    // 최초 표시 시 모든 슬라임에 같은 피격 속성 구성을 적용해 렌더링 묶음을 유지한다.
    private void OnEnable()
    {
        Apply(_hitAmount, true);
    }

    private void LateUpdate()
    {
        // 피격 중과 효과가 끝나는 순간에만 전달한다.
        if (_hitAmount <= 0f && !_wasVisible)
        {
            return;
        }

        Apply(_hitAmount);
    }

    private bool Prepare()
    {
        if (_visualRoot == null)
        {
            return false;
        }

        if (_propertyBlock == null)
        {
            _propertyBlock = new MaterialPropertyBlock();
        }

        if (_renderers == null || _cachedRoot != _visualRoot)
        {
            _renderers =
                _visualRoot.GetComponentsInChildren<SpriteRenderer>(true);

            _cachedRoot = _visualRoot;
        }

        return true;
    }

    // amount는 클립이 요청한 피격 밝기다. 0으로 돌아오는 첫 프레임에만 복구한다.
    // initialize가 참이면 아직 피격되지 않은 파츠에도 기본 속성을 한 번 전달한다.
    private void Apply(float amount, bool initialize = false)
    {
        // 이미 기본 밝기라면 같은 블록을 반복해서 설정하지 않는다.
        if (!initialize && Application.isPlaying && amount <= 0f && !_wasVisible)
        {
            return;
        }

        if (!Prepare())
        {
            return;
        }

        amount = Mathf.Clamp01(amount);

        // 영역이 연결되지 않았다면 효과를 표시하지 않는다.
        if (_hitArea == null)
        {
            amount = 0f;
        }

        Matrix4x4 worldToArea = _hitArea != null
            ? _hitArea.worldToLocalMatrix
            : Matrix4x4.identity;

        // 현재 타격 종류에 맞는 색상과 발광 강도를 선택한다.
        Color hitColor = _isCritical
            ? _criticalHitColor
            : _hitColor;

        float rimWidth = _isCritical
            ? _criticalRimWidth
            : _rimWidth;

        float centerStrength = _isCritical
            ? _criticalCenterStrength
            : _centerStrength;

        foreach (SpriteRenderer renderer in _renderers)
        {
            // 제거되었거나 연결되지 않은 렌더러는 제외한다.
            if (renderer == null)
            {
                continue;
            }

            renderer.GetPropertyBlock(_propertyBlock);

            // Animator에서 전달받은 현재 피격 강도를 적용한다.
            _propertyBlock.SetFloat(HitAmountId, amount);

            // 일반 피격과 치명타에 따라 선택된 색상을 적용한다.
            _propertyBlock.SetColor(HitColorId, hitColor);

            // 월드 좌표를 피격 효과 영역의 로컬 좌표로 변환한다.
            _propertyBlock.SetMatrix(HitWorldToAreaId, worldToArea);

            // 외곽에서 안쪽으로 퍼지는 발광 범위를 설정한다.
            _propertyBlock.SetFloat(
                RimWidthId,
                Mathf.Clamp(rimWidth, 0.01f, 1f));

            // 몸체 중심부에 적용할 발광 강도를 설정한다.
            _propertyBlock.SetFloat(
                CenterStrengthId,
                Mathf.Clamp01(centerStrength));

            renderer.SetPropertyBlock(_propertyBlock);
        }

        _wasVisible = amount > 0f;
    }

    // 기존 피격 강도와 치명타 상태를 초기화한다.
    public void ResetEffect()
    {
        _isCritical = false;
        _hitAmount = 0f;

        Apply(0f);
    }

    private void OnDisable()
    {
        Apply(0f);
    }

    // 편집기의 클립 미리보기만 즉시 반영한다. 전투에서는 이동이 끝난 LateUpdate에서 한 번 적용한다.
    private void OnDidApplyAnimationProperties()
    {
        if (!Application.isPlaying && isActiveAndEnabled)
        {
            Apply(_hitAmount);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (_hitArea == null)
        {
            return;
        }

        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;

        Gizmos.matrix = _hitArea.localToWorldMatrix;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(1f, 1f, 0f));

        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }

    // 다음 피격 연출에 사용할 발광 설정을 선택한다.
    public void SetCritical(bool isCritical)
    {
        _isCritical = isCritical;
    }
}
