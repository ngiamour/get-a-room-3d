using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private InputActionReference interactAction;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private InputActionReference[] selectSlotActions;

    [SerializeField] private InputActionReference dropAction;
    [SerializeField] private InputActionReference throwAction;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 2.5f;
    [SerializeField] private LayerMask interactionMask = ~0;

    [Header("Item Physics")]
    [SerializeField] private float throwSpeed = 7f;

    public PlayerInventory Inventory => inventory;
    public CarryableItem HeldItem => inventory != null ? inventory.ActiveItem : null;
    public bool HasFreeInventorySlot => inventory != null && inventory.HasFreeSlot;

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

    void Update()
    {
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

        if (!HeldItem.HasReleaseSpace(position, rotation))
        {
            if (promptText != null)
                promptText.text = "Not enough space";

            return;
        }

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
            Vector3.zero
        );
    }

    public bool TryThrow()
    {
        if (HeldItem == null)
            return false;

        Vector3 velocity =
            playerCamera.transform.forward * throwSpeed;

        return TryReleaseHeldItem(
            HeldItem.transform.position,
            HeldItem.transform.rotation,
            velocity
        );
    }

    private bool TryReleaseHeldItem(
        Vector3 position,
        Quaternion rotation,
        Vector3 velocity)
    {
        if (HeldItem == null)
            return false;

        if (!HeldItem.HasReleaseSpace(position, rotation))
        {
            if (promptText != null)
                promptText.text = "Not enough space";

            return false;
        }

        HeldItem.Release(position, rotation, velocity);
        inventory.TakeSelectedItem();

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
        if (HeldItem == null || placementPoint == null || placementPoint.childCount > 0)
            return false;

        HeldItem.Place(placementPoint);
        inventory.TakeSelectedItem();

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
