using System.Collections.Generic;
using UnityEngine;

public class RecipeStation : MonoBehaviour, IInteractible
{
    [SerializeField] private RecipeDefinition recipe;

    private readonly List<ItemDefinition> addedIngredients = new List<ItemDefinition>();

    private bool isPreparing;
    private float preparationEndTime;

    private bool IsReady => isPreparing && Time.time >= preparationEndTime;

    public string GetPrompt(PlayerInteractor player)
    {
        if (recipe == null || !recipe.IsValid)
            return "No valid recipe";

        if (IsReady)
        {
            if (player.HeldItem != null)
                return "Your hands are full";
            return "Collect " + recipe.Result.DisplayName;
        }

        if (isPreparing)
        {
            float remainingTime = Mathf.Max(0f, preparationEndTime - Time.time);
            return "Preparing..." + Mathf.CeilToInt(remainingTime) + "s";
        }

        if (player.HeldItem != null)
        {
            ItemDefinition heldDefinition = player.HeldItem.Definition;
            if (CanAcceptIngredient(heldDefinition))
                return "Add " + heldDefinition.DisplayName;
            
            return "Wrong or unnecessary ingredient";
        }

        return recipe.Result.DisplayName + " (" +
               addedIngredients.Count + "/" +
               recipe.Ingredients.Length + ") ingredients";
    }

    public void Interact(PlayerInteractor player)
    {
        if(recipe == null || !recipe.IsValid)
            return;
        if (IsReady)
        {
            TryCollectResult(player);
            return;
        }
        if(isPreparing)
            return;
        if(player.HeldItem == null)
            return;

        ItemDefinition ingedient = player.HeldItem.Definition;
        if(!CanAcceptIngredient(ingedient))
            return;
        if(!player.TryConsumeHeldItem(ingedient))
            return;
        
        addedIngredients.Add(ingedient);
        if (addedIngredients.Count == recipe.Ingredients.Length)
        {
            StartPreparation();
        }
    }

    private bool CanAcceptIngredient(ItemDefinition ingredient)
    {
        if (ingredient == null)
            return false;
        int requiredCount = 0;
        int addedCount = 0;

        foreach (ItemDefinition required in recipe.Ingredients)
        {
            if (required == ingredient)
                requiredCount++;
        }

        foreach (ItemDefinition added in addedIngredients)
        {
            if (added == ingredient)
                addedCount++;
        }

        return addedCount < requiredCount;
    }

    private void StartPreparation()
    {
        isPreparing = true;
        preparationEndTime = Time.time + recipe.PreperationTime;
    }

    private void TryCollectResult(PlayerInteractor player)
    {
        if(player.HeldItem != null)
            return;

        CarryableItem result = Instantiate(
            recipe.Result.WorldPrefab,
            transform.position,
            Quaternion.identity);

        if (!player.TryPickUp(result))
        {
            Destroy(result.gameObject);
            return;
        }
        
        addedIngredients.Clear();
        isPreparing = false;
        preparationEndTime = 0f;
    }
}
