using System;
using System.Text;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(TextMeshProUGUI))]
public class OrderBoardUI : MonoBehaviour
{
    [SerializeField] private OrderRegistry registry;
    [SerializeField, Min(0.1f)] private float refreshInterval = 0.25f;

    private TMP_Text label;
    private readonly StringBuilder buffer = new StringBuilder();

    private float refreshTimer;

    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (registry == null)
        {
            Debug.LogError("OrderRegistry is not assigned", this);
            return;
        }

        registry.OrdersChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (registry != null)
            registry.OrdersChanged -= Refresh;
    }

    private void Update()
    {
        if(registry == null || registry.ActiveOrders.Count == 0)
            return;

        refreshTimer += Time.deltaTime;

        if (refreshTimer >= refreshInterval)
            Refresh();
    }

    private void Refresh()
    {
        refreshTimer = 0f;
        buffer.Clear();

        buffer.AppendLine("ACTIVE ORDERS");

        if (registry.ActiveOrders.Count == 0)
        {
            buffer.Append("No active orders");
        }

        foreach (CustomerOrder order in registry.ActiveOrders)
        {
            if(order == null)
                continue;

            buffer.AppendLine();

            buffer.Append(order.Table != null
                ? order.Table.name
                : "Unknown table");

            buffer.Append(" / Seat ");
            buffer.AppendLine(order.SeatNumber.ToString());

            buffer.Append(order.OrderedItem.DisplayName);
            buffer.Append(" - ");
            buffer.Append(Mathf.CeilToInt(order.RemainingTime));
            buffer.AppendLine("s");
        }

        label.text = buffer.ToString();
    }
}
