using UnityEngine;

public class HeldItemEquipMotion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;

    [Header("Animation")]
    [SerializeField, Min(0.01f)]
    private float duration = 0.16f;

    [SerializeField]
    private Vector3 positionOffset =
        new Vector3(0f, -0.12f, -0.04f);

    [SerializeField]
    private Vector3 rotationOffset =
        new Vector3(12f, 0f, -8f);

    [SerializeField, Range(0f, 1f)]
    private float motionIntensity = 1f;

    private Vector3 basePosition;
    private Quaternion baseRotation;

    private CarryableItem currentItem;

    private float elapsed;
    private bool isAnimating;

    private void Awake()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        if (inventory == null)
        {
            Debug.LogError(
                "Missing inventory reference.",
                this
            );

            enabled = false;
            return;
        }

        currentItem = inventory.ActiveItem;
        inventory.Changed += OnInventoryChanged;

        ResetPose();
    }

    private void OnDisable()
    {
        if (inventory != null)
            inventory.Changed -= OnInventoryChanged;

        ResetPose();
    }

    private void OnInventoryChanged()
    {
        CarryableItem nextItem = inventory.ActiveItem;

        if (nextItem == null)
        {
            currentItem = null;
            ResetPose();
            return;
        }

        if (nextItem == currentItem)
            return;

        currentItem = nextItem;

        if (motionIntensity <= 0f)
        {
            ResetPose();
            return;
        }

        elapsed = 0f;
        isAnimating = true;

        ApplyPose(0f);
    }

    private void Update()
    {
        if (!isAnimating)
            return;

        elapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(
            elapsed / Mathf.Max(duration, 0.01f)
        );

        ApplyPose(progress);

        if (progress >= 1f)
            ResetPose();
    }

    private void ApplyPose(float progress)
    {
        float remaining =
            Mathf.Pow(1f - progress, 3f) *
            motionIntensity;

        transform.localPosition =
            basePosition +
            positionOffset * remaining;

        transform.localRotation =
            baseRotation *
            Quaternion.Euler(rotationOffset * remaining);
    }

    private void ResetPose()
    {
        isAnimating = false;
        transform.localPosition = basePosition;
        transform.localRotation = baseRotation;
    }

    public void SetMotionIntensity(float intensity)
    {
        motionIntensity = Mathf.Clamp01(intensity);

        if (motionIntensity <= 0f)
            ResetPose();
    }
}