using System.Collections.Generic;
using UnityEngine;

public class KitchenAvailabilityValidator : MonoBehaviour
{
    public bool ValidateMenu(
        RestaurantMenu menu,
        out string reason)
    {
        if (menu == null)
        {
            reason = "No restaurant menu";
            return false;
        }

        HashSet<ItemDefinition> available =
            new HashSet<ItemDefinition>();

        List<RecipeDefinition> recipes =
            new List<RecipeDefinition>();

        foreach (IngredientDispenser dispenser in
                 FindObjectsByType<IngredientDispenser>())
        {
            if (!dispenser.isActiveAndEnabled ||
                dispenser.gameObject.scene != gameObject.scene)
                continue;

            ItemDefinition item = dispenser.DispensedItem;

            if (item != null && item.WorldPrefab != null)
                available.Add(item);
        }

        foreach (StockSupplier supplier in
                 FindObjectsByType<StockSupplier>())
        {
            if (!supplier.isActiveAndEnabled ||
                supplier.gameObject.scene != gameObject.scene)
                continue;

            supplier.CollectSupplyCapabilities(available);
        }

        foreach (RecipeStation station in
                 FindObjectsByType<RecipeStation>())
        {
            if (!station.isActiveAndEnabled ||
                station.gameObject.scene != gameObject.scene)
                continue;

            RecipeDefinition recipe = station.Recipe;

            if (recipe != null && recipe.IsValid)
                recipes.Add(recipe);
        }

        bool changed;

        do
        {
            changed = false;

            foreach (RecipeDefinition recipe in recipes)
            {
                if (available.Contains(recipe.Result))
                    continue;

                if (!HasIngredients(recipe, available))
                    continue;

                available.Add(recipe.Result);
                changed = true;
            }
        }
        while (changed);

        bool hasMenuItems = false;

        foreach (ItemDefinition item in menu.OrderableItems)
        {
            hasMenuItems = true;

            if (!available.Contains(item))
            {
                reason = "Cannot prepare " + item.DisplayName;
                return false;
            }
        }

        if (!hasMenuItems)
        {
            reason = "Menu has no orderable dishes";
            return false;
        }

        reason = "";
        return true;
    }

    private bool HasIngredients(
        RecipeDefinition recipe,
        HashSet<ItemDefinition> available)
    {
        foreach (ItemDefinition ingredient in recipe.Ingredients)
        {
            if (!available.Contains(ingredient))
                return false;
        }

        return true;
    }
}