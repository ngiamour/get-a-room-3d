using System;
using UnityEngine;

[RequireComponent(typeof(CustomerOrder))]
public class CustomerOrderInteraction : MonoBehaviour, IInteractible
{
    private CustomerOrder order;

    private void Awake()
    {
        order = GetComponent<CustomerOrder>();
    }

    public string GetPrompt(PlayerInteractor player)
    {
        if (order.State == CustomerOrder.OrderState.ReadyToOrder)
        {
            return "Take Order";
        }

        return "";
    }

    public void Interact(PlayerInteractor player)
    {
        order.TryTakeOrder();
    }
}
