using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UpgradeShopUI : MonoBehaviour
{
    [SerializeField] private UpgradeManager upgrades;
    [SerializeField] private Transform content;
    [SerializeField] private Button buttonPrefab;

    private RestaurantEconomy economy;

    private readonly Dictionary<UpgradeDefinition, Button> buttons =
        new Dictionary<UpgradeDefinition, Button>();

    private void OnEnable()
    {
        economy = upgrades.Economy;

        economy.Changed += Refresh;
        upgrades.Changed += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        if (economy != null)
            economy.Changed -= Refresh;

        if (upgrades != null)
            upgrades.Changed -= Refresh;
    }

    private void Refresh()
    {
        foreach (UpgradeDefinition upgrade in upgrades.AvailableUpgrades)
        {
            if (upgrade == null)
                continue;

            if (!buttons.TryGetValue(upgrade, out Button button))
            {
                button = Instantiate(buttonPrefab, content);

                buttons.Add(upgrade, button);

                button.onClick.AddListener(() =>
                    upgrades.TryPurchase(upgrade));
            }

            bool purchased = upgrades.IsPurchased(upgrade);

            button.GetComponentInChildren<TMP_Text>().text =
                purchased
                    ? $"{upgrade.DisplayName}\nPurchased"
                    : $"{upgrade.DisplayName}\n${upgrade.Price}";

            button.interactable = upgrades.CanPurchase(upgrade);
        }
    }
}