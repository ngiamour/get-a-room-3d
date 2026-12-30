using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class PlayerRomanceIntervention : MonoBehaviour
{
    public enum AimState
    {
        None,
        TargetReady,
        TargetCooldown
    }

    public AimState CurrentAimState { get; private set; }
    
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private RomanceManager romanceManager;
    [SerializeField] private InputActionReference interveneAction;
    [SerializeField] private PlayerInteractor player;
    [SerializeField] private TMP_Text interventionPrompt;

    [Header("Settings")]
    [SerializeField] private LayerMask interactionMask = ~0;
    
    public enum InterventionOutcome
    {
        NoTarget,
        CorrectIntervention,
        IncorrectIntervention
    }

    public event Action<
        InterventionTool,
        CustomerAgent,
        InterventionOutcome
    > ToolUsed;
    

    private void OnEnable()
    {
        interveneAction?.action.Enable();
    }

    private void OnDisable()
    {
        CurrentAimState = AimState.None;
        interveneAction?.action.Disable();
        if (interventionPrompt != null)
            interventionPrompt.text = "";
    }

    private void Update()
    {
        CurrentAimState = AimState.None;
        if (interventionPrompt != null)
            interventionPrompt.text = "";

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (playerCamera == null ||
            romanceManager == null ||
            interveneAction == null ||
            player == null)
            return;

        CarryableItem heldItem = player.HeldItem;

        if (heldItem == null)
            return;

        InterventionTool tool =
            heldItem.GetComponent<InterventionTool>();

        if (tool == null)
            return;

        CustomerAgent customer =
            GetTarget(tool.UseDistance);

        if (interveneAction.action.WasPressedThisFrame() &&
            tool.TryUse())
        {
            InterventionOutcome outcome =
                InterventionOutcome.NoTarget;

            if (customer != null)
            {
                if (romanceManager.TryInterrupt(customer))
                {
                    outcome =
                        InterventionOutcome.CorrectIntervention;

                    Debug.Log("Correct romantic intervention");
                }
                else
                {
                    customer.Order.ApplySatisfactionPenalty(
                        tool.IncorrectInterventionPenalty
                    );
                    
                    customer.GetComponent<CustomerFacialExpressionDriver>()
                        ?.PlayReaction(
                            CustomerFacialExpressionDriver.Expression.Angry01,
                            2f
                        );

                    outcome =
                        InterventionOutcome.IncorrectIntervention;

                    Debug.Log("Incorrect intervention");
                }
            }

            ToolUsed?.Invoke(tool, customer, outcome);
        }

        if (customer != null)
        {
            CurrentAimState = tool.CooldownRemaining > 0f
                ? AimState.TargetCooldown
                : AimState.TargetReady;
        }
        
        if (interventionPrompt == null)
            return;

        if (tool.CooldownRemaining > 0f)
        {
            interventionPrompt.text =
                $"Cooldown: {tool.CooldownRemaining:0.0}s";
        }
        else if (customer != null)
        {
            string binding =
                interveneAction.action.GetBindingDisplayString();

            interventionPrompt.text =
                $"[{binding}] Use {heldItem.ItemName}";
        }
    }

    private CustomerAgent GetTarget(float distance)
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                distance,
                interactionMask,
                QueryTriggerInteraction.Ignore))
        {
            return null;
        }

        CustomerAgent customer = hit.collider.GetComponentInParent<CustomerAgent>();
        if (customer == null || customer.Order == null || customer.Order.IsFinished)
        {
            return null;
        }

        return customer;
    }
}