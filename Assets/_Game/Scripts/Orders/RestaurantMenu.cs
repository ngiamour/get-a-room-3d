using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(
    fileName = "NewMenu",
    menuName = "Get A Room/Orders/Restaurant Menu")]
public class RestaurantMenu : ScriptableObject
{
    [System.Serializable]
    public class MenuEntry
    {
        public ItemDefinition item;

        [Min(0)] public int price = 0;
        [Min(0f)] public float selectionWeight = 1f;
    }

    [SerializeField] private MenuEntry[] entries;

    public bool TryGetRandomEntry(out MenuEntry result)
    {
        result = null;

        if (entries == null || entries.Length == 0)
        {
            return false;
        }

        float totalWeight = 0f;

        foreach (MenuEntry entry in entries)
        {
            if (IsValid(entry))
                totalWeight += entry.selectionWeight;
        }

        if (totalWeight <= 0f)
            return false;

        float randomValue = Random.value * totalWeight;

        foreach (MenuEntry entry in entries)
        {
            if(!IsValid(entry))
                continue;

            result = entry;

            randomValue -= entry.selectionWeight;

            if (randomValue <= 0f)
                return true;
        }

        return result != null;
    }
    
    public IEnumerable<ItemDefinition> OrderableItems
    {
        get
        {
            if (entries == null)
                yield break;

            foreach (MenuEntry entry in entries)
            {
                if (IsValid(entry))
                    yield return entry.item;
            }
        }
    }

    private bool IsValid(MenuEntry entry)
    {
        return entry != null &&
               entry.item != null &&
               entry.selectionWeight > 0f;
    }
}
