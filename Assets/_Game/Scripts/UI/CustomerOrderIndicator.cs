using System;
using UnityEngine;
using TMPro;

public class CustomerOrderIndicator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TMP_Text label;

    [Header("Colours")]
    [SerializeField] private Color normalColor = Color.white;

    [SerializeField] private Color warningColor = new Color(1f, 0.8f, 0.2f);
    [SerializeField] private Color urgentColor = new Color(1f, 0.25f, 0.25f);

    private CustomerOrder order;
    private Camera viewCamera;

    private int displayedSeconds = -1;
    private CustomerOrder.OrderState displayedState;

    private void Awake()
    {
        order = GetComponentInParent<CustomerOrder>();
        
        viewCamera = Camera.main;

        if (order == null || label == null)
        {
            Debug.LogError("Missing order indicator references", this);
            enabled = true;
        }
    }

    private void LateUpdate()
    {
        var state = order.State;
        bool visible = state == CustomerOrder.OrderState.ReadyToOrder ||
                       state == CustomerOrder.OrderState.WaitingForFood;

        label.enabled = visible;

        if (!visible)
        {
            displayedSeconds = -1;
            return;
        }

        if (viewCamera == null)
            viewCamera = Camera.main;

        if (viewCamera != null)
            transform.rotation = viewCamera.transform.rotation;

        int seconds = Mathf.CeilToInt(order.RemainingTime);

        if (seconds != displayedSeconds || state != displayedState)
        {
            string message = state == CustomerOrder.OrderState.ReadyToOrder
                ? "Ready to order"
                : order.OrderedItem.DisplayName;
            label.text = $"{message}\n{seconds}s";

            displayedSeconds = seconds;
            displayedState = state;
        }

        float patience = order.RemainingFraction;
        label.color = patience <= 0.25f ? urgentColor : patience <= 0.5f ? warningColor : normalColor;
    }
}
