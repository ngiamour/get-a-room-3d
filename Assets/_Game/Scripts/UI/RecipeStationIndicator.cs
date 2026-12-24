using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RecipeStationIndicator : MonoBehaviour
{
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private Image progressFill;

    public void Show(
        string status,
        float progress,
        Color color)
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (statusText.text != status)
            statusText.text = status;

        RectTransform rect = progressFill.rectTransform;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(
            Mathf.Clamp01(progress), 1f
        );

        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        progressFill.color = color;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}