using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class PlayerCrosshairFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInteractor interactor;

    [SerializeField]
    private PlayerRomanceIntervention intervention;

    [Header("Colors")]
    [SerializeField] private Color neutralColor =
        new Color32(245, 245, 245, 255);

    [SerializeField] private Color interactionColor =
        new Color32(255, 209, 102, 255);

    [SerializeField] private Color validPlacementColor =
        new Color32(102, 224, 163, 255);

    [SerializeField] private Color blockedPlacementColor =
        new Color32(240, 160, 96, 255);

    [SerializeField] private Color interventionColor =
        new Color32(255, 85, 85, 255);

    [SerializeField] private Color cooldownColor =
        new Color32(154, 164, 177, 255);

    private Image crosshair;
    private Vector2 baseSize;

    private void Awake()
    {
        crosshair = GetComponent<Image>();
        baseSize = crosshair.rectTransform.sizeDelta;

        crosshair.raycastTarget = false;
    }

    private void LateUpdate()
    {
        if (interactor == null ||
            !interactor.isActiveAndEnabled ||
            Cursor.lockState != CursorLockMode.Locked)
        {
            crosshair.enabled = false;
            return;
        }

        crosshair.enabled = true;

        if (intervention != null &&
            intervention.isActiveAndEnabled)
        {
            switch (intervention.CurrentAimState)
            {
                case PlayerRomanceIntervention.AimState.TargetReady:
                    ApplyVisual(interventionColor, 1.75f);
                    return;

                case PlayerRomanceIntervention.AimState.TargetCooldown:
                    ApplyVisual(cooldownColor, 1.75f);
                    return;
            }
        }

        switch (interactor.CurrentAimState)
        {
            case PlayerInteractor.AimState.Interactable:
                ApplyVisual(interactionColor, 1.35f);
                break;

            case PlayerInteractor.AimState.PlacementValid:
                ApplyVisual(validPlacementColor, 1.5f);
                break;

            case PlayerInteractor.AimState.PlacementBlocked:
                ApplyVisual(blockedPlacementColor, 0.8f);
                break;

            default:
                ApplyVisual(neutralColor, 1f);
                break;
        }
    }

    private void ApplyVisual(Color color, float scale)
    {
        if (crosshair.color != color)
            crosshair.color = color;

        Vector2 targetSize = baseSize * scale;

        if (crosshair.rectTransform.sizeDelta != targetSize)
        {
            crosshair.rectTransform.sizeDelta = targetSize;
        }
    }
}