using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class StaffSpark : MonoBehaviour
{
    [SerializeField] private AnimationCurve _brightness = new AnimationCurve(
        new Keyframe(0f, 0.65f),
        new Keyframe(0.08f, 1f),
        new Keyframe(0.30f, 0.8f),
        new Keyframe(0.5f, 0f));

    private SpriteRenderer _spark;
    private float _startTime;
    private float _startBrightness;
    private float _duration;

    private void Awake()
    {
        _spark = GetComponent<SpriteRenderer>();
        enabled = false;
    }

    public void Pulse()
    {
        if (!gameObject.activeInHierarchy || _brightness.length < 2)
        {
            return;
        }

        // 연속 발동 때 잔광이 갑자기 어두워지거나 더해지지 않게 한다.
        _startBrightness = enabled ? _spark.color.a : 0f;
        _startTime = Time.time;
        _duration = _brightness[_brightness.length - 1].time;
        enabled = true;
        _spark.enabled = true;

        UpdateBrightness(0f);
    }

    private void Update()
    {
        float elapsed = Time.time - _startTime;
        if (elapsed >= _duration)
        {
            enabled = false;
            return;
        }

        UpdateBrightness(elapsed);
    }

    private void UpdateBrightness(float elapsed)
    {
        Color tint = _spark.color;

        float residual = Mathf.Lerp(_startBrightness, 0f, elapsed / _duration);

        tint.a = Mathf.Clamp01(Mathf.Max(residual, _brightness.Evaluate(elapsed)));
        _spark.color = tint;
    }

    private void OnDisable()
    {
        if (_spark != null)
        {
            _spark.enabled = false;
        }
    }
}
