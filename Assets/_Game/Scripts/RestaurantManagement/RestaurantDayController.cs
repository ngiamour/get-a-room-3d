using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class RestaurantDayController : MonoBehaviour, IInteractible
{
    public enum DayPhase
    {
        Resetting,
        Planning,
        Preparation,
        Open,
        Closing,
        Summary
    }

    [Header("References")]
    [SerializeField] private CustomerSpawning customerSpawning;
    [SerializeField] private RestaurantEconomy economy;
    [SerializeField] private ViolationMeter violationMeter;
    [SerializeField] private DailyStockReset dailyStock;
    [SerializeField] private KitchenAvailabilityValidator kitchenValidator;

    [Header("Settings")]
    [SerializeField, Min(1f)] private float dayDuration = 300f;
    [SerializeField, Min(1f)] private float preparationDuration = 40f;

    public float PreparationRemaining { get; private set; }

    public bool CanPrepareFood =>
        Phase == DayPhase.Preparation ||
        Phase == DayPhase.Open ||
        Phase == DayPhase.Closing;

    public event System.Action RestaurantOpened;
    
    public DayPhase Phase { get; private set; }
        = DayPhase.Resetting;

    public int DayNumber { get; private set; } = 1;

    public float RemainingSeconds { get; private set; }

    public bool FailedDay { get; private set; }

    public int Violations => violationMeter.Value;
    
    public bool CanOpenRestaurant { get; private set; }
    public string OpeningBlockReason { get; private set; }
    private bool layoutValidationPending = true;

    private void Awake()
    {
        customerSpawning.SetAcceptingCustomers(false);
        dailyStock.SetRestockAccess(false, false);
    }

    private void OnEnable()
    {
        activeControllers[gameObject.scene.handle] = this;
        violationMeter.LimitReached += OnViolationLimit;
        RestaurantTable.ActiveTablesChanged += RequestLayoutValidation;
    }

    private void OnDisable()
    {
        if (activeControllers.TryGetValue(
                gameObject.scene.handle, out var controller) &&
            controller == this)
        {
            activeControllers.Remove(gameObject.scene.handle);
        }
        violationMeter.LimitReached -= OnViolationLimit;
        RestaurantTable.ActiveTablesChanged -= RequestLayoutValidation;
    }

    public void RequestLayoutValidation()
    {
        layoutValidationPending = true;
    }

    private void RefreshOpeningValidation()
    {
        layoutValidationPending = false;

        dailyStock.RefreshSuppliers();

        CanOpenRestaurant =
            customerSpawning.ValidateLayout(out string reason);

        if (CanOpenRestaurant)
        {
            CanOpenRestaurant = kitchenValidator.ValidateMenu(
                customerSpawning.Menu,
                out reason
            );
        }

        OpeningBlockReason = reason;
    }

    private IEnumerator Start()
    {
        yield return PrepareDay();
    }

    private static readonly Dictionary<SceneHandle, RestaurantDayController>
        activeControllers = new Dictionary<SceneHandle, RestaurantDayController>();

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetControllers()
    {
        activeControllers.Clear();
    }

    public static bool AllowsKitchenOperation(Component component)
    {
        return activeControllers.TryGetValue(
                   component.gameObject.scene.handle,
                   out RestaurantDayController controller
               ) &&
               controller != null &&
               controller.CanPrepareFood;
    }
    
    private void Update()
    {
        if (Phase == DayPhase.Planning && layoutValidationPending)
        {
            RefreshOpeningValidation();
        }
        
        if (Phase == DayPhase.Preparation)
        {
            PreparationRemaining = Mathf.Max(
                0f,
                PreparationRemaining - Time.deltaTime
            );

            if (PreparationRemaining <= 0f)
                OpenRestaurant();

            return;
        }
        
        if (Phase == DayPhase.Open)
        {
            RemainingSeconds = Mathf.Max(
                0f,
                RemainingSeconds - Time.deltaTime
            );

            if (RemainingSeconds <= 0f)
                BeginClosing(false);
        }

        if (Phase == DayPhase.Closing &&
            !customerSpawning.HasPendingCustomers)
        {
            dailyStock.SetRestockAccess(false, false);
            Phase = DayPhase.Summary;
        }
    }

    private IEnumerator PrepareDay()
    {
        Phase = DayPhase.Resetting;

        customerSpawning.SetAcceptingCustomers(false);
        dailyStock.SetRestockAccess(false, false);

        FailedDay = false;
        RemainingSeconds = dayDuration;
        
        PreparationRemaining = 0f;

        economy.ResetDailyStats();
        violationMeter.ResetMeter();

        yield return dailyStock.ResetForDay();

        Phase = DayPhase.Planning;

        RefreshOpeningValidation();
    }
    
    private void BeginPreparation()
    {
        if (Phase != DayPhase.Planning)
            return;

        RefreshOpeningValidation();

        if (!CanOpenRestaurant)
            return;

        PreparationRemaining = preparationDuration;

        Phase = DayPhase.Preparation;

        dailyStock.SetRestockAccess(true, false);
        dailyStock.SpawnStartingStock();
    }

    private void OpenRestaurant()
    {
        if (Phase != DayPhase.Preparation)
            return;

        RefreshOpeningValidation();

        if (!CanOpenRestaurant)
        {
            Phase = DayPhase.Planning;

            dailyStock.SetRestockAccess(false, false);

            Debug.LogWarning(
                $"Cannot open restaurant: {OpeningBlockReason}"
            );

            return;
        }

        RemainingSeconds = dayDuration;

        Phase = DayPhase.Open;

        dailyStock.SetRestockAccess(true, true);
        customerSpawning.SetAcceptingCustomers(true);

        RestaurantOpened?.Invoke();
    }

    private void BeginClosing(bool failed)
    {
        if (Phase != DayPhase.Open &&
            Phase != DayPhase.Closing)
            return;

        FailedDay |= failed;

        Phase = DayPhase.Closing;
        RemainingSeconds = 0f;

        customerSpawning.SetAcceptingCustomers(false);
    }

    private void OnViolationLimit()
    {
        BeginClosing(true);
    }

    public string GetPrompt(PlayerInteractor player)
    {
        switch (Phase)
        {
            case DayPhase.Planning:
                return CanOpenRestaurant
                    ? "Start preparation"
                    : "Cannot start: " + OpeningBlockReason;

            case DayPhase.Preparation:
                return $"Opening in {Mathf.CeilToInt(PreparationRemaining)}s";

            case DayPhase.Summary:
                return "Start next day";

            default:
                return "";
        }
    }

    public void Interact(PlayerInteractor player)
    {
        if (Phase == DayPhase.Planning)
        {
            BeginPreparation();
        }
        else if (Phase == DayPhase.Summary)
        {
            DayNumber++;

            StartCoroutine(PrepareDay());
        }
    }
}