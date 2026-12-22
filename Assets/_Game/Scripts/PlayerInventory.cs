using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform holdPoint;
    [SerializeField] private Transform storagePoint;

    [Header("Inventory")]
    [SerializeField, Min(1)]
    private int startingCapacity = 3;

    private readonly List<CarryableItem> slots =
        new List<CarryableItem>();

    public int Capacity => slots.Count;

    public int SelectedIndex { get; private set; }

    public CarryableItem ActiveItem =>
        GetItem(SelectedIndex);

    public bool HasFreeSlot =>
        FindFreeSlot() >= 0;

    public event Action Changed;

    private void Awake()
    {
        AddSlots(Mathf.Max(1, startingCapacity));
    }

    public CarryableItem GetItem(int index)
    {
        if (index < 0 || index >= slots.Count)
            return null;

        return slots[index];
    }

    private int FindFreeSlot()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] == null)
                return i;
        }

        return -1;
    }

    public void AddSlots(int amount)
    {
        if (amount <= 0)
            return;

        for (int i = 0; i < amount; i++)
            slots.Add(null);

        Changed?.Invoke();
    }

    public bool TryAdd(CarryableItem item)
    {
        if (item == null ||
            holdPoint == null ||
            storagePoint == null ||
            slots.Contains(item))
            return false;

        int destination = SelectedIndex;

        if (destination >= Capacity ||
            GetItem(destination) != null)
        {
            destination = FindFreeSlot();
        }

        if (destination < 0)
            return false;

        StowSelectedItem();

        slots[destination] = item;
        SelectedIndex = destination;

        EquipSelectedItem();

        Changed?.Invoke();

        return true;
    }

    public void SelectSlot(int index)
    {
        if (index < 0 ||
            index >= Capacity ||
            index == SelectedIndex)
            return;

        StowSelectedItem();

        SelectedIndex = index;

        EquipSelectedItem();

        Changed?.Invoke();
    }

    private void StowSelectedItem()
    {
        CarryableItem item = ActiveItem;

        if (item == null)
            return;

        item.PickUp(storagePoint);
        item.gameObject.SetActive(false);
    }

    private void EquipSelectedItem()
    {
        CarryableItem item = ActiveItem;

        if (item == null)
            return;

        item.PickUp(holdPoint);
        item.gameObject.SetActive(true);
    }

    public CarryableItem TakeSelectedItem()
    {
        CarryableItem item = ActiveItem;

        if (item == null)
            return null;

        slots[SelectedIndex] = null;

        Changed?.Invoke();

        return item;
    }

    public void RemoveMatchingItems(
        HashSet<ItemDefinition> definitions)
    {
        bool changed = false;

        for (int i = 0; i < slots.Count; i++)
        {
            CarryableItem item = slots[i];

            if (item == null ||
                !definitions.Contains(item.Definition))
                continue;

            slots[i] = null;

            Destroy(item.gameObject);

            changed = true;
        }

        if (changed)
            Changed?.Invoke();
    }
}