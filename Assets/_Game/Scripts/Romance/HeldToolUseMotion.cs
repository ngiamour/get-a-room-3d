using UnityEngine;

public class HeldToolUseMotion : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInventory inventory;

    [SerializeField]
    private PlayerRomanceIntervention intervention;

    [Header("Accessibility")]
    [SerializeField, Range(0f, 1f)]
    private float motionIntensity = 1f;

    private Vector3 basePosition;
    private Quaternion baseRotation;

    private CarryableItem animatedItem;
    private ToolUseMotionProfile activeMotion;

    private float elapsed;

    private void Awake()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
    }

    private void OnEnable()
    {
        if (inventory == null || intervention == null)
        {
            Debug.LogError(
                "Missing tool motion references.",
                this
            );

            enabled = false;
            return;
        }

        intervention.ToolUsed += OnToolUsed;
        inventory.Changed += OnInventoryChanged;

        ResetPose();
    }

    private void OnDisable()
    {
        if (intervention != null)
            intervention.ToolUsed -= OnToolUsed;

        if (inventory != null)
            inventory.Changed -= OnInventoryChanged;

        ResetPose();
    }

    private void OnToolUsed(
        InterventionTool tool,
        CustomerAgent customer,
        PlayerRomanceIntervention.InterventionOutcome outcome)
    {
        if (tool == null ||
            tool.UseMotion == null ||
            motionIntensity <= 0f)
            return;

        CarryableItem item = inventory.ActiveItem;

        if (item == null ||
            item.GetComponent<InterventionTool>() != tool)
            return;

        animatedItem = item;
        activeMotion = tool.UseMotion;
        elapsed = 0f;

        ApplyPose(0f);
    }

    private void OnInventoryChanged()
    {
        if (activeMotion != null &&
            inventory.ActiveItem != animatedItem)
        {
            ResetPose();
        }
    }

    private void LateUpdate()
    {
        if (activeMotion == null)
            return;

        if (animatedItem == null ||
            inventory.ActiveItem != animatedItem ||
            !intervention.isActiveAndEnabled ||
            Cursor.lockState != CursorLockMode.Locked ||
            motionIntensity <= 0f)
        {
            ResetPose();
            return;
        }

        elapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(
            elapsed /
            Mathf.Max(activeMotion.Duration, 0.01f)
        );

        ApplyPose(progress);

        if (progress >= 1f)
            ResetPose();
    }

    private void ApplyPose(float progress)
    {
        float amount =
            activeMotion.Evaluate(progress) *
            motionIntensity;

        transform.localPosition =
            basePosition +
            activeMotion.PositionOffset * amount;

        transform.localRotation =
            baseRotation *
            Quaternion.Euler(
                activeMotion.RotationOffset * amount
            );
    }

    private void ResetPose()
    {
        activeMotion = null;
        animatedItem = null;
        elapsed = 0f;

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