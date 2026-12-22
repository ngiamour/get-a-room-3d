using System;
using System.Collections.Generic;
using UnityEngine;

public class FurnitureShop : MonoBehaviour
{
    [Serializable]
    public class Offer
    {
        public FurnitureDefinition furniture;

        [Min(1)] public int price;
    }

    [Header("References")]
    [SerializeField] private RestaurantEconomy economy;

    [SerializeField] private FurnitureInventory inventory;
    [SerializeField] private CustomizationController customization;

    [Header("Catalog")]
    [SerializeField] private Offer[] offers;

    public IReadOnlyList<Offer> Offers => offers;
    public RestaurantEconomy Economy => economy;

    public bool CanPurchase(Offer offer)
    {
        return customization.IsCustomizing &&
               offer != null &&
               Array.IndexOf(offers, offer) >= 0 &&
               offer.furniture != null &&
               offer.furniture.Prefab != null &&
               offer.price > 0 &&
               economy.Balance >= offer.price;
    }

    public bool TryPurchase(Offer offer)
    {
        if (!CanPurchase(offer))
            return false;

        if (!economy.TrySpend(offer.price))
            return false;
        inventory.Add(offer.furniture);
        return true;
    }

}
