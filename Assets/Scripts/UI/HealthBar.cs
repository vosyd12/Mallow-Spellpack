using UnityEngine;
using UnityEngine.UI;

// 현재 체력을 표시하고 피해 직전의 잔상이 천천히 줄어들도록 갱신한다.
public class HealthBar : MonoBehaviour
{
    [SerializeField]
    private Image _fill;       // 실질적인 바 게이지
    [SerializeField]
    private Image _damageFill; // 잔상에 대한 바게이지
    [SerializeField, Min(0f)]
    private float _holdAfterDamage = 0.35f; // 잔산 바가 실제 체력을 따라잡은 뒤 표시를 유지하는 시간

    [SerializeField]
    private GameObject _visualRoot;

    [SerializeField]
    private float _damageDelay = 0.2f;

    [SerializeField]    // 데미지 잔상바가 사라지는 속도
    private float _damageSpeed = 1f;

    private float _delayTimer;
    private float _holdTimer;

    private void OnEnable()
    {
        Hide();
    }

    private void Update()
    {
        if (!_visualRoot.activeSelf)
        {
            return;
        }

        if (_delayTimer > 0f)
        {
            _delayTimer -= Time.deltaTime;
            return;
        }

        if (_damageFill.fillAmount > _fill.fillAmount)
        {
            float ratio = Mathf.MoveTowards(
                _damageFill.fillAmount,
                _fill.fillAmount,
                _damageSpeed * Time.deltaTime);
            RoundedBarFill.SetAmount(_damageFill, ratio);
            return;
        }

        _holdTimer -= Time.deltaTime;
        if (_holdTimer <= 0f)
        {
            Hide();
        }
    }

    // 생성·부활·최대 체력 변경 시 현재 표시 상태에서 체력값을 맞춘다.
    public void SetHealth(int currentHP, int maxHP)
    {
        float ratio = GetHealthRatio(currentHP, maxHP);

        RoundedBarFill.SetAmount(_fill, ratio);
        RoundedBarFill.SetAmount(_damageFill, ratio);

        _delayTimer = 0f;
    }

    private static float GetHealthRatio(int hp, int maxHP)
    {
        return maxHP > 0 ? Mathf.Clamp01((float)hp / maxHP) : 0f;
    }

    public void Hide()
    {
        _visualRoot.SetActive(false);
        _delayTimer = 0f;
        _holdTimer = 0f;
    }

    public void ShowDamage(
        int previousHP,
        int currentHP,
        int maxHP,
        DamageResult? result = null)
    {
        if (currentHP >= previousHP)
        {
            return;
        }

        // 연속 피격 시 아직 줄어드는 중인 잔상에서 이어간다.
        float previousRatio = GetHealthRatio(previousHP, maxHP);

        float trailRatio = _visualRoot.activeSelf
            ? Mathf.Max(_damageFill.fillAmount, previousRatio)
            : previousRatio;

        RoundedBarFill.SetAmount(_damageFill, trailRatio);
        RoundedBarFill.SetAmount(_fill, GetHealthRatio(currentHP, maxHP));

        _delayTimer = _damageDelay;
        _holdTimer = _holdAfterDamage;
        _visualRoot.SetActive(true);

        // 실제 감소한 체력만 표시하고 치명타와 상성 정보를 함께 전달한다.
        DamageNumberDisplay.Show(
            _fill.rectTransform.parent.position,
            previousHP - currentHP,
            result);
    }
}