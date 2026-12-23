using UnityEngine;

[CreateAssetMenu(
    menuName = "Restaurant/Upgrades/Toolbar Capacity")]
public class ToolbarCapacityUpgrade : UpgradeDefinition
{
    [SerializeField, Min(1)]
    private int targetCapacity = 4;

    public override bool CanApply(UpgradeManager manager)
    {
        return manager.PlayerInventory != null &&
               manager.PlayerInventory.Capacity < targetCapacity;
    }

    public override void Apply(UpgradeManager manager)
    {
        int additionalSlots =
            targetCapacity - manager.PlayerInventory.Capacity;

        manager.PlayerInventory.AddSlots(additionalSlots);
    }
}