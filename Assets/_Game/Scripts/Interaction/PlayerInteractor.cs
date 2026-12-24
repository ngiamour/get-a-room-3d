using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    public enum AimState
    {
        None,
        Interactable,
        PlacementValid,
        PlacementBlocked
    }

    public AimState CurrentAimState { get; private set; }

    public Component FocusedTarget { get; private set; }

    public CarryableItem PlacementCandidateItem { get; private set; }

    public Vector3 PlacementPosition { get; private set; }

    public Quaternion PlacementRotation { get; private set; }
    
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private InputActionReference[] selectSlotActions;
    [SerializeField] private FirstPersonController movementController;

    [SerializeField] private InputActionReference dropAction;
    [SerializeField] private InputActionReference throwAction;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 2.5f;
    [SerializeField] private LayerMask interactionMask = ~0;

    [Header("Item Physics")]
    [SerializeField] private float throwSpeed = 7f;
    [SerializeField, Range(0f, 1f)]
    private float throwMomentumInheritance = 0.25f;

    [SerializeField, Range(0f, 1f)]
    private float dropMomentumInheritance = 0.15f;

    [SerializeField, Min(0f)]
    private float throwSpinSpeed = 3f;

    public PlayerInventory Inventory => inventory;
    public CarryableItem HeldItem => inventory != null ? inventory.ActiveItem : null;
    public bool HasFreeInventorySlot => inventory != null && inventory.HasFreeSlot;
    
    public enum ReleaseKind
    {
        Placed,
        Dropped,
        Thrown
    }

    public event Action<CarryableItem, ReleaseKind> ItemReleased;

    private void OnEnable()
    {
        interactAction?.action.Enable();
        dropAction?.action.Enable();
        throwAction?.action.Enable();
        SetSelectionInputEnables(true);
    }

    private void OnDisable()
    {
        interactAction?.action.Disable();
        dropAction?.action.Disable();
        throwAction?.action.Disable();
        SetSelectionInputEnables(false);

        if (promptText != null)
            promptText.text = "";
    }

    private void HandleInventorySelection()
    {
        if(inventory == null || selectSlotActions == null)
            return;
        for (int i = 0; i < selectSlotActions.Length; i++)
        {
            if (selectSlotActions[i]?.action?.WasPressedThisFrame() == true)
            {
                inventory.SelectSlot(i);
                return;
            }
        }
    }
    
    private void ClearAimFeedback()
    {
        CurrentAimState = AimState.None;
        FocusedTarget = null;
        PlacementCandidateItem = null;
        PlacementPosition = Vector3.zero;
        PlacementRotation = Quaternion.identity;
    }

    void Update()
    {
        ClearAimFeedback();
        promptText.text = "";
        
        if(Cursor.lockState != CursorLockMode.Locked)
            return;
        
        if (playerCamera == null)
            return;
        
        HandleInventorySelection();
        
        if (HeldItem != null)
        {
            if (throwAction?.action?.WasPressedThisFrame() == true)
            {
                TryThrow();
                return;
            }

            if (dropAction?.action?.WasPressedThisFrame() == true)
            {
                TryDrop();
                return;
            }
        }

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        
        if(!Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactionMask, QueryTriggerInteraction.Ignore))
            return;

        IInteractible target = hit.collider.GetComponentInParent<IInteractible>();
        
        if (target != null)
        {
            string prompt = target.GetPrompt(this);

            if (!string.IsNullOrEmpty(prompt))
            {
                CurrentAimState = AimState.Interactable;
                FocusedTarget = target as Component;

                ShowInteractionPrompt(prompt);

                if (interactAction.action.WasPressedThisFrame())
                    target.Interact(this);

                if (interactAction.action.IsPressed() && target is IHoldInteractible holdTarget)
                {
                    holdTarget.HoldInteract(this, Time.deltaTime);
                }
                return;
            }
        }

        if (HeldItem == null)
            return;

        PlacementSurface surface =
            hit.collider.GetComponentInParent<PlacementSurface>();

        if (surface == null || !surface.CanPlace(hit.normal))
            return;

        Quaternion rotation = Quaternion.Euler(
            0f,
            playerCamera.transform.eulerAngles.y,
            0f
        );

        Vector3 position =
            HeldItem.GetPlacementPosition(hit, rotation);
        
        PlacementCandidateItem = HeldItem;
        PlacementPosition = position;
        PlacementRotation = rotation;

        if (!HeldItem.HasReleaseSpace(position, rotation))
        {
            CurrentAimState = AimState.PlacementBlocked;
            if (promptText != null)
                promptText.text = "Not enough space";

            return;
        }

        CurrentAimState = AimState.PlacementValid;
        ShowInteractionPrompt($"Place {HeldItem.ItemName}");

        if (interactAction.action.WasPressedThisFrame())
        {
            TryReleaseHeldItem(
                position,
                rotation,
                Vector3.zero
            );
        }
    }
    
    private void ShowInteractionPrompt(string prompt)
    {
        if (promptText == null)
            return;

        string binding =
            interactAction.action.GetBindingDisplayString();

        promptText.text = $"[{binding}] {prompt}";
    }

    public bool TryDrop()
    {
        if (HeldItem == null)
            return false;

        return TryReleaseHeldItem(
            HeldItem.transform.position,
            HeldItem.transform.rotation,
            GetInheritedMomentum(dropMomentumInheritance),
            ReleaseKind.Dropped
        );
    }

    public bool TryThrow()
    {
        if (HeldItem == null || playerCamera == null)
            return false;

        ItemDefinition definition = HeldItem.Definition;

        float speedMultiplier = definition != null
            ? definition.ThrowSpeedMultiplier
            : 1f;

        float spinMultiplier = definition != null
            ? definition.ThrowSpinMultiplier
            : 1f;

        Vector3 velocity =
            playerCamera.transform.forward * (throwSpeed * speedMultiplier);

        velocity += GetInheritedMomentum(
            throwMomentumInheritance
        );

        Vector3 angularVelocity =
            playerCamera.transform.right * (throwSpinSpeed * spinMultiplier);

        return TryReleaseHeldItem(
            HeldItem.transform.position,
            HeldItem.transform.rotation,
            velocity,
            ReleaseKind.Thrown,
            angularVelocity
        );
    }
    
    private Vector3 GetInheritedMomentum(float multiplier)
    {
        if (movementController == null ||
            !movementController.isActiveAndEnabled)
            return Vector3.zero;

        Vector3 velocity = Vector3.ClampMagnitude(
            movementController.PlanarVelocity,
            movementController.SprintSpeed
        );

        return velocity * multiplier;
    }

    private bool TryReleaseHeldItem(
        Vector3 position,
        Quaternion rotation,
        Vector3 velocity,
        ReleaseKind releaseKind = ReleaseKind.Placed,
        Vector3 angularVelocity = default)
    {
        CarryableItem item = HeldItem;

        if (item == null)
            return false;

        if (!item.HasReleaseSpace(position, rotation))
        {
            if (promptText != null)
                promptText.text = "Not enough space";

            return false;
        }

        item.Release(
            position,
            rotation,
            velocity,
            angularVelocity
        );

        inventory.TakeSelectedItem();
        ClearAimFeedback();

        ItemReleased?.Invoke(item, releaseKind);

        return true;
    }

    public bool TryPickUp(CarryableItem item)
    {
        if (inventory == null)
            return false;

        return inventory.TryAdd(item);
    }

    public bool TryPlace(Transform placementPoint)
    {
        CarryableItem item = HeldItem;

        if (item == null ||
            placementPoint == null ||
            placementPoint.childCount > 0)
            return false;

        item.Place(placementPoint);
        inventory.TakeSelectedItem();

        ClearAimFeedback();

        ItemReleased?.Invoke(
            item,
            ReleaseKind.Placed
        );

        return true;
    }

    public bool TryConsumeHeldItem(ItemDefinition expectedItem)
    {
        if (HeldItem == null || expectedItem == null || HeldItem.Definition != expectedItem)
            return false;

        CarryableItem consumedItem = inventory.TakeSelectedItem();

        Destroy(consumedItem.gameObject);
        return true;
    }

    private void SetSelectionInputEnables(bool enabled)
    {
        if (selectSlotActions == null)
            return;
        foreach (InputActionReference reference in selectSlotActions)
        {
            if(reference == null || reference.action == null)
                continue;
            
            if(enabled)
                reference.action.Enable();
            else
            {
                reference.action.Disable();
            }
        }
    }
}
