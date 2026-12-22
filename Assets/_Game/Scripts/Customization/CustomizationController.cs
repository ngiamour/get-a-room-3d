using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using TMPro;

public class CustomizationController :
    MonoBehaviour, IInteractible
{
    [Header("References")]
    [SerializeField] private RestaurantDayController day;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Camera customizationCamera;
    [SerializeField] private FurniturePlacement placement;
    [SerializeField] private InputActionReference rotateFurnitureAction;
    [SerializeField] private InputActionReference cancelFurnitureAction;
    [SerializeField] private InputActionReference storeFurnitureAction;

    [SerializeField] private GameObject gameplayHUD;
    [SerializeField] private GameObject customizationUI;
    [SerializeField] private TMP_Text selectionText;

    [Header("Input")]
    [SerializeField] private InputActionReference selectFurnitureAction;
    [SerializeField] private InputActionReference pointerPositionAction;

    [Header("Settings")]
    [SerializeField] private LayerMask selectionMask = ~0;

    [SerializeField]
    private Behaviour[] playerBehavioursToDisable;

    private readonly Dictionary<Behaviour, bool> previousStates =
        new Dictionary<Behaviour, bool>();

    private float previousTimeScale;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;
    private bool previousHUDActive;
    private bool previousCameraEnabled;

    public bool IsCustomizing { get; private set; }

    public FurnitureObject SelectedFurniture { get; private set; }

    private void Awake()
    {
        customizationCamera.enabled = false;
        customizationUI.SetActive(false);
    }

    public string GetPrompt(PlayerInteractor player)
    {
        if (day.Phase == RestaurantDayController.DayPhase.Preparation)
            return "Customize restaurant";

        return "";
    }

    public void Interact(PlayerInteractor player)
    {
        if (day.Phase != RestaurantDayController.DayPhase.Preparation)
            return;

        EnterCustomization();
    }

    private void EnterCustomization()
    {
        rotateFurnitureAction?.action.Enable();
        cancelFurnitureAction?.action.Enable();
        storeFurnitureAction?.action.Enable();
        
        if (IsCustomizing)
            return;

        IsCustomizing = true;

        previousTimeScale = Time.timeScale;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        previousHUDActive = gameplayHUD.activeSelf;
        previousCameraEnabled = playerCamera.enabled;

        previousStates.Clear();

        foreach (Behaviour behaviour in playerBehavioursToDisable)
        {
            if (behaviour == null ||
                behaviour == this ||
                previousStates.ContainsKey(behaviour))
                continue;

            previousStates.Add(
                behaviour,
                behaviour.enabled
            );

            behaviour.enabled = false;
        }

        gameplayHUD.SetActive(false);

        playerCamera.enabled = false;
        customizationCamera.enabled = true;

        customizationUI.SetActive(true);

        selectFurnitureAction?.action.Enable();
        pointerPositionAction?.action.Enable();

        Time.timeScale = 0f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetSelection(null);
    }

    private void Update()
    {
        if (!IsCustomizing || pointerPositionAction == null)
            return;

        if (placement.IsMoving && cancelFurnitureAction?.action?.WasPressedThisFrame() == true)
        {
            CancelFurnitureMove();
            return;
        }
        
        if (placement.IsMoving &&
            storeFurnitureAction?.action?.WasPressedThisFrame() == true)
        {
            if (placement.TryStoreMovingFurniture())
                SetSelection(null);

            selectionText.text = placement.Status;

            return;
        }
        
        bool overUI = EventSystem.current != null &&
                      EventSystem.current.IsPointerOverGameObject();

        if (overUI)
            return;

        Vector2 pointerPosition =
            pointerPositionAction.action.ReadValue<Vector2>();

        Ray ray = customizationCamera.ScreenPointToRay(pointerPosition);

        bool clicked = selectFurnitureAction?
            .action?.WasPressedThisFrame() == true;

        if (placement.IsMoving)
        {
            if (rotateFurnitureAction?
                    .action?.WasPressedThisFrame() == true)
            {
                placement.Rotate();
            }

            placement.UpdatePreview(ray);

            if (clicked)
            {
                bool fromInventory = placement.IsPlacingFromInventory;

                if (placement.TryCommit() ||
                    (fromInventory && !placement.IsMoving))
                {
                    SetSelection(null);
                }
            }

            selectionText.text = placement.Status;

            return;
        }

        if (!clicked)
            return;

        FurnitureObject furniture = null;

        if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                100f,
                selectionMask,
                QueryTriggerInteraction.Ignore))
        {
            furniture = hit.collider
                .GetComponentInParent<FurnitureObject>();
        }

        SetSelection(furniture);
        if(furniture != null)
            BeginMoveSelected();
    }

    private void SetSelection(FurnitureObject furniture)
    {
        if (SelectedFurniture != null)
            SelectedFurniture.SetSelected(false);

        SelectedFurniture = furniture;

        if (SelectedFurniture != null)
        {
            SelectedFurniture.SetSelected(true);

            selectionText.text =
                SelectedFurniture.DisplayName;
        }
        else
        {
            selectionText.text = "Select furniture";
        }
    }

    public void ExitCustomization()
    {
        
        if (!IsCustomizing)
            return;
        
        placement.CancelMove();
        cancelFurnitureAction?.action.Disable();
        storeFurnitureAction?.action.Disable();
        
        SetSelection(null);

        selectFurnitureAction?.action.Disable();
        pointerPositionAction?.action.Disable();

        rotateFurnitureAction?.action.Disable();
        
        customizationUI.SetActive(false);
        customizationCamera.enabled = false;

        playerCamera.enabled = previousCameraEnabled;
        gameplayHUD.SetActive(previousHUDActive);

        foreach (var entry in previousStates)
        {
            if (entry.Key != null)
                entry.Key.enabled = entry.Value;
        }

        previousStates.Clear();

        Time.timeScale = previousTimeScale;

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;

        IsCustomizing = false;
    }

    public void BeginMoveSelected()
    {
        if(!IsCustomizing)
            return;

        if (SelectedFurniture == null)
        {
            selectionText.text = "Select furniture first";
            return;
        }

        placement.BeginMove(SelectedFurniture);
        selectionText.text = placement.Status;
    }

    public void CancelFurnitureMove()
    {
        bool fromInventory = placement.IsPlacingFromInventory;

        placement.CancelMove();

        if (fromInventory)
            SetSelection(null);
        else if (SelectedFurniture != null)
            selectionText.text = SelectedFurniture.DisplayName;
    }
    
    public void BeginPlaceFromInventory(
        FurnitureDefinition definition)
    {
        if (!IsCustomizing || placement.IsMoving)
            return;

        if (placement.BeginPlaceFromInventory(definition))
        {
            SetSelection(placement.MovingFurniture);
            selectionText.text = placement.Status;
        }
    }

    private void OnDisable()
    {
        if (IsCustomizing)
            ExitCustomization();
    }
    
    private void OnApplicationQuit()
    {
        if (!IsCustomizing)
            return;

        IsCustomizing = false;

        selectFurnitureAction?.action.Disable();
        pointerPositionAction?.action.Disable();
        rotateFurnitureAction?.action.Disable();
        cancelFurnitureAction?.action.Disable();
        storeFurnitureAction?.action.Disable();

        Time.timeScale = previousTimeScale;
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }
}