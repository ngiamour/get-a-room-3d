using UnityEngine;

public abstract class UpgradeDefinition : ScriptableObject
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;

    [SerializeField, Min(1)] private int price;

    [SerializeField] private UpgradeDefinition[] prerequisites = new UpgradeDefinition[0];

    public string Id => id;
    public string DisplayName => displayName;
    public int Price => price;
    public UpgradeDefinition[] Prerequisites => prerequisites;

    public abstract bool CanApply(UpgradeManager manager);
    public abstract void Apply(UpgradeManager manager);

}
