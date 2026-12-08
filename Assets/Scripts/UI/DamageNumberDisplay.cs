using System.Collections;
using TMPro;
using UnityEngine;

public class DamageNumberDisplay : MonoBehaviour
{
    private static DamageNumberDisplay _activeDisplay;

    [SerializeField] 
    private TextMeshPro _labelPrefab;

    [SerializeField, Min(0f)] 
    private float _heightOffset = 0.22f;

    [SerializeField, Min(0.1f)] 
    private float _displayDuration = 0.65f;

    private void OnEnable()
    {
        _activeDisplay = this;
    }

    private void OnDisable()
    {
        if (_activeDisplay == this)
        {
            _activeDisplay = null;
        }
    }

    public static void Show(Vector3 position, int damage)
    {
        if (_activeDisplay == null || 
            _activeDisplay._labelPrefab == null || 
            damage <= 0)
        {
            return;
        }

        _activeDisplay.SpawnNumber(position, damage);
    }

    private void SpawnNumber(Vector3 position, int damage)
    {
        // 대상이 사망해 제거되어도 마지막 피해 숫자는 씬에 잠깐 남는다.
        TextMeshPro label = Instantiate(
            _labelPrefab, position + Vector3.up * _heightOffset,
            Quaternion.identity, transform);

        label.text = damage.ToString();

        StartCoroutine(RemoveNumber(label));
    }

    private IEnumerator RemoveNumber(TextMeshPro label)
    {
        yield return new WaitForSecondsRealtime(_displayDuration);

        Destroy(label.gameObject);
    }
}
