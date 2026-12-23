using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class DailyStockReset : MonoBehaviour
{
    [SerializeField] private PlayerInteractor player;

    [SerializeField] private StockSupplier[] suppliers;

    [SerializeField] private ItemDefinition[] additionalItemsToClear;
    
    [SerializeField] private RestaurantEconomy economy;
    
    private bool startingStockSpawned;

    private readonly List<StockSupplier> activeSuppliers =
        new List<StockSupplier>();

    private readonly HashSet<ItemDefinition> knownStockDefinitions =
        new HashSet<ItemDefinition>();

    private bool manualRestockAllowed;
    private bool automaticRestockAllowed;

    public void SetRestockAccess(
        bool manual,
        bool automatic)
    {
        manualRestockAllowed = manual;
        automaticRestockAllowed = automatic;

        RefreshSuppliers();
    }
    
    public void RefreshSuppliers()
    {
        activeSuppliers.Clear();

        foreach (StockSupplier supplier in
                 FindObjectsByType<StockSupplier>())
        {
            if (!supplier.isActiveAndEnabled ||
                supplier.gameObject.scene != gameObject.scene)
            {
                continue;
            }

            activeSuppliers.Add(supplier);

            supplier.BindEconomy(economy);

            supplier.SetRestockAccess(
                manualRestockAllowed,
                automaticRestockAllowed
            );

            supplier.CollectStockDefinitions(
                knownStockDefinitions
            );
        }
    }

    public IEnumerator ResetForDay()
    {
        startingStockSpawned = false;
        RefreshSuppliers();
        //unfinished, burnt and ready batches are all cleared when starting another day
        RecipeStation[] stations = FindObjectsByType<RecipeStation>();
        foreach (RecipeStation station in stations)
        {
            if(station.gameObject.scene == gameObject.scene)
                station.ResetBatch();
        }
        
        HashSet<ItemDefinition> definitions =
            new HashSet<ItemDefinition>(knownStockDefinitions);

        foreach (ItemDefinition item in additionalItemsToClear)
        {
            if (item != null)
                definitions.Add(item);
        }

        player.Inventory.RemoveMatchingItems(definitions);

        CarryableItem[] items =
            FindObjectsByType<CarryableItem>();

        foreach (CarryableItem item in items)
        {
            if (item.gameObject.scene != gameObject.scene)
                continue;

            if (item.GetComponentInParent<PlayerInventory>()
                != null)
                continue;

            if (definitions.Contains(item.Definition))
                Destroy(item.gameObject);
        }

        yield return null;
        Physics.SyncTransforms();
    }
    
    public void SpawnStartingStock()
    {
        if (startingStockSpawned)
            return;

        startingStockSpawned = true;

        RefreshSuppliers();

        Physics.SyncTransforms();

        foreach (StockSupplier supplier in activeSuppliers)
        {
            if (supplier != null)
                supplier.SpawnDailyStartingStock();
        }
    }
}