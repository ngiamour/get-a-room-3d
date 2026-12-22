using UnityEngine;
using System.Collections;

public class RestaurantDayController : MonoBehaviour, IInteractible
{
    public enum DayPhase
    {
        Resetting,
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

    [Header("Settings")]
    [SerializeField, Min(1f)]
    private float dayDuration = 300f;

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
        violationMeter.LimitReached += OnViolationLimit;
        RestaurantTable.ActiveTablesChanged += RequestLayoutValidation;
    }

    private void OnDisable()
    {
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
        CanOpenRestaurant = customerSpawning.ValidateLayout(out string reason);

        OpeningBlockReason = reason;
    }

    private IEnumerator Start()
    {
        yield return PrepareDay();
    }

    private void Update()
    {
        if (Phase == DayPhase.Preparation && layoutValidationPending)
        {
            RefreshOpeningValidation();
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

        economy.ResetDailyStats();
        violationMeter.ResetMeter();

        yield return dailyStock.ResetForDay();

        dailyStock.SetRestockAccess(true, false);

        Phase = DayPhase.Preparation;
        RefreshOpeningValidation();
    }

    private void OpenRestaurant()
    {
        if (Phase != DayPhase.Preparation)
            return;
        
        RefreshOpeningValidation();
        if (!CanOpenRestaurant)
        {
            Debug.LogWarning($"Cannot open restaurant: {OpeningBlockReason}");
            return;
        }

        Phase = DayPhase.Open;

        dailyStock.SetRestockAccess(true, true);
        customerSpawning.SetAcceptingCustomers(true);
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
            case DayPhase.Preparation:
                return CanOpenRestaurant
                ? "Open restaurant"
                : "Cannot open: " + OpeningBlockReason;

            case DayPhase.Summary:
                return "Start next day";

            default:
                return "";
        }
    }

    public void Interact(PlayerInteractor player)
    {
        if (Phase == DayPhase.Preparation)
        {
            OpenRestaurant();
        }
        else if (Phase == DayPhase.Summary)
        {
            DayNumber++;

            StartCoroutine(PrepareDay());
        }
    }
}