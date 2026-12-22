using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class DailyStockReset : MonoBehaviour
{
    [SerializeField] private PlayerInteractor player;

    [SerializeField] private StockSupplier[] suppliers;

    [SerializeField]
    private ItemDefinition[] additionalItemsToClear;

    public void SetRestockAccess(
        bool manual,
        bool automatic)
    {
        foreach (StockSupplier supplier in suppliers)
        {
            if (supplier != null)
                supplier.SetRestockAccess(manual, automatic);
        }
    }

    public IEnumerator ResetForDay()
    {
        //unfinished, burnt and ready batches are all cleared when starting another day
        RecipeStation[] stations = FindObjectsByType<RecipeStation>();
        foreach (RecipeStation station in stations)
        {
            if(station.gameObject.scene == gameObject.scene)
                station.ResetBatch();
        }
        
        HashSet<ItemDefinition> definitions =
            new HashSet<ItemDefinition>();

        foreach (StockSupplier supplier in suppliers)
        {
            if (supplier != null)
                supplier.CollectStockDefinitions(definitions);
        }

        foreach (ItemDefinition item in additionalItemsToClear)
        {
            if (item != null)
                definitions.Add(item);
        }

        CarryableItem heldItem = player.HeldItem;

        if (heldItem != null &&
            definitions.Contains(heldItem.Definition))
        {
            player.TryConsumeHeldItem(heldItem.Definition);
        }

        CarryableItem[] items =
            FindObjectsByType<CarryableItem>();

        foreach (CarryableItem item in items)
        {
            if (item == heldItem)
                continue;

            if (item.gameObject.scene != gameObject.scene)
                continue;

            if (definitions.Contains(item.Definition))
                Destroy(item.gameObject);
        }

        yield return null;

        Physics.SyncTransforms();

        foreach (StockSupplier supplier in suppliers)
        {
            if (supplier != null)
                supplier.SpawnDailyStartingStock();
        }
    }
}