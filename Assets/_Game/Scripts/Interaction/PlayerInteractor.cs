using System;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class PlayerInteractor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform holdPoint;
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private InputActionReference interactAction;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 2.5f;
    [SerializeField] private LayerMask interactionMask = ~0;

    public CarryableItem HeldItem { get; private set; }

    private void OnEnable()
    {
        interactAction?.action.Enable();
    }

    private void OnDisable()
    {
        interactAction?.action.Disable();

        if (promptText != null)
            promptText.text = "";
    }

    void Start()
    {
        
    }

    void Update()
    {
        promptText.text = "";
        
        if(Cursor.lockState != CursorLockMode.Locked)
            return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        
        if(!Physics.Raycast(ray, out RaycastHit hit, interactionDistance, interactionMask, QueryTriggerInteraction.Ignore))
            return;

        IInteractible target = hit.collider.GetComponentInParent<IInteractible>();
        
        if(target == null)
            return;

        string prompt = target.GetPrompt(this);
        
        if(string.IsNullOrEmpty(prompt))
            return;

        string binding = interactAction.action.GetBindingDisplayString();
        promptText.text = $"[{binding}] {prompt}";

        if (interactAction.action.WasPressedThisFrame())
            target.Interact(this);
        
    }

    public bool TryPickUp(CarryableItem item)
    {
        if (HeldItem != null || item == null)
            return false;
        
        HeldItem = item;
        item.PickUp(holdPoint);

        return true;
    }

    public bool TryPlace(Transform placementPoint)
    {
        if (HeldItem == null || placementPoint == null || placementPoint.childCount > 0)
            return false;

        HeldItem.Place(placementPoint);
        HeldItem = null;

        return true;
    }
}
