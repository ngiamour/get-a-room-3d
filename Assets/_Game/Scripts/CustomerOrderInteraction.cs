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
        
        if (order.State == CustomerOrder.OrderState.WaitingForFood)
        {
            if (player.HeldItem == null)
                return "";
            if (player.HeldItem.Definition != order.OrderedItem)
                return $"Wrong item. Want {order.OrderedItem.DisplayName}";

            return $"Serve {order.OrderedItem.DisplayName}";
        }

        return "";
    }

    public void Interact(PlayerInteractor player)
    {
        if (order.State == CustomerOrder.OrderState.ReadyToOrder)
        {
            order.TryTakeOrder();
            return;
        }
        
        if(order.State != CustomerOrder.OrderState.WaitingForFood)
            return;
        
        if(player.HeldItem == null)
            return;

        ItemDefinition servedItem = player.HeldItem.Definition;
        
        if(servedItem == null)
            return;

        if (order.TryServe(servedItem))
        {
            player.TryConsumeHeldItem(servedItem);
        }
    }
}
