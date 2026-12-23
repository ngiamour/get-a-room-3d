using System;
using UnityEngine;
using System.Collections.Generic;

public class StockSupplier : MonoBehaviour, IInteractible
{
    [System.Serializable]
    public class StockEntry
    {
        public ItemDefinition item;

        [Min(1)] public int unitCost = 1;
        [Min(0)] public int lowStockThreshold = 1;
        [Min(1)] public int targetStock = 5;
        [Min(0)] public int dailyStartingStock = 2;
    }

    [Header("References")]
    private RestaurantEconomy economy;
    [SerializeField] private BoxCollider deliverySurface;

    [Header("Stock Settings")]
    [SerializeField] private StockEntry[] stockEntries;

    [Header("Automatic Replenishment")]
    [SerializeField] private bool automaticRestock = true;
    [SerializeField, Min(1f)] private float checkInterval = 10f;

    private float nextCheckTime;

    private bool manualRestockAllowed;
    private bool automaticRestockAllowed;

    private void Start()
    {
        nextCheckTime = Time.time + checkInterval;
    }

    private void Update()
    {
        if(!automaticRestock || !automaticRestockAllowed)
            return;
        if(Time.time < nextCheckTime)
            return;

        nextCheckTime = Time.time + checkInterval;

        Restock(true);
    }

    public string GetPrompt(PlayerInteractor player)
    {
        return manualRestockAllowed ? "Replenish supplies" : "";
    }

    public void Interact(PlayerInteractor player)
    {
        if(manualRestockAllowed)
            Restock(false);
    }

    public void SetRestockAccess(bool allowManual, bool allowAutomatic)
    {
        manualRestockAllowed = allowManual;
        automaticRestockAllowed = allowAutomatic;
    }

    public void CollectStockDefinitions(HashSet<ItemDefinition> defs)
    {
        if (stockEntries == null)
        {
            return;
        }

        foreach (StockEntry entry in stockEntries)
        {
            if (entry != null && entry.item != null)
            {
                defs.Add(entry.item);
            }
        }
    }

    public void SpawnDailyStartingStock()
    {
        if(deliverySurface == null || stockEntries == null)
            return;
        
        Physics.SyncTransforms();

        foreach (StockEntry entry in stockEntries)
        {
            if(entry == null || entry.item == null || entry.item.WorldPrefab == null)
                continue;

            for (int i = 0; i < entry.dailyStartingStock; i++)
            {
                if (!TryFindDeliveryPos(entry.item.WorldPrefab, out Vector3 pos, out Quaternion rot))
                {
                    Debug.LogWarning($"Not enough space for initial stock: " +
                                     entry.item.DisplayName);
                    break;
                }

                Instantiate(entry.item.WorldPrefab, pos, rot);
                Physics.SyncTransforms();
            }
        }
    }

    private Dictionary<ItemDefinition, int> CountStock()
    {
        Dictionary<ItemDefinition, int> counts =
            new Dictionary<ItemDefinition, int>();

        CarryableItem[] items =
            FindObjectsByType<CarryableItem>();

        foreach (CarryableItem item in items)
        {
            if(item.Definition == null)
                continue;

            counts.TryAdd(item.Definition, 0);

            counts[item.Definition]++;
        }

        PlayerInventory[] inventories = FindObjectsByType<PlayerInventory>();
        foreach (PlayerInventory inventory in inventories)
        {
            for (int i = 0; i < inventory.Capacity; i++)
            {
                CarryableItem item = inventory.GetItem(i);
                if(item == null || item.Definition == null || item.gameObject.activeInHierarchy)
                    continue;

                counts.TryAdd(item.Definition, 0);
                counts[item.Definition]++;
            }
        }
        return counts;
    }
    
    public void BindEconomy(RestaurantEconomy restaurantEconomy)
    {
        economy = restaurantEconomy;
    }

    public void CollectSupplyCapabilities(
        HashSet<ItemDefinition> definitions)
    {
        if (!isActiveAndEnabled ||
            economy == null ||
            deliverySurface == null ||
            !deliverySurface.enabled ||
            !deliverySurface.gameObject.activeInHierarchy ||
            stockEntries == null)
        {
            return;
        }

        foreach (StockEntry entry in stockEntries)
        {
            if (entry == null ||
                entry.item == null ||
                entry.item.WorldPrefab == null ||
                entry.unitCost <= 0 ||
                entry.targetStock <= 0)
            {
                continue;
            }

            definitions.Add(entry.item);
        }
    }

    private void Restock(bool onlyLowStock)
    {
        if(economy == null || deliverySurface == null || stockEntries == null)
            return;

        Dictionary<ItemDefinition, int> counts = CountStock();
        Physics.SyncTransforms();

        foreach (StockEntry entry in stockEntries)
        {
            if(entry == null || entry.item == null || entry.item.WorldPrefab == null || entry.unitCost <= 0)
                continue;
            counts.TryGetValue(entry.item, out int currentStock);
            
            if(onlyLowStock &&
               currentStock > entry.lowStockThreshold)
                continue;

            while (currentStock < entry.targetStock)
            {
                if (economy.Balance < entry.unitCost)
                    break;
                
                if(!TryFindDeliveryPos(entry.item.WorldPrefab,
                       out Vector3 position,
                       out Quaternion rotation))
                    break;
                
                if(!economy.TrySpend(entry.unitCost))
                    break;

                Instantiate(entry.item.WorldPrefab, position, rotation);

                currentStock++;
                counts[entry.item] = currentStock;
                
                Physics.SyncTransforms();
                Debug.Log($"Purchased {entry.item.DisplayName}. " +
                          $"Stock: {currentStock}"
                    );
            }
        }
    }

    private bool TryFindDeliveryPos(CarryableItem prefab, out Vector3 pos, out Quaternion rot)
    {
        pos = Vector3.zero;
        rot = deliverySurface.transform.rotation;

        BoxCollider itemBox = prefab.GetComponent<BoxCollider>();

        if (itemBox == null)
            return false;

        Vector3 itemScale = prefab.transform.localScale;

        Vector3 half = Vector3.Scale(
            itemBox.size * 0.5f,
            new Vector3(
                Mathf.Abs(itemScale.x),
                Mathf.Abs(itemScale.y),
                Mathf.Abs(itemScale.z)
            )
        );

        Vector3 surfaceScale = deliverySurface.transform.lossyScale;

        float width = deliverySurface.size.x * Mathf.Abs(surfaceScale.x);
        float depth = deliverySurface.size.z * Mathf.Abs(surfaceScale.z);

        Vector3 surfaceTop = deliverySurface.transform.TransformPoint(
            deliverySurface.center + Vector3.up * deliverySurface.size.y * 0.5f
        );

        float gap = 0.04f;

        float xLimit = width * 0.5f - half.x - gap;
        float zLimit = depth * 0.5f - half.z - gap;

        for (float x = -xLimit; x <= xLimit; x += half.x * 2f + gap)
        {
            for (float z = -zLimit;
                 z <= zLimit;
                 z += half.z * 2f + gap)
            {
                Vector3 center = surfaceTop +
                                 rot * new Vector3(
                                     x,
                                     half.y + 0.02f,
                                     z
                                 );

                if (Physics.CheckBox(
                        center,
                        half,
                        rot,
                        ~0,
                        QueryTriggerInteraction.Ignore))
                    continue;

                pos = center -
                           rot * Vector3.Scale(
                               itemBox.center,
                               itemScale
                           );

                return true;
            }
        }

        return false;
    }
}   

