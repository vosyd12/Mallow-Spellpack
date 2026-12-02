using UnityEngine;
using UnityEngine.UI;

internal static class RoundedBarFill
{
    public static void SetAmount(Image image, float amount)
    {
        image.fillAmount = amount;
        if (image.type != Image.Type.Sliced)
        {
            return;
        }

        // 폭을 줄여도 채움 끝의 둥근 모서리가 유지되도록 앵커를 움직인다.
        RectTransform rect = image.rectTransform;
        Vector2 anchor = rect.anchorMax;
        anchor.x = Mathf.Lerp(rect.anchorMin.x, 1f, image.fillAmount);
        rect.anchorMax = anchor;

        // 0%에서도 좌우 여백 때문에 음수 너비가 생기지 않도록 보간한다.
        Vector2 offset = rect.offsetMax;
        float inset = rect.offsetMin.x;
        offset.x = Mathf.Lerp(inset, -inset, image.fillAmount);
        rect.offsetMax = offset;
        image.enabled = image.fillAmount > 0f;
    }
}
