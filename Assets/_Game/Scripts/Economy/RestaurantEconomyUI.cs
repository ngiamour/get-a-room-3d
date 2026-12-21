using System;
using UnityEngine;
using TMPro;
public class RestaurantEconomyUI : MonoBehaviour
{
    [SerializeField] private RestaurantEconomy economy;
    private TMP_Text economyText;

    private void Awake()
    {
        economyText = GetComponent<TMP_Text>();
    }

    private void OnEnable()
    {
        if (economy != null)
            economy.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        if (economy != null)
            economy.Changed -= Refresh;
    }

    private void Refresh()
    {
        if(economy == null || economyText == null)
            return;

        string satisfaction = economy.ResolvedOrders > 0
            ? $"{economy.AverageSatisfaction}%"
            : "--";

        economyText.text =
            $"Money: {economy.Balance}\n" +
            $"Tips: {economy.TotalTips}\n" +
            $"Served: {economy.CompletedOrders}\n" +
            $"Lost: {economy.CancelledOrders}\n" +
            $"Satisfaction: {satisfaction}\n";
    }
}
