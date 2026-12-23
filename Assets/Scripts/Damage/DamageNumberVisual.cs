using System;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(TextMeshPro))]
// 도메인 재로드를 꺼도 이전 플레이의 정적 상태가 다음 실행에 남지 않도록 초기화한다.
[Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
public partial class DamageNumberVisual : MonoBehaviour
{
    [Header("피해 숫자 구성 요소")]
    [SerializeField]
    private TextMeshPro _statusLabel;

    [SerializeField]
    private SpriteRenderer _iconRenderer;

    private static System.Random _random = new(); // 피해 숫자를 분산하는 난수 생성기는 플레이마다 새로 만든다.

    private TextMeshPro _damageLabel;
    private DamageNumberStyle _style;

    private Material _defaultDamageMaterial;
    private Material _defaultStatusMaterial;

    private Vector3 _defaultScale;
    private Quaternion _defaultRotation;
    private Vector3 _defaultIconScale;

    private Vector3 _startPosition;
    private Vector3 _moveOffset;
    private Vector3 _layoutOffset;
    private Vector3 _animatedPosition;

    public Vector2 LayoutOffset => _layoutOffset;

    private float _elapsedTime;
    private float _rotationDirection;

    private bool _isPlaying;

    private Action<DamageNumberVisual> _onFinished;

    // 최초 생성 시 재사용에 필요한 기본 설정을 저장한다.
    private void Awake()
    {
        _damageLabel = GetComponent<TextMeshPro>();

        _defaultDamageMaterial =
            _damageLabel.fontSharedMaterial;

        _defaultScale = transform.localScale;
        _defaultRotation = transform.localRotation;

        // 상태 텍스트의 기본 머터리얼을 저장한다.
        if (_statusLabel != null)
        {
            _defaultStatusMaterial =
                _statusLabel.fontSharedMaterial;
        }

        // 아이콘의 기본 크기를 저장한다.
        if (_iconRenderer != null)
        {
            _defaultIconScale =
                _iconRenderer.transform.localScale;
        }
    }

    // 피해 숫자에 전달받은 스타일을 적용하고 연출을 시작한다.
    public void Initialize(
        Vector3 position,
        int damage,
        DamageNumberStyle style,
        Action<DamageNumberVisual> onFinished,
        Action<ParticleSystem, Vector3> playParticle = null)
    {
        // 최초 활성화 시 Awake에서 기본 참조를 준비한다.
        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        _style = style;
        _onFinished = onFinished;

        _startPosition = position;
        _layoutOffset = Vector3.zero;
        _elapsedTime = 0f;
        _isPlaying = true;

        transform.position = _startPosition;
        transform.localScale = _defaultScale;
        transform.localRotation = _defaultRotation;

        InitializeMovement();

        ApplyDamageText(damage);
        _damageLabel.ForceMeshUpdate();
        ApplyStatusText();
        ApplyIcon();

        UpdateVisual(0f);

        // 추가 파티클은 별도의 풀 관리자에 재생을 요청한다.
        if (_style.PlayParticle &&
            _style.ParticlePrefab != null)
        {
            // 파티클 시스템에서 따로 관리한다.
            playParticle?.Invoke(
                _style.ParticlePrefab,
                _startPosition + _style.ParticleOffset);
        }
    }

    // 피해 숫자의 이동 방향과 회전 방향을 결정한다.
    private void InitializeMovement()
    {
        float randomValue =
            (float)_random.NextDouble() * 2f - 1f;

        float horizontalOffset =
            randomValue * _style.HorizontalSpread;

        _moveOffset = new Vector3(
            horizontalOffset,
            _style.RiseHeight,
            0f);

        _rotationDirection =
            randomValue >= 0f ? 1f : -1f;
    }

    // 최종 피해량과 숫자 스타일을 적용한다.
    private void ApplyDamageText(int damage)
    {
        _damageLabel.text = damage.ToString();

        _damageLabel.color = _style.TextColor;
        _damageLabel.fontSize = _style.FontSize;

        // 외곽선 처리
        _damageLabel.fontSharedMaterial =
            _style.FontMaterial != null
                ? _style.FontMaterial
                : _defaultDamageMaterial;
    }

    // 피해 종류에 따른 추가 상태 텍스트를 적용한다.
    private void ApplyStatusText()
    {
        // 상태 텍스트가 없는 프리팹도 사용할 수 있도록 한다.
        if (_statusLabel == null)
        {
            return;
        }

        bool isVisible =
            _style.ShowStatusText &&
            !string.IsNullOrEmpty(_style.StatusText);

        _statusLabel.gameObject.SetActive(isVisible);

        // 상태 텍스트를 사용하지 않으면 설정을 종료한다.
        if (!isVisible)
        {
            return;
        }

        _statusLabel.text = _style.StatusText;
        _statusLabel.color = _style.StatusColor;
        _statusLabel.fontSize = _style.StatusFontSize;

        _statusLabel.fontSharedMaterial =
            _style.StatusMaterial != null
                ? _style.StatusMaterial
                : _defaultStatusMaterial;

        _statusLabel.transform.localPosition =
            _style.StatusOffset;
        _statusLabel.ForceMeshUpdate();
    }

    // 피해 숫자의 우측 끝을 기준으로 상성 아이콘을 배치한다.
    private void ApplyIcon()
    {
        // 아이콘이 없는 프리팹도 사용할 수 있도록 한다.
        if (_iconRenderer == null)
        {
            return;
        }

        bool isVisible =
            _style.ShowIcon &&
            _style.Icon != null;

        _iconRenderer.gameObject.SetActive(isVisible);

        // 아이콘을 사용하지 않으면 설정을 종료한다.
        if (!isVisible)
        {
            return;
        }

        _iconRenderer.sprite = _style.Icon;
        _iconRenderer.color = _style.IconColor;

        _iconRenderer.transform.localScale =
            _defaultIconScale * _style.IconScale;

        // 피해 숫자의 자릿수에 맞게 아이콘 위치를 계산한다.
        float rightEdge =
            _damageLabel.textBounds.max.x;

        _iconRenderer.transform.localPosition =
            new Vector3(
                rightEdge + _style.IconOffset.x,
                _style.IconOffset.y,
                0f);
    }

    // 피해 숫자의 연출 진행 시간을 갱신한다.
    private void Update()
    {
        // 연출 중인 피해 숫자만 갱신한다.
        if (!_isPlaying)
        {
            return;
        }

        // 전투가 일시정지되면 피해 숫자의 이동과 남은 표시 시간도 함께 멈춘다.
        _elapsedTime += Time.deltaTime;

        float duration =
            Mathf.Max(0.01f, _style.DisplayDuration);

        float normalizedTime =
            Mathf.Clamp01(_elapsedTime / duration);

        UpdateVisual(normalizedTime);

        // 연출 시간이 종료되면 풀 반환을 요청한다.
        if (normalizedTime >= 1f)
        {
            Finish();
        }
    }

    // 정규화된 진행 시간에 맞춰 전체 연출을 갱신한다.
    private void UpdateVisual(float normalizedTime)
    {
        UpdateMovement(normalizedTime);
        UpdateScale(normalizedTime);
        UpdateRotation(normalizedTime);
        UpdateAlpha(normalizedTime);
    }

    // 이동 곡선에 따라 피해 숫자를 상승시킨다.
    private void UpdateMovement(float normalizedTime)
    {
        float movement =
            _style.MovementCurve.Evaluate(normalizedTime);

        _animatedPosition = _startPosition + _moveOffset * movement;
        transform.position = _animatedPosition + _layoutOffset;
    }

    // 회전과 크기 변화가 적용된 숫자, 판정 문구, 아이콘의 월드 영역을 합친다.
    public Rect GetDisplayRect()
    {
        Bounds bounds = _damageLabel.renderer.bounds;

        // 현재 타격에서 표시하는 판정 문구만 포함한다.
        if (_statusLabel != null && _statusLabel.gameObject.activeSelf)
        {
            bounds.Encapsulate(_statusLabel.renderer.bounds);
        }

        // 숫자 우측의 상성 아이콘도 화면 안에 유지한다.
        if (_iconRenderer != null && _iconRenderer.gameObject.activeSelf)
        {
            bounds.Encapsulate(_iconRenderer.bounds);
        }

        return Rect.MinMaxRect(
            bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);
    }

    // 화면보다 넓은 긴 피해 숫자만 현재 프레임의 크기를 줄인다.
    public void FitToView(float ratio)
    {
        transform.localScale *= ratio;
    }

    // 연타 분산 위치는 유지하고 화면 경계 보정은 현재 프레임에만 적용한다.
    public void Place(Vector2 separation, Vector2 edgeCorrection)
    {
        _layoutOffset = separation;
        transform.position = _animatedPosition + _layoutOffset + (Vector3)edgeCorrection;
    }

    // 크기 곡선에 따라 피해 숫자의 크기를 변경한다.
    private void UpdateScale(float normalizedTime)
    {
        float scale =
            _style.ScaleCurve.Evaluate(normalizedTime);

        transform.localScale =
            _defaultScale * Mathf.Max(0f, scale);
    }

    // 회전 곡선에 따라 피해 숫자의 기울기를 변경한다.
    private void UpdateRotation(float normalizedTime)
    {
        // 회전 연출을 사용하지 않으면 기본 방향을 유지한다.
        if (!_style.UseRotation)
        {
            return;
        }

        float rotation =
            _style.RotationCurve.Evaluate(normalizedTime);

        float angle =
            rotation *
            _style.RotationAngle *
            _rotationDirection;

        transform.localRotation =
            _defaultRotation *
            Quaternion.Euler(0f, 0f, angle);
    }

    // 피해 숫자와 추가 표시 요소의 투명도를 갱신한다.
    private void UpdateAlpha(float normalizedTime)
    {
        float alpha = Mathf.Clamp01(
            _style.AlphaCurve.Evaluate(normalizedTime));

        _damageLabel.alpha =
            _style.TextColor.a * alpha;

        // 활성화된 상태 텍스트의 투명도를 적용한다.
        if (_statusLabel != null &&
            _statusLabel.gameObject.activeSelf)
        {
            _statusLabel.alpha =
                _style.StatusColor.a * alpha;
        }

        // 활성화된 상성 아이콘의 투명도를 적용한다.
        if (_iconRenderer != null &&
            _iconRenderer.gameObject.activeSelf)
        {
            Color iconColor = _style.IconColor;

            iconColor.a *= alpha;

            _iconRenderer.color = iconColor;
        }
    }

    // 연출을 종료하고 관리자에게 풀 반환을 요청한다.
    private void Finish()
    {
        // 동일한 피해 숫자의 중복 반환을 방지한다.
        if (!_isPlaying)
        {
            return;
        }

        _isPlaying = false;

        Action<DamageNumberVisual> onFinished =
            _onFinished;

        _onFinished = null;

        onFinished?.Invoke(this);
    }

    // 풀 반환 시 이전 피해 숫자의 연출 상태를 초기화한다.
    public void ResetVisual()
    {
        _isPlaying = false;
        _elapsedTime = 0f;

        _style = null;
        _onFinished = null;

        transform.localScale = _defaultScale;
        transform.localRotation = _defaultRotation;

        _damageLabel.text = string.Empty;
        _damageLabel.alpha = 1f;

        _damageLabel.fontSharedMaterial =
            _defaultDamageMaterial;

        // 이전 상태 텍스트가 다음 연출에 남지 않도록 한다.
        if (_statusLabel != null)
        {
            _statusLabel.text = string.Empty;
            _statusLabel.gameObject.SetActive(false);
        }

        // 이전 상성 아이콘을 제거한다.
        if (_iconRenderer != null)
        {
            _iconRenderer.sprite = null;
            _iconRenderer.gameObject.SetActive(false);
        }
    }
}
