using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerRomanceIntervention : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private RomanceManager romanceManager;
    [SerializeField] private InputActionReference interveneAction;

    [Header("Settings")]
    [SerializeField] private float interventionDistance = 3f;
    [SerializeField] private LayerMask interactionMask = ~0;

    [SerializeField, Range(0, 100)]
    private int incorrectInterventionPenalty = 20;

    [SerializeField, Min(0f)]
    private float cooldown = 1f;

    private float nextInterventionTime;

    private void OnEnable()
    {
        interveneAction?.action.Enable();
    }

    private void OnDisable()
    {
        interveneAction?.action.Disable();
    }

    private void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        if (playerCamera == null ||
            romanceManager == null ||
            interveneAction == null)
            return;

        if (Time.time < nextInterventionTime)
            return;

        if (!interveneAction.action.WasPressedThisFrame())
            return;

        Ray ray = new Ray(
            playerCamera.transform.position,
            playerCamera.transform.forward
        );

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                interventionDistance,
                interactionMask,
                QueryTriggerInteraction.Ignore))
            return;

        CustomerAgent customer =
            hit.collider.GetComponentInParent<CustomerAgent>();

        if (customer == null || !customer.IsSeated)
            return;

        if (customer.Order == null || customer.Order.IsFinished)
            return;

        nextInterventionTime = Time.time + cooldown;

        if (romanceManager.TryInterrupt(customer))
        {
            Debug.Log("Correct romantic intervention");
        }
        else
        {
            customer.Order.ApplySatisfactionPenalty(
                incorrectInterventionPenalty
            );

            Debug.Log("Incorrect intervention");
        }
    }
}