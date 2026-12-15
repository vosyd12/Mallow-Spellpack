using System;
using UnityEngine;

// 피해 종류별 텍스트, 이동, 크기 변화와 추가 효과 설정을 관리한다.
[Serializable]
public class DamageNumberStyle
{
    [Header("피해 숫자 설정")]
    [SerializeField]
    private Color _textColor = Color.black;

    [SerializeField]
    private Material _fontMaterial;

    [SerializeField, Min(0.01f)]
    private float _fontSize = 4f;          // 피해 숫자 기본 글자 크기

    [SerializeField, Min(0.01f)]
    private float _displayDuration = 0.65f; // 피해 숫자 표시 시간(초)

    [Header("상태 텍스트 설정")]
    [SerializeField]
    private bool _showStatusText;

    [SerializeField]
    private string _statusText = string.Empty;

    [SerializeField]
    private Color _statusColor = Color.white;

    [SerializeField]
    private Material _statusMaterial;

    [SerializeField, Min(0.01f)]
    private float _statusFontSize = 2.5f;  // 상태 텍스트 글자 크기

    [SerializeField]
    private Vector2 _statusOffset =
        new Vector2(0f, 0.35f);           // 숫자 중심 기준 상태 텍스트 위치

    [Header("상성 아이콘 설정")]
    [SerializeField]
    private bool _showIcon;

    [SerializeField]
    private Sprite _icon;

    [SerializeField]
    private Color _iconColor = Color.white;

    [SerializeField, Min(0.01f)]
    private float _iconScale = 1f;        // 아이콘 기본 크기 배율

    [SerializeField]
    private Vector2 _iconOffset =
        new Vector2(0.35f, 0f);           // 숫자 우측 끝 기준 아이콘 위치

    [Header("이동 설정")]
    [SerializeField, Min(0f)]
    private float _riseHeight = 0.8f;      // 최대 상승 높이(Unit)

    [SerializeField, Min(0f)]
    private float _horizontalSpread = 0.3f; // 좌우 무작위 이동 범위(Unit)

    [SerializeField]
    private AnimationCurve _movementCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("크기 변화 설정")]
    [SerializeField]
    private AnimationCurve _scaleCurve = new(
        new Keyframe(0f, 0.5f),
        new Keyframe(0.15f, 1.3f),
        new Keyframe(0.3f, 0.9f),
        new Keyframe(0.45f, 1f),
        new Keyframe(1f, 1f));

    [Header("회전 설정")]
    [SerializeField]
    private bool _useRotation;

    [SerializeField, Range(0f, 45f)]
    private float _rotationAngle = 10f;    // 최대 회전 각도(도)

    [SerializeField]
    private AnimationCurve _rotationCurve = new(
        new Keyframe(0f, 1f),
        new Keyframe(0.25f, -0.3f),
        new Keyframe(0.5f, 0f),
        new Keyframe(1f, 0f));

    [Header("투명도 설정")]
    [SerializeField]
    private AnimationCurve _alphaCurve = new(
        new Keyframe(0f, 1f),
        new Keyframe(0.6f, 1f),
        new Keyframe(1f, 0f));

    [Header("추가 파티클 설정")]
    [SerializeField]
    private bool _playParticle;

    [SerializeField]
    private ParticleSystem _particlePrefab;

    [SerializeField]
    private Vector3 _particleOffset;       // 숫자 생성 지점 기준 파티클 위치

    public Color TextColor => _textColor;
    public Material FontMaterial => _fontMaterial;
    public float FontSize => _fontSize;
    public float DisplayDuration => _displayDuration;

    public bool ShowStatusText => _showStatusText;
    public string StatusText => _statusText;
    public Color StatusColor => _statusColor;
    public Material StatusMaterial => _statusMaterial;
    public float StatusFontSize => _statusFontSize;
    public Vector2 StatusOffset => _statusOffset;

    public bool ShowIcon => _showIcon;
    public Sprite Icon => _icon;
    public Color IconColor => _iconColor;
    public float IconScale => _iconScale;
    public Vector2 IconOffset => _iconOffset;

    public float RiseHeight => _riseHeight;
    public float HorizontalSpread => _horizontalSpread;
    public AnimationCurve MovementCurve => _movementCurve;

    public AnimationCurve ScaleCurve => _scaleCurve;

    public bool UseRotation => _useRotation;
    public float RotationAngle => _rotationAngle;
    public AnimationCurve RotationCurve => _rotationCurve;

    public AnimationCurve AlphaCurve => _alphaCurve;

    public bool PlayParticle => _playParticle;
    public ParticleSystem ParticlePrefab => _particlePrefab;
    public Vector3 ParticleOffset => _particleOffset;
}
