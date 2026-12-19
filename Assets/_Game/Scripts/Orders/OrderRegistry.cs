using UnityEngine;
using System;
using System.Collections.Generic;
public class OrderRegistry : MonoBehaviour
{
    private readonly List<CustomerOrder> activeOrders = new List<CustomerOrder>();

    public IReadOnlyList<CustomerOrder> ActiveOrders => activeOrders;
    public event System.Action<CustomerOrder> OrderFinished;

    public event Action OrdersChanged;

    public void Register(CustomerOrder order)
    {
        if(order == null || activeOrders.Contains(order))
            return;
        
        activeOrders.Add(order);
        OrdersChanged?.Invoke();
    }

    public void UnRegister(CustomerOrder order)
    {
        if(activeOrders.Remove(order))
            OrdersChanged?.Invoke();
    }

    public void NotifyOrderFinished(CustomerOrder order)
    {
        if (order != null)
        {
            OrderFinished?.Invoke(order);
        }
    }
}
