using System;
using System.Collections.Generic;
using UnityEngine;

public class RecipeStation : MonoBehaviour, IInteractible, IHoldInteractible
{
    [SerializeField] private RecipeDefinition recipe;

    private readonly List<ItemDefinition> addedIngredients = new List<ItemDefinition>();

    public enum BatchState
    {
        Loading,
        Preparing,
        Ready,
        Burnt
    }
    
    public BatchState CurrentState => state;

    public int LoadedIngredientCount =>
        addedIngredients.Count;

    public int RequiredIngredientCount =>
        recipe != null && recipe.Ingredients != null
            ? recipe.Ingredients.Length
            : 0;

    public float LoadingProgress =>
        RequiredIngredientCount > 0
            ? Mathf.Clamp01(
                (float)LoadedIngredientCount /
                RequiredIngredientCount
            )
            : 0f;

    public float PreparationProgress =>
        recipe != null && recipe.PreperationTime > 0f
            ? Mathf.Clamp01(
                1f - preparationRemaining /
                recipe.PreperationTime
            )
            : 1f;

    public bool IsActivelyPreparing =>
        state == BatchState.Preparing &&
        recipe != null &&
        (
            recipe.Mode ==
            RecipeDefinition.PreparationMode.Automatic ||
            lastHoldFrame == Time.frameCount
        );

    public bool HasOvercookCountdown =>
        state == BatchState.Ready && CanOvercook;

    public float CollectionSecondsRemaining =>
        collectionRemaining;

    public float CollectionTimeFraction =>
        CanOvercook
            ? Mathf.Clamp01(
                collectionRemaining /
                recipe.OvercookAfterSeconds
            )
            : 1f;

    private int lastHoldFrame = -1;

    private BatchState state = BatchState.Loading;
    private float preparationRemaining;
    private float collectionRemaining;

    private bool CanOvercook =>
        recipe != null &&
        recipe.Mode == RecipeDefinition.PreparationMode.Automatic &&
        recipe.OvercookAfterSeconds > 0f;

    public RecipeDefinition Recipe => recipe;
    public bool HasActiveBatch => state != BatchState.Loading || addedIngredients.Count > 0;

    public string GetPrompt(PlayerInteractor player)
    {
        if (!RestaurantDayController.AllowsKitchenOperation(this))
            return "Kitchen closed";
        
        if (recipe == null || !recipe.IsValid)
            return "No valid recipe";

        if (state == BatchState.Burnt)
        {
            return "Discard burnt batch";
        }

        if (state == BatchState.Ready)
        {
            if (!player.HasFreeInventorySlot)
            {
                return "Inventory full";
            }

            string warning = CanOvercook ? $" (burns in {Mathf.CeilToInt(collectionRemaining)}s)" : "";

            return "Collect " +
                   recipe.Result.DisplayName +
                   warning;
        }

        if (state == BatchState.Preparing)
        {
            int seconds = Mathf.CeilToInt(preparationRemaining);
            if (recipe.Mode == RecipeDefinition.PreparationMode.HandsOn)
            {
                return $"Hold to prepare ({seconds}s)";
            }

            return $"Preparing... {seconds}s";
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
        if (!RestaurantDayController.AllowsKitchenOperation(this))
            return;
        
        if (recipe == null || !recipe.IsValid)
            return;

        if (state == BatchState.Burnt)
        {
            ResetBatch();
            return;
        }

        if (state == BatchState.Ready)
        {
            TryCollectResult(player);
            return;
        }

        if (state == BatchState.Preparing)
            return;

        if (player.HeldItem == null)
            return;

        ItemDefinition ingredient =
            player.HeldItem.Definition;

        if (!CanAcceptIngredient(ingredient))
            return;

        if (!player.TryConsumeHeldItem(ingredient))
            return;

        addedIngredients.Add(ingredient);

        if (addedIngredients.Count ==
            recipe.Ingredients.Length)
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
        state = BatchState.Preparing;
        preparationRemaining = Mathf.Max(0f, recipe.PreperationTime);

        AdvancePreparation(0f);
    }

    private void AdvancePreparation(float deltaTime)
    {
        if(state != BatchState.Preparing)
            return;
        preparationRemaining = Mathf.Max(0f, preparationRemaining - deltaTime);

        if (preparationRemaining <= 0f)
        {
            state = BatchState.Ready;
            collectionRemaining = recipe.OvercookAfterSeconds;
        }
    }

    private void Update()
    {
        if (!RestaurantDayController.AllowsKitchenOperation(this))
            return;
        
        if(recipe == null)
            return;

        if (state == BatchState.Preparing && recipe.Mode == RecipeDefinition.PreparationMode.Automatic)
        {
            AdvancePreparation(Time.deltaTime);
        }
        else if (state == BatchState.Ready && CanOvercook)
        {
            collectionRemaining = Mathf.Max(0f, collectionRemaining - Time.deltaTime);

            if (collectionRemaining <= 0f)
                state = BatchState.Burnt;
        }
    }

    public void ResetBatch()
    {
        lastHoldFrame = -1;
        addedIngredients.Clear();
        state = BatchState.Loading;
        preparationRemaining = 0f;
        collectionRemaining = 0f;
    }

    public void HoldInteract(PlayerInteractor player, float deltaTime)
    {
        if (!RestaurantDayController.AllowsKitchenOperation(this))
            return;
        
        if(recipe == null || state!= BatchState.Preparing)
            return;
        
        if(recipe.Mode != RecipeDefinition.PreparationMode.HandsOn)
            return;

        lastHoldFrame = Time.frameCount;
        AdvancePreparation(deltaTime);
    }

    private void LateUpdate()
    {
        if (!RestaurantDayController.AllowsKitchenOperation(this))
            return;
        
        if(recipe == null || state != BatchState.Preparing || recipe.Mode != RecipeDefinition.PreparationMode.HandsOn || !recipe.RestartOnInterruptedHold || Time.timeScale <= 0f)
            return;

        if (lastHoldFrame != Time.frameCount)
        {
            preparationRemaining = recipe.PreperationTime;
        }

    }

    private void TryCollectResult(PlayerInteractor player)
    {
        if(!player.HasFreeInventorySlot)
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
        ResetBatch();
    }
}
