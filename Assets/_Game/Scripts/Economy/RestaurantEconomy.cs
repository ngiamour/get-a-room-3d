using UnityEngine;
using System;
public class RestaurantEconomy : MonoBehaviour
{
    [SerializeField] private OrderRegistry orderRegistry;

    [Header("Tips")] 
    [SerializeField, Range(0, 99)] private int minTipSatisfaction = 60;
    [SerializeField, Range(0f, 1f)] private float maxTipRate = 0.25f;
    
    
    [SerializeField, Min(0)] private int startingBalance = 100;
    
    public int Balance { get; private set; }
    public int TotalRevenue { get; private set; }
    public int TotalTips { get; private set; }
    public int TotalExpenses { get; private set; }
    public int NetProfit => TotalRevenue - TotalExpenses;
    public int CompletedOrders { get; private set; }
    public int CancelledOrders { get; private set; }

    private int totalSatisfaction;

    public int ResolvedOrders => CompletedOrders + CancelledOrders;
    public int AverageSatisfaction =>
        ResolvedOrders > 0 
            ? Mathf.RoundToInt(
                (float)totalSatisfaction / ResolvedOrders) : 0;

    public event Action Changed;

    private void Awake()
    {
        Balance = startingBalance;
        Changed?.Invoke();
    }

    private void OnEnable()
    {
        if (orderRegistry != null)
            orderRegistry.OrderFinished += OnOrderFinished;
    }

    private void OnDisable()
    {
        if (orderRegistry != null)
            orderRegistry.OrderFinished -= OnOrderFinished;
    }

    private void OnOrderFinished(CustomerOrder order)
    {
        if (order.State == CustomerOrder.OrderState.Completed)
        {
            CompletedOrders++;

            int payment = Mathf.Max(0, order.OrderPrice);

            float tipMultiplier = Mathf.InverseLerp(
                minTipSatisfaction,
                100f,
                order.Satisfaction
            );

            int tip = Mathf.RoundToInt(
                payment * maxTipRate * tipMultiplier
            );

            Balance += payment + tip;
            TotalRevenue += payment + tip;
            TotalTips += tip;
        }
        else if (order.State == CustomerOrder.OrderState.Cancelled)
        {
            CancelledOrders++;
        }
        else
        {
            return;
        }

        totalSatisfaction += order.Satisfaction;
        Changed?.Invoke();
    }

    public bool TrySpend(int amount)
    {
        if (amount < 0 || amount > Balance)
        {
            return false;
        }

        Balance -= amount;
        TotalExpenses += amount;
        Changed?.Invoke();

        return true;
    }

    public void ResetDailyStats()
    {
        TotalRevenue = 0;
        TotalTips = 0;
        TotalExpenses = 0;
        CompletedOrders = 0;
        CancelledOrders = 0;
        totalSatisfaction = 0;
        Changed?.Invoke();
    }
}
