using System;
using System.Collections.Generic;
using UnityEngine;

public class FurnitureInventory : MonoBehaviour
{
    [Serializable]
    private class StartingEntry
    {
        public FurnitureDefinition furniture;

        [Min(0)]
        public int quantity;
    }

    [SerializeField] private StartingEntry[] startingStock;

    private readonly Dictionary<FurnitureDefinition, int> counts =
        new Dictionary<FurnitureDefinition, int>();

    public event Action Changed;

    public IEnumerable<FurnitureDefinition> Definitions =>
        counts.Keys;

    private void Awake()
    {
        foreach (StartingEntry entry in startingStock)
        {
            if (entry.furniture == null)
                continue;

            counts[entry.furniture] =
                GetCount(entry.furniture) + entry.quantity;
        }
    }

    public int GetCount(FurnitureDefinition definition)
    {
        if (definition == null)
            return 0;

        return counts.TryGetValue(definition, out int count)
            ? count
            : 0;
    }

    public void Add(FurnitureDefinition definition)
    {
        if (definition == null)
            return;

        counts[definition] = GetCount(definition) + 1;

        Changed?.Invoke();
    }

    public bool TryTake(FurnitureDefinition definition)
    {
        if (GetCount(definition) <= 0)
            return false;

        counts[definition]--;

        Changed?.Invoke();

        return true;
    }
}