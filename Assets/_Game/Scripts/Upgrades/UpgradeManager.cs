using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RestaurantEconomy economy;
    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private CustomizationController customization;

    [Header("Available Upgrades")]
    [SerializeField] private UpgradeDefinition[] availableUpgrades =
        new UpgradeDefinition[0];

    private readonly HashSet<string> purchasedIds =
        new HashSet<string>();

    public event Action Changed;

    public RestaurantEconomy Economy => economy;
    public PlayerInventory PlayerInventory => playerInventory;

    public IReadOnlyList<UpgradeDefinition> AvailableUpgrades =>
        availableUpgrades;

    public bool IsPurchased(UpgradeDefinition upgrade)
    {
        return upgrade != null &&
               purchasedIds.Contains(upgrade.Id);
    }

    public bool CanPurchase(UpgradeDefinition upgrade)
    {
        if (!customization.IsCustomizing ||
            upgrade == null ||
            string.IsNullOrWhiteSpace(upgrade.Id) ||
            Array.IndexOf(availableUpgrades, upgrade) < 0 ||
            IsPurchased(upgrade) ||
            upgrade.Price <= 0 ||
            economy.Balance < upgrade.Price)
        {
            return false;
        }

        foreach (UpgradeDefinition prerequisite
                 in upgrade.Prerequisites)
        {
            if (prerequisite != null &&
                !IsPurchased(prerequisite))
            {
                return false;
            }
        }

        return upgrade.CanApply(this);
    }

    public bool TryPurchase(UpgradeDefinition upgrade)
    {
        if (!CanPurchase(upgrade))
            return false;

        if (!economy.TrySpend(upgrade.Price))
            return false;

        purchasedIds.Add(upgrade.Id);

        upgrade.Apply(this);

        Changed?.Invoke();

        return true;
    }
}