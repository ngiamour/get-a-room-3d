using UnityEngine;
using System;
public class RestaurantEconomy : MonoBehaviour
{
    [SerializeField] private OrderRegistry orderRegistry;
    [SerializeField, Min(0)] private int startingBalance = 100;
    
    public int Balance { get; private set; }
    public int TotalRevenue { get; private set; }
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

            Balance += payment;
            TotalRevenue += payment;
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
        Changed?.Invoke();

        return true;
    }
}
