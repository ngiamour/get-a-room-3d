using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FurnitureShopUI : MonoBehaviour
{
    [SerializeField] private FurnitureShop shop;
    [SerializeField] private Transform content;
    [SerializeField] private Button buttonPrefab;
    [SerializeField] private TMP_Text balanceText;

    private readonly Dictionary<FurnitureShop.Offer, Button> buttons =
        new Dictionary<FurnitureShop.Offer, Button>();

    private RestaurantEconomy economy;

    private void OnEnable()
    {
        economy = shop.Economy;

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
        balanceText.text = $"Balance: {economy.Balance}";

        foreach (FurnitureShop.Offer offer in shop.Offers)
        {
            if (offer == null || offer.furniture == null)
                continue;

            if (!buttons.TryGetValue(offer, out Button button))
            {
                button = Instantiate(buttonPrefab, content);

                buttons.Add(offer, button);

                button.onClick.AddListener(() =>
                    shop.TryPurchase(offer));
            }

            button.GetComponentInChildren<TMP_Text>().text =
                $"{offer.furniture.DisplayName}\n${offer.price}";

            button.interactable = shop.CanPurchase(offer);
        }
    }
}