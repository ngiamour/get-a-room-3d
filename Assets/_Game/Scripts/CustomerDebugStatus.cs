using System;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(CustomerAgent))]
public class CustomerDebugStatus : MonoBehaviour
{
    [SerializeField] private TMP_Text statusText;
    private CustomerAgent customer;
    private Camera playerCamera;

    private void Awake()
    {
        customer = GetComponent<CustomerAgent>();
    }

    private void LateUpdate()
    {
        if(statusText == null)
            return;

        CustomerOrder order = customer.Order;
        bool visible = customer.IsSeated && order != null && !order.IsFinished;
        statusText.enabled = visible;
        
        if(!visible)
            return;

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera != null)
        {
            statusText.transform.rotation = playerCamera.transform.rotation;
        }

        int satisfaction = order.Satisfaction;
        statusText.text = $"Satisfaction: {satisfaction}%";

        if (order.State == CustomerOrder.OrderState.Eating)
        {
            statusText.text += "\nEATING";
        }

        if (satisfaction >= 75)
            statusText.color = Color.green;
        else if (satisfaction >= 40)
            statusText.color = Color.yellow;
        else
            statusText.color = Color.red;
    }
}
